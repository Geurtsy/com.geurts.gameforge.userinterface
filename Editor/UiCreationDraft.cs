// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Geurts.GameForge.UserInterface.Editor
{
    /// <summary>One editable in-memory asset and its destination; only CreateAssets writes it to the project.</summary>
    public sealed class UiDraftAsset
    {
        public ScriptableObject Asset { get; }
        public string Folder { get; }
        public string Path => Folder + "/" + Asset.name + ".asset";
        /// <summary>Retains an unsaved object and the proposed destination for explicit creation.</summary>
        /// <param name="asset">The specific UI source under review.</param>
        /// <param name="path">The relevant project-relative asset path.</param>
        internal UiDraftAsset(ScriptableObject asset, string path)
        {
            Asset = asset;
            Folder = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            asset.name = System.IO.Path.GetFileNameWithoutExtension(path);
        }
    }

    /// <summary>Owns editable temporary ScriptableObjects until explicit creation or disposal. Existing referenced assets are never owned or saved.</summary>
    public sealed class UiCreationDraft : IDisposable
    {
        private static readonly HashSet<Object> _draftObjects = new HashSet<Object>();
        private readonly List<UiDraftAsset> _assets = new List<UiDraftAsset>();
        private readonly Dictionary<Object, string> _copies = new Dictionary<Object, string>();
        private Func<string> _validate;
        private Action _afterCreate;
        private bool _disposed;
        private bool _attempted;
        public IReadOnlyList<UiDraftAsset> Assets => _assets.AsReadOnly();
        public ScriptableObject Primary { get; internal set; }
        public bool Created { get; private set; }
        /// <summary>Creates an empty draft that owns its temporary assets until completion or disposal.</summary>
        internal UiCreationDraft() { }

        /// <summary>Identifies owned temporary assets so Inspectors show draft feedback instead of automatic-save status.</summary>
        /// <param name="asset">Object being inspected.</param>
        /// <returns>True while the object belongs to an uncreated draft.</returns>
        public static bool IsDraft(Object asset) => asset && _draftObjects.Contains(asset) && !EditorUtility.IsPersistent(asset);

        /// <summary>Adds a temporary asset to this draft and suppresses implicit saving.</summary>
        /// <typeparam name="T">The Unity ScriptableObject type owned by the draft.</typeparam>
        /// <param name="asset">The typed fixture or draft asset.</param>
        /// <param name="path">The relevant project-relative asset path.</param>
        /// <returns>The same asset available for draft composition.</returns>
        internal T Add<T>(T asset, string path) where T : ScriptableObject
        {
            asset.hideFlags = HideFlags.DontSave;
            _assets.Add(new UiDraftAsset(asset, path));
            _draftObjects.Add(asset);
            return asset;
        }

        /// <summary>Records a template asset to copy only when the reviewed draft is committed.</summary>
        /// <param name="source">The existing template asset selected for copying.</param>
        /// <param name="path">The relevant project-relative asset path.</param>
        internal void CopyOnCreate(Object source, string path)
        {
            if (!source) throw new IOException("A required template layout is missing. Reimport UI Foundations.");
            _copies.Add(source, path);
        }

        /// <summary>Registers the draft-specific validation and post-creation callback.</summary>
        /// <param name="validate">The callback returning any current draft admission error.</param>
        /// <param name="afterCreate">The optional callback executed after successful creation.</param>
        internal void Configure(Func<string> validate, Action afterCreate = null)
        { _validate = validate; _afterCreate = afterCreate; }

        /// <summary>Checks one draft's real destination and references for its independent closed-section summary.</summary>
        internal string AssetAdmission(UiDraftAsset entry)
        {
            try
            {
                if (_disposed || _attempted) return "The draft is closed or creation already started.";
                if (!entry.Asset || EditorUtility.IsPersistent(entry.Asset)) return "The draft is missing or already saved.";
                if (!MenuThemeUtility.CanCreateAt(entry.Asset.name, entry.Folder, out _, out string reason)) return reason;
                if (_assets.Count(other => string.Equals(other.Path, entry.Path, StringComparison.OrdinalIgnoreCase)) > 1)
                    return "Duplicate destination: " + entry.Path + ". Give each asset a unique name.";
                ValidateReferences(entry.Asset, new HashSet<Object>(_assets.Select(other => (Object)other.Asset)));
                return null;
            }
            catch (Exception error) { return error.Message; }
        }

        /// <summary>Checks source metadata, references and destinations without creating views, touching session values or writing files. Native layout admission runs only on explicit creation.</summary>
        /// <param name="reason">Reason creation is unavailable, or null when ready.</param>
        /// <returns>Whether all draft assets can currently be created.</returns>
        public bool CanCreate(out string reason)
        {
            reason = null;
            try
            {
                if (_disposed || _attempted) throw new InvalidOperationException(Created ? "These assets have already been created." : "This draft is closed or creation already started. Prepare a new draft; any created files were retained.");
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
                    throw new InvalidOperationException("Create assets in Edit Mode after Unity finishes compiling and importing.");
                string custom = _validate?.Invoke();
                if (!string.IsNullOrEmpty(custom)) throw new InvalidOperationException(custom);
                var destinations = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var owned = new HashSet<Object>(_assets.Select(entry => (Object)entry.Asset));
                foreach (var entry in _assets)
                {
                    if (!entry.Asset || EditorUtility.IsPersistent(entry.Asset)) throw new InvalidOperationException("A draft asset is missing or has already been saved.");
                    if (!MenuThemeUtility.CanCreateAt(entry.Asset.name, entry.Folder, out _, out string issue)) throw new InvalidOperationException(issue);
                    if (!destinations.Add(entry.Path)) throw new InvalidOperationException("Duplicate destination: " + entry.Path + ". Give each asset a unique name.");
                    ValidateReferences(entry.Asset, owned);
                    ValidateMetadata(entry.Asset);
                }
                foreach (var copy in _copies)
                {
                    if (!copy.Key) throw new IOException("A required template layout is missing.");
                    MenuThemeUtility.CheckDestination(copy.Value);
                    if (!destinations.Add(copy.Value)) throw new IOException("Duplicate template destination: " + copy.Value);
                }
            }
            catch (Exception error) { reason = error.Message; }
            return reason == null;
        }

        /// <summary>Creates the current edited objects, then saves internal references after every object has a persistent identity.
        /// A write failure retains created files and forbids retrying this draft; no pre-existing file is overwritten.</summary>
        /// <returns>The saved primary asset.</returns>
        public ScriptableObject CreateAssets()
        {
            if (!CanCreate(out string reason)) throw new InvalidOperationException(reason);
            // Native factories and their bindings belong only to explicit operation admission, never badges or repaint.
            foreach (var entry in _assets) ValidateContents(entry.Asset);
            _attempted = true;
            var remap = new Dictionary<Object, Object>();
            foreach (var copy in _copies)
            {
                MenuThemeUtility.EnsureFolder(System.IO.Path.GetDirectoryName(copy.Value).Replace('\\', '/'));
                MenuThemeUtility.CheckDestination(copy.Value);
                if (!AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(copy.Key), copy.Value)) throw new IOException("Could not copy " + copy.Value);
                remap.Add(copy.Key, AssetDatabase.LoadMainAssetAtPath(copy.Value));
            }
            foreach (var entry in _assets)
            {
                MenuThemeUtility.EnsureFolder(entry.Folder);
                MenuThemeUtility.CheckDestination(entry.Path);
                entry.Asset.hideFlags = HideFlags.None;
                RemapReferences(entry.Asset, remap);
                AssetDatabase.CreateAsset(entry.Asset, entry.Path);
                if (!EditorUtility.IsPersistent(entry.Asset)) throw new IOException("Could not create " + entry.Path);
            }
            foreach (var entry in _assets)
            {
                EditorUtility.SetDirty(entry.Asset);
                AssetDatabase.SaveAssetIfDirty(entry.Asset);
                if (EditorUtility.IsDirty(entry.Asset)) throw new IOException("Could not save " + entry.Path);
                _draftObjects.Remove(entry.Asset);
            }
            _afterCreate?.Invoke();
            Created = true;
            return Primary;
        }

        /// <summary>Releases only owned temporary objects. Successfully created assets and existing references remain intact.</summary>
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            foreach (var entry in _assets)
            {
                _draftObjects.Remove(entry.Asset);
                if (entry.Asset && !EditorUtility.IsPersistent(entry.Asset)) Object.DestroyImmediate(entry.Asset);
            }
        }

        /// <summary>Rejects nonpersistent object references unless they belong to the same draft.</summary>
        /// <param name="asset">The specific UI source under review.</param>
        /// <param name="owned">The objects already owned by this creation draft.</param>
        private static void ValidateReferences(ScriptableObject asset, HashSet<Object> owned)
        {
            using (var serialized = new SerializedObject(asset))
            {
                var property = serialized.GetIterator();
                while (property.Next(true))
                    if (property.propertyType == SerializedPropertyType.ObjectReference && property.objectReferenceValue &&
                        !EditorUtility.IsPersistent(property.objectReferenceValue) && !owned.Contains(property.objectReferenceValue))
                        throw new InvalidOperationException(asset.name + ": " + property.displayName + " must reference a saved asset or another asset in this draft, not a scene or temporary object.");
            }
        }

        /// <summary>Repoints serialized references to their created or copied asset counterparts.</summary>
        /// <param name="asset">The specific UI source under review.</param>
        /// <param name="remap">The map from temporary references to created assets.</param>
        private static void RemapReferences(ScriptableObject asset, Dictionary<Object, Object> remap)
        {
            using (var serialized = new SerializedObject(asset))
            {
                var property = serialized.GetIterator();
                while (property.Next(true))
                    if (property.propertyType == SerializedPropertyType.ObjectReference && property.objectReferenceValue && remap.TryGetValue(property.objectReferenceValue, out Object replacement))
                        property.objectReferenceValue = replacement;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        /// <summary>Applies the appropriate domain rules to a theme, screen or menu before creation.</summary>
        /// <param name="asset">The specific UI source under review.</param>
        private static void ValidateMetadata(ScriptableObject asset)
        {
            if (asset is UiTheme theme)
            {
                var errors = theme.ValidateConfiguration();
                if (errors.Count > 0) throw new InvalidOperationException(theme.name + ": " + errors[0]);
            }
            if (asset is ScreenAsset screen)
            {
                if (string.IsNullOrWhiteSpace(screen.Id) || screen.Id == "appearance") throw new InvalidOperationException(screen.name + ": enter a non-reserved screen id.");
                var errors = UiSourceRules.Screen(screen);
                if (errors.Count > 0) throw new InvalidOperationException(screen.name + ": " + errors[0].Message);
            }
            if (asset is MenuAsset menu)
            {
                var errors = UiSourceRules.Menu(menu);
                if (errors.Count > 0) throw new InvalidOperationException(menu.name + ": " + errors[0].Message);
            }
        }

        /// <summary>Validates draft metadata and an authored screen&#x27;s actual layout tree before writing files.</summary>
        /// <param name="asset">The specific UI source under review.</param>
        private static void ValidateContents(ScriptableObject asset)
        {
            ValidateMetadata(asset);
            if (!(asset is ScreenAsset screen)) return;
            if (!screen.Layout) return; // The default native generator's source rules were already checked.
            var view = screen.Layout.CloneTree(); // Explicit Create only; unexpected custom factories retain their normal exception route.
            var errors = screen.ValidateLayoutTree(view);
            if (errors.Count > 0) throw new UiDraftAdmissionException(screen.name + ": " + errors[0]);
        }
    }

    /// <summary>An ordinary source/layout admission finding before any files are written; callers show it inline.</summary>
    internal sealed class UiDraftAdmissionException : InvalidOperationException
    {
        /// <summary>Retains the actionable reason for declining draft creation.</summary>
        /// <param name="message">The result message shown to the author.</param>
        internal UiDraftAdmissionException(string message) : base(message) { }
    }
}
