// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading;
using Geurts.GameForge.God;
using UnityEditor;
using UnityEngine;

namespace Geurts.GameForge.UserInterface.Editor
{
    /// <summary>Actual persistence state of one project-owned authoring asset.</summary>
    public enum UI_AUTHORING_SAVE_STATE { READY, PENDING, SAVED, UNAVAILABLE, FAILED }

    /// <summary>Read-only status for the authoring Inspector; Saved means Unity finished saving that exact asset.</summary>
    public sealed class UiAuthoringSaveStatus
    {
        public UI_AUTHORING_SAVE_STATE State { get; internal set; }
        public string Message { get; internal set; }
        public string AssetPath { get; internal set; }
        public DateTime LastSavedUtc { get; internal set; }
    }

    /// <summary>
    /// Automatically saves dirty project UI authoring assets during Play Mode. OnValidate only queues;
    /// serialization and notifications run on the Editor main thread. No scenes, global settings,
    /// transient clones, package/vendor assets or runtime player preferences are saved here.
    /// </summary>
    [InitializeOnLoad]
    public static class UiAuthoringPersistence
    {
        public const string WorkflowLabel = "Play Mode authoring · changes to this source asset save automatically";
        private const string Topic = "UiAuthoring";
        private static readonly ConcurrentQueue<UiAuthoringAsset> _incoming = new ConcurrentQueue<UiAuthoringAsset>();
        private static readonly ConditionalWeakTable<UiAuthoringAsset, UiAuthoringSaveStatus> _statuses = new ConditionalWeakTable<UiAuthoringAsset, UiAuthoringSaveStatus>();
        private static readonly HashSet<UiAuthoringAsset> _tracked = new HashSet<UiAuthoringAsset>();
        private static readonly HashSet<UiAuthoringAsset> _pending = new HashSet<UiAuthoringAsset>();
        private static readonly int _mainThread = Thread.CurrentThread.ManagedThreadId;
        private static bool _processing;
        private static bool _playSession;

        /// <summary>Raised on the main thread when an asset's visible persistence state changes.</summary>
        public static event Action<UiAuthoringAsset> StatusChanged;

        /// <summary>Registers Editor lifecycle callbacks and captures the initial Play Mode state.</summary>
        static UiAuthoringPersistence()
        {
            _playSession = EditorApplication.isPlaying;
            UiAuthoringAsset.ValidationRequested += QueueValidation;
            EditorApplication.update += ProcessPending;
            EditorApplication.playModeStateChanged += PlayModeChanged;
            EditorApplication.quitting += FlushAtBoundary;
            AssemblyReloadEvents.beforeAssemblyReload += FlushAtBoundary;
            Undo.postprocessModifications += UndoModifications;
            ObjectChangeEvents.changesPublished += ObjectsChanged;
            ForgeLog.RegisterTopics(Topic);
        }

        /// <summary>Tracks the inspected source asset for targeted Undo notifications without changing or saving it.</summary>
        /// <param name="asset">The UI authoring source asset displayed by the Inspector.</param>
        public static void Track(UiAuthoringAsset asset)
        {
            RequireMainThread();
            if (!asset) return;
            _tracked.Add(asset);
            GetStatus(asset);
        }

        /// <summary>Releases Inspector-only tracking. Pending authored changes still finish saving.</summary>
        /// <param name="asset">The source asset whose Inspector has closed.</param>
        public static void Untrack(UiAuthoringAsset asset)
        {
            RequireMainThread();
            if (!ReferenceEquals(asset, null)) _tracked.Remove(asset);
        }

        /// <summary>
        /// Marks a deliberate Inspector/API authoring edit and queues an exact-asset save during Play.
        /// Call after Undo.RecordObject or SerializedObject.ApplyModifiedProperties, never for runtime state.
        /// </summary>
        /// <param name="asset">The project-owned UI source asset that was actually edited.</param>
        public static void MarkChanged(UiAuthoringAsset asset)
        {
            RequireMainThread();
            if (!asset) return;
            if (!CanSave(asset, out string path, out string reason))
            { SetStatus(asset, UI_AUTHORING_SAVE_STATE.UNAVAILABLE, reason, path); return; }
            EditorUtility.SetDirty(asset);
            QueueValidation(asset);
            SetStatus(asset, EditorApplication.isPlaying ? UI_AUTHORING_SAVE_STATE.PENDING : UI_AUTHORING_SAVE_STATE.READY,
                EditorApplication.isPlaying ? "Pending automatic save of this source asset." : "Changed source asset; normal Edit Mode saving applies.", path);
        }

