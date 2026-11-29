// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections;
using System.IO;
using System.Threading.Tasks;
using Geurts.GameForge.UserInterface.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Geurts.GameForge.UserInterface.Tests
{
    /// <summary>Checks actual serialized writes and ownership exclusions without saving scenes or the whole project.</summary>
    public sealed class UiAuthoringPersistenceTests
    {
        private string _folder;
        private UiPersistenceTestAsset _asset;

        /// <summary>Creates a uniquely owned test asset through Unity's asset API.</summary>
        [SetUp]
        public void SetUp()
        {
            _folder = "Assets/UiPersistenceTests_" + Guid.NewGuid().ToString("N");
            AssetDatabase.CreateFolder("Assets", Path.GetFileName(_folder));
            _asset = CreateAsset("Source");
            UiAuthoringPersistence.Track(_asset);
        }

        /// <summary>Removes only the uniquely owned test folder and restores any changed file permission.</summary>
        [TearDown]
        public void TearDown()
        {
            UiAuthoringPersistence.Untrack(_asset);
            if (_asset)
            {
                string path = AssetDatabase.GetAssetPath(_asset);
                if (File.Exists(path)) File.SetAttributes(path, File.GetAttributes(path) & ~FileAttributes.ReadOnly);
                Undo.ClearUndo(_asset);
            }
            AssetDatabase.DeleteAsset(_folder);
        }

        /// <summary>Confirms saving one asset never writes a different dirty asset.</summary>
        [Test]
        public void ExactAssetSaveLeavesUnrelatedDirtyAssetOnDiskUnchanged()
        {
            UiPersistenceTestAsset unrelated = CreateAsset("Unrelated");
            string unrelatedPath = AssetDatabase.GetAssetPath(unrelated);
            byte[] unchanged = File.ReadAllBytes(unrelatedPath);
            unrelated.Value = "unrelated in-memory work";
            EditorUtility.SetDirty(unrelated);
            _asset.Value = "saved source authoring";
            UiAuthoringPersistence.MarkChanged(_asset);
            Assert.That(UiAuthoringPersistence.Save(_asset), Is.True);
            Assert.That(EditorUtility.IsDirty(_asset), Is.False);
            Assert.That(File.ReadAllText(AssetDatabase.GetAssetPath(_asset)), Does.Contain("saved source authoring"));
            Assert.That(File.ReadAllBytes(unrelatedPath), Is.EqualTo(unchanged));
            Assert.That(EditorUtility.IsDirty(unrelated), Is.True);
            Assert.That(UiAuthoringPersistence.GetStatus(_asset).State, Is.EqualTo(UI_AUTHORING_SAVE_STATE.SAVED));
        }

        /// <summary>Confirms initial validation of a clean imported asset does not write or claim a save.</summary>
        [Test]
        public void CleanValidationDoesNotWriteOrClaimASave()
        {
            string path = AssetDatabase.GetAssetPath(_asset);
            byte[] before = File.ReadAllBytes(path);
            DateTime timestamp = File.GetLastWriteTimeUtc(path);
            _asset.RequestValidation();
            Assert.That(UiAuthoringPersistence.Flush(), Is.True);
            Assert.That(File.ReadAllBytes(path), Is.EqualTo(before));
            Assert.That(File.GetLastWriteTimeUtc(path), Is.EqualTo(timestamp));
            Assert.That(UiAuthoringPersistence.GetStatus(_asset).State, Is.EqualTo(UI_AUTHORING_SAVE_STATE.READY));
        }

        /// <summary>Confirms loading-thread validation defers its actual write to the main thread.</summary>
        [Test]
        public void WorkerValidationQueuesAndMainThreadFlushSaves()
        {
            _asset.Value = "queued from validation worker";
            EditorUtility.SetDirty(_asset);
            Task.Run(() => _asset.RequestValidation()).GetAwaiter().GetResult();
            Assert.That(EditorUtility.IsDirty(_asset), Is.True);
            Assert.That(UiAuthoringPersistence.Flush(), Is.True);
            Assert.That(File.ReadAllText(AssetDatabase.GetAssetPath(_asset)), Does.Contain("queued from validation worker"));
        }

        /// <summary>Rejects transient runtime copies as sources of persistent authoring data.</summary>
        [Test]
        public void RuntimeCloneCannotBeSavedAsAuthoring()
        {
            var clone = UnityEngine.Object.Instantiate(_asset);
            try
            {
                Assert.That(UiAuthoringPersistence.CanSave(clone, out _, out string reason), Is.False);
                Assert.That(reason, Does.Contain("Temporary"));
                Assert.That(UiAuthoringPersistence.Save(clone), Is.False);
            }
            finally { UnityEngine.Object.DestroyImmediate(clone); }
        }

        /// <summary>Confirms read-only files produce an actionable state without a write.</summary>
        [Test]
        public void ReadOnlySourceReportsUnavailableWithoutChangingFile()
        {
            string path = AssetDatabase.GetAssetPath(_asset);
            byte[] before = File.ReadAllBytes(path);
            _asset.Value = "must remain pending";
            EditorUtility.SetDirty(_asset);
            File.SetAttributes(path, File.GetAttributes(path) | FileAttributes.ReadOnly);
            try
            {
                Assert.That(UiAuthoringPersistence.Save(_asset), Is.False);
                Assert.That(UiAuthoringPersistence.GetStatus(_asset).Message, Does.Contain("read-only"));
                Assert.That(File.ReadAllBytes(path), Is.EqualTo(before));
                _asset.RequestValidation();
                Assert.That(UiAuthoringPersistence.Flush(), Is.False, "Flush must not report success when a queued dirty authoring source cannot be saved.");
            }
            finally { File.SetAttributes(path, File.GetAttributes(path) & ~FileAttributes.ReadOnly); }
        }

        /// <summary>Retry after restored write access reports the current clean state instead of a stale failure.</summary>
        [Test]
        public void RetryingCleanSourceAfterRestoringWriteAccessReportsReady()
        {
            string path = AssetDatabase.GetAssetPath(_asset);
            File.SetAttributes(path, File.GetAttributes(path) | FileAttributes.ReadOnly);
            try
            {
                Assert.That(UiAuthoringPersistence.Save(_asset), Is.False);
                Assert.That(UiAuthoringPersistence.GetStatus(_asset).State, Is.EqualTo(UI_AUTHORING_SAVE_STATE.UNAVAILABLE));
            }
            finally { File.SetAttributes(path, File.GetAttributes(path) & ~FileAttributes.ReadOnly); }
            Assert.That(UiAuthoringPersistence.Save(_asset), Is.True);
            Assert.That(UiAuthoringPersistence.GetStatus(_asset).State, Is.EqualTo(UI_AUTHORING_SAVE_STATE.READY));
            Assert.That(UiAuthoringPersistence.GetStatus(_asset).LastSavedUtc, Is.EqualTo(default(DateTime)));
        }

        /// <summary>Rejects files containing multiple assets to prevent writing unrelated embedded data.</summary>
        [Test]
        public void EmbeddedAssetFileIsNotPartiallySaved()
        {
            var child = ScriptableObject.CreateInstance<UiPersistenceTestAsset>();
            AssetDatabase.AddObjectToAsset(child, _asset);
            Assert.That(UiAuthoringPersistence.CanSave(child, out _, out _), Is.False);
            Assert.That(UiAuthoringPersistence.CanSave(_asset, out _, out _), Is.False);
        }

        /// <summary>Rejects temporary callback/configuration targets that Unity could not retain after restart.</summary>
        [Test]
        public void TemporaryObjectReferenceCannotBeSilentlyLostOnSave()
        {
            var temporary = ScriptableObject.CreateInstance<UiPersistenceTestAsset>();
            try
            {
                _asset.Reference = temporary;
                EditorUtility.SetDirty(_asset);
                Assert.That(UiAuthoringPersistence.CanSave(_asset, out _, out string reason), Is.False);
                Assert.That(reason, Does.Contain("scene and temporary object references"));
                Assert.That(UiAuthoringPersistence.Save(_asset), Is.False);
            }
            finally { _asset.Reference = null; UnityEngine.Object.DestroyImmediate(temporary); }
        }

        /// <summary>Confirms exact-asset saving leaves ordinary Unity Undo and Redo functional.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator UndoAndRedoRemainAvailableAfterExactAssetSave()
        {
            Undo.RecordObject(_asset, "Author test UI");
            _asset.Value = "authored change";
            EditorUtility.SetDirty(_asset);
            Undo.FlushUndoRecordObjects();
            UiAuthoringPersistence.MarkChanged(_asset);
            Assert.That(UiAuthoringPersistence.Save(_asset), Is.True);
            yield return FlushTargetedChange(Undo.PerformUndo);
            Assert.That(_asset.Value, Is.EqualTo("baseline"));
            Assert.That(File.ReadAllText(AssetDatabase.GetAssetPath(_asset)), Does.Contain("baseline"));
            yield return FlushTargetedChange(Undo.PerformRedo);
            Assert.That(_asset.Value, Is.EqualTo("authored change"));
            Assert.That(File.ReadAllText(AssetDatabase.GetAssetPath(_asset)), Does.Contain("authored change"));
        }

        /// <summary>An Undo must not persist pre-existing dirty data in a different inspected authoring source.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator UndoLeavesPreviouslyDirtyInspectedSourceUntouched() => UndoPreservesOtherInspectedSources(false);

        /// <summary>Unrelated dirty data remains untouched even when written after the Inspector begins tracking it.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator UndoLeavesSourceDirtiedAfterInspectorTrackingUntouched() => UndoPreservesOtherInspectedSources(true);

        /// <summary>Checks that target-aware Undo preserves dirty work in another inspected asset.</summary>
        /// <param name="dirtyAfterTracking">Whether the unrelated fixture asset becomes dirty after it is tracked.</param>
        /// <returns>The coroutine coordinating Editor and Play Mode transitions.</returns>
        private IEnumerator UndoPreservesOtherInspectedSources(bool dirtyAfterTracking)
        {
            UiPersistenceTestAsset unrelated = CreateAsset("OtherInspectedSource");
            UiPersistenceTestAsset unchanged = CreateAsset("UnchangedInspectedSource");
            yield return null;
            UiAuthoringPersistence.Flush();
            string path = AssetDatabase.GetAssetPath(unrelated);
            byte[] before = File.ReadAllBytes(path);
            string unchangedPath = AssetDatabase.GetAssetPath(unchanged);
            DateTime unchangedTimestamp = File.GetLastWriteTimeUtc(unchangedPath);
            if (dirtyAfterTracking) UiAuthoringPersistence.Track(unrelated);
            unrelated.Value = "pre-existing unrelated unsaved work";
            EditorUtility.SetDirty(unrelated);
            if (!dirtyAfterTracking) UiAuthoringPersistence.Track(unrelated);
            UiAuthoringPersistence.Track(unchanged);
            try
            {
                Undo.RecordObject(_asset, "Edit only the intended source");
                _asset.Value = "intended source edit";
                EditorUtility.SetDirty(_asset);
                Undo.FlushUndoRecordObjects();
                UiAuthoringPersistence.MarkChanged(_asset);
                Assert.That(UiAuthoringPersistence.Save(_asset), Is.True);
                yield return FlushTargetedChange(Undo.PerformUndo);
                Assert.That(_asset.Value, Is.EqualTo("baseline"));
                Assert.That(File.ReadAllText(AssetDatabase.GetAssetPath(_asset)), Does.Contain("baseline"));
                Assert.That(File.ReadAllBytes(path), Is.EqualTo(before));
                Assert.That(EditorUtility.IsDirty(unrelated), Is.True);
                Assert.That(unrelated.Value, Is.EqualTo("pre-existing unrelated unsaved work"));
                Assert.That(EditorUtility.IsDirty(unchanged), Is.False);
                Assert.That(File.GetLastWriteTimeUtc(unchangedPath), Is.EqualTo(unchangedTimestamp));
            }
            finally { UiAuthoringPersistence.Untrack(unrelated); UiAuthoringPersistence.Untrack(unchanged); }
        }

        /// <summary>Applies a targeted fixture edit and waits for its owned persistence work.</summary>
        /// <param name="change">The fixture edit that should trigger the targeted save.</param>
        /// <returns>The coroutine observing the owned save boundary.</returns>
        private IEnumerator FlushTargetedChange(Action change)
        {
            EntityId expectedId = _asset.GetEntityId();
            bool observed = false, saved = false;
            void Changed(ref ObjectChangeEventStream changes)
            {
                for (int index = 0; index < changes.length; index++)
                {
                    if (changes.GetEventType(index) != ObjectChangeKind.ChangeAssetObjectProperties) continue;
                    changes.GetChangeAssetObjectPropertiesEvent(index, out var target);
                    if (target.entityId != expectedId) continue;
                    // Production subscribed first and has queued the exact target. Edit Mode deliberately
                    // does not autosave, so explicitly flush here before its normal update consumes the queue.
                    observed = true;
                    saved = UiAuthoringPersistence.Flush();
                    break;
                }
            }
            ObjectChangeEvents.changesPublished += Changed;
            try
            {
                change();
                for (int frame = 0; frame < 20 && !observed; frame++) yield return null;
                Assert.That(observed, Is.True, "Unity must publish the affected asset for Undo/Redo.");
                Assert.That(saved, Is.True, "The exact affected source must save successfully when explicitly flushed.");
            }
            finally { ObjectChangeEvents.changesPublished -= Changed; }
        }

        /// <summary>Creates one test authoring asset under the fixture&#x27;s owned path.</summary>
        /// <param name="name">The name used to find or create the specific fixture item.</param>
        /// <returns>The saved fixture source.</returns>
        private UiPersistenceTestAsset CreateAsset(string name)
        {
            var asset = ScriptableObject.CreateInstance<UiPersistenceTestAsset>();
            asset.Value = "baseline";
            AssetDatabase.CreateAsset(asset, _folder + "/" + name + ".asset");
            AssetDatabase.SaveAssetIfDirty(asset);
            return asset;
        }
    }
}