        /// <summary>Returns truthful status and a visible explanation when automatic saving is unavailable.</summary>
        /// <param name="asset">The source asset being inspected.</param>
        /// <returns>The current exact-asset persistence status.</returns>
        public static UiAuthoringSaveStatus GetStatus(UiAuthoringAsset asset)
        {
            RequireMainThread();
            if (!asset) return new UiAuthoringSaveStatus { State = UI_AUTHORING_SAVE_STATE.UNAVAILABLE, Message = "Select a saved UI authoring asset under Assets." };
            // Inspectors repaint frequently; never read files or enumerate asset contents on every repaint.
            if (_statuses.TryGetValue(asset, out var existing)) return existing;
            if (!CanSave(asset, out string path, out string reason))
                SetStatus(asset, UI_AUTHORING_SAVE_STATE.UNAVAILABLE, reason, path);
            else
                SetStatus(asset, UI_AUTHORING_SAVE_STATE.READY, "Ready. Play Mode authoring edits save to this source asset automatically.", path);
            return _statuses.GetOrCreateValue(asset);
        }

        /// <summary>Saves only this dirty authoring asset now, with ownership and write-access checks.</summary>
        /// <param name="asset">A persistent project-owned UI authoring asset.</param>
        /// <returns>True if the asset is clean after saving; false reports a concrete unavailable or failed state.</returns>
        public static bool Save(UiAuthoringAsset asset)
        {
            RequireMainThread();
            if (!asset) return false;
            if (!CanSave(asset, out string path, out string reason))
            { SetStatus(asset, UI_AUTHORING_SAVE_STATE.UNAVAILABLE, reason, path); return false; }
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                _pending.Add(asset);
                SetStatus(asset, UI_AUTHORING_SAVE_STATE.PENDING, "Waiting for the Editor to finish importing or compiling before saving this source asset.", path);
                return false;
            }
            if (!EditorUtility.IsDirty(asset))
            {
                SetStatus(asset, UI_AUTHORING_SAVE_STATE.READY, "No unsaved changes remain for this source asset.", path);
                return true;
            }
            try
            {
                // SaveAssetIfDirty bypasses OnWillSaveAssets, so explicitly respect version-control editability.
                if (!AssetDatabase.IsOpenForEdit(asset, out string editReason, StatusQueryOptions.UseCachedIfPossible))
                    throw new IOException("Asset is not open for edit. Check it out or make it writable. " + editReason);
                AssetDatabase.SaveAssetIfDirty(asset);
                if (EditorUtility.IsDirty(asset)) throw new IOException("Unity left the asset dirty; changes have not been confirmed on disk.");
                UiAuthoringSaveStatus status = _statuses.GetOrCreateValue(asset);
                status.LastSavedUtc = DateTime.UtcNow;
                SetStatus(asset, UI_AUTHORING_SAVE_STATE.SAVED, "Saved automatically to " + path + ". Changes survive stopping Play and restarting Unity.", path);
                return true;
            }
            catch (Exception exception)
            {
                string message = "Save failed for " + path + ": " + exception.Message + " Fix write access, then edit again or retry Save.";
                bool changed = !_statuses.TryGetValue(asset, out var previous) || previous.Message != message;
                SetStatus(asset, UI_AUTHORING_SAVE_STATE.FAILED, message, path);
                if (changed) ForgeLog.Error(message, FORGE_AUDIENCE.DEVELOPER, asset, Topic);
                return false;
            }
        }

        /// <summary>Processes queued authoring changes synchronously on the main thread; does not scan project assets.</summary>
        /// <returns>True when every queued dirty authoring asset was saved or no save was needed.</returns>
        public static bool Flush()
        {
            RequireMainThread();
            return Drain(true);
        }

        /// <summary>Checks whether one asset is a writable standalone first-party UI source file.</summary>
        /// <param name="asset">The potential source asset.</param>
        /// <param name="path">Its project-relative path when available.</param>
        /// <param name="reason">A concrete explanation when saving is unavailable.</param>
        /// <returns>True only for eligible project-owned asset files.</returns>
        public static bool CanSave(UiAuthoringAsset asset, out string path, out string reason)
        {
            RequireMainThread();
            path = asset ? AssetDatabase.GetAssetPath(asset) : string.Empty;
            reason = null;
            if (!asset || !EditorUtility.IsPersistent(asset) || string.IsNullOrEmpty(path))
                reason = "Temporary runtime objects are not authoring sources. Select a saved UI asset under Assets.";
            else if (!path.StartsWith("Assets/", StringComparison.Ordinal) || !path.EndsWith(".asset", StringComparison.OrdinalIgnoreCase))
                reason = "Package and imported files are read-only authoring references. Create a project-owned UI .asset under Assets.";
            else if (path.StartsWith("Assets/_ThirdParty/", StringComparison.OrdinalIgnoreCase) || path.StartsWith("Assets/Plugins/", StringComparison.OrdinalIgnoreCase))
                reason = "Vendor content is excluded from automatic authoring saves. Create a project-owned UI asset under Assets/_Project.";
            else if (!AssetDatabase.IsMainAsset(asset) || AssetDatabase.LoadAllAssetsAtPath(path).Length != 1)
                reason = "Automatic authoring saves require a standalone main asset; embedded/shared asset files are excluded.";
            else
            {
                try
                {
                    string project = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
                    string absolute = Path.GetFullPath(Path.Combine(project, path));
                    string assets = Path.GetFullPath(Application.dataPath);
                    if (!absolute.StartsWith(assets + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                        reason = "The source asset must remain inside this project's Assets directory.";
                    else if (!File.Exists(absolute)) reason = "The source asset file is missing. Restore it before authoring.";
                    else
                    {
                        for (string current = absolute; current != null && current.Length >= assets.Length; current = Path.GetDirectoryName(current))
                            if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                            { reason = "Linked asset paths are excluded from automatic authoring saves. Use a regular project-owned asset file."; break; }
                        if (reason == null && File.Exists(absolute + ".meta") && File.ReadAllText(absolute + ".meta").Contains("AssetOrigin:"))
                            reason = "Asset Store/vendor source content is excluded from automatic authoring saves. Create your own UI source asset.";
                        if (reason == null && (File.GetAttributes(absolute) & FileAttributes.ReadOnly) != 0)
                            reason = "The UI source asset is read-only. Check it out or make it writable before authoring.";
                        if (reason == null)
                        {
                            using (var serialized = new SerializedObject(asset))
                            {
                                var property = serialized.GetIterator();
                                while (property.Next(true))
                                    if (property.propertyType == SerializedPropertyType.ObjectReference && property.objectReferenceValue && !EditorUtility.IsPersistent(property.objectReferenceValue))
                                    {
                                        reason = "Cannot save " + property.propertyPath + ": scene and temporary object references do not survive in an asset. Use a persistent project asset or a scene UiActionListener.";
                                        break;
                                    }
                            }
                        }
                    }
                }
                catch (Exception exception) { reason = "Cannot verify UI source ownership: " + exception.Message; }
            }
            return reason == null;
        }

        // May run on a serialization/import worker. Do not call Unity APIs or inspect Unity object state here.
        /// <summary>Queues a source reference from validation without accessing Unity APIs off the main thread.</summary>
        /// <param name="asset">The owned UI source whose saved or validation state is being observed.</param>
        private static void QueueValidation(UiAuthoringAsset asset)
        {
            if (!ReferenceEquals(asset, null)) _incoming.Enqueue(asset);
        }

        /// <summary>Processes queued source changes on the Editor thread under the current save policy.</summary>
        private static void ProcessPending()
        {
            if (_incoming.IsEmpty && _pending.Count == 0) return;
            Drain(_playSession || EditorApplication.isPlaying);
        }

        /// <summary>Dispatches validation notifications and saves eligible dirty Play Mode sources when requested.</summary>
        /// <param name="save">Whether to persist eligible dirty assets during this drain.</param>
        /// <returns>True when every requested save succeeds or no save is needed.</returns>
        private static bool Drain(bool save)
        {
            if (_processing) return true;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return false;
            _processing = true;
            bool success = true;
            try
            {
                while (_incoming.TryDequeue(out var incoming)) if (incoming) _pending.Add(incoming);
                var current = new UiAuthoringAsset[_pending.Count];
                _pending.CopyTo(current);
                _pending.Clear();
                foreach (UiAuthoringAsset asset in current)
                {
                    if (!asset) continue;
                    if (!CanSave(asset, out string path, out string reason))
                    {
                        SetStatus(asset, UI_AUTHORING_SAVE_STATE.UNAVAILABLE, reason, path);
                        if (save && EditorUtility.IsDirty(asset)) success = false;
                        continue;
                    }
                    bool dirty = EditorUtility.IsDirty(asset);
                    try { asset.NotifyChanged(); }
                    catch (Exception exception) { ForgeLog.Exception(exception, asset, Topic); }
                    // Clean load/import notifications can refresh a live preview, but must never write a file.
                    if (dirty && save) success &= Save(asset);
                }
            }
            finally { _processing = false; }
            return success;
        }

        /// <summary>Enqueues only modified UI authoring assets while preserving the Undo batch.</summary>
        /// <param name="modifications">Unity’s original Undo property modification batch.</param>
        /// <returns>The original Undo modifications.</returns>
        private static UndoPropertyModification[] UndoModifications(UndoPropertyModification[] modifications)
        {
            foreach (var modification in modifications)
                if (modification.currentValue?.target is UiAuthoringAsset asset)
                    QueueValidation(asset);
            return modifications;
        }

        /// <summary>Queues exact changed asset targets from Unity object change events, including Undo and Redo.</summary>
        /// <param name="changes">The incoming Unity object change events.</param>
        private static void ObjectsChanged(ref ObjectChangeEventStream changes)
        {
            // Includes Undo and Redo, with exact targets. A general undoRedoPerformed callback cannot
            // distinguish affected sources from other inspected assets containing unrelated dirty work.
            for (int index = 0; index < changes.length; index++)
            {
                if (changes.GetEventType(index) != ObjectChangeKind.ChangeAssetObjectProperties) continue;
                changes.GetChangeAssetObjectPropertiesEvent(index, out var change);
                if (EditorUtility.EntityIdToObject(change.entityId) is UiAuthoringAsset asset) QueueValidation(asset);
            }
        }

        /// <summary>Tracks Play Mode boundaries so pre-existing Edit Mode work stays outside automatic persistence.</summary>
        /// <param name="state">The current Editor Play Mode transition.</param>
        private static void PlayModeChanged(PlayModeStateChange state)
        {
            // Earlier Edit Mode notifications are not permission to persist pre-existing dirty work on Play entry.
            if (state == PlayModeStateChange.ExitingEditMode) Drain(false);
            else if (state == PlayModeStateChange.EnteredPlayMode) _playSession = true;
            else if (state == PlayModeStateChange.ExitingPlayMode) Flush();
            else if (state == PlayModeStateChange.EnteredEditMode) { if (_playSession) Flush(); _playSession = false; }
        }

        /// <summary>Flushes pending eligible Play Mode work before reload or quit.</summary>
        private static void FlushAtBoundary() { if (_playSession || EditorApplication.isPlaying) Flush(); }

        /// <summary>Stores a changed per-asset save result and notifies its observers.</summary>
        /// <param name="asset">The owned UI source whose saved or validation state is being observed.</param>
        /// <param name="state">The requested per-asset persistence status.</param>
        /// <param name="message">The result message shown to the author.</param>
        /// <param name="path">The relevant project-relative asset path.</param>
        private static void SetStatus(UiAuthoringAsset asset, UI_AUTHORING_SAVE_STATE state, string message, string path)
        {
            var status = _statuses.GetOrCreateValue(asset);
            if (status.State == state && status.Message == message && status.AssetPath == path) return;
            status.State = state; status.Message = message; status.AssetPath = path;
            if (StatusChanged == null) return;
            foreach (Action<UiAuthoringAsset> listener in StatusChanged.GetInvocationList())
                try { listener(asset); } catch (Exception exception) { ForgeLog.Exception(exception, asset, Topic); }
        }

        /// <summary>Rejects persistence operations off the owning Editor thread.</summary>
        private static void RequireMainThread()
        {
            if (Thread.CurrentThread.ManagedThreadId != _mainThread)
                throw new InvalidOperationException("UI authoring persistence must run on the Unity Editor main thread.");
        }
    }
}
