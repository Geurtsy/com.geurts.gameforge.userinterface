// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using Geurts.GameForge.God;
using Geurts.GameForge.God.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Geurts.GameForge.UserInterface.Editor
{
    /// <summary>UI Toolkit draft controls embedding the existing themed Odin asset inspectors.</summary>
    internal sealed class UiCreationDraftView : VisualElement, IDisposable
    {
        private readonly UiCreationDraft _draft;
        private readonly List<UnityEditor.Editor> _editors = new List<UnityEditor.Editor>();
        private readonly List<Action> _refreshNames = new List<Action>();
        private readonly List<ForgeAuthoringSection> _sections = new List<ForgeAuthoringSection>();
        private readonly List<ForgeAuthoringValidation> _validation = new List<ForgeAuthoringValidation>();
        internal VisualElement CriticalControls { get; } = new VisualElement { name = "draft-critical-controls" };
        internal event Action Changed;
        internal IEnumerable<ForgeAuthoringObjectResult> Results
        {
            get { foreach (var cache in _validation) foreach (var result in cache.Results) yield return result; }
        }
        private readonly Button _create;
        private readonly HelpBox _availability;
        private readonly HelpBox _result;
        private bool _disposed;
        private bool _refreshing;
        private IVisualElementScheduledItem _refreshScheduled;

        /// <summary>Builds the owned draft editor with explicit completion and cancellation callbacks.</summary>
        /// <param name="draft">The owning draft for the proposed assets.</param>
        /// <param name="completed">The callback receiving the successfully created asset.</param>
        /// <param name="cancelled">The callback used when the draft is discarded.</param>
        internal UiCreationDraftView(UiCreationDraft draft, Action<ScriptableObject> completed, Action cancelled)
        {
            _draft = draft;
            name = "creation-draft";
            AddToClassList("forge-card");
            var heading = new Label("Edit before creation");
            heading.AddToClassList("forge-title");
            Add(heading);
            Add(new HelpBox("These are temporary drafts. Edit names and expand each asset to configure it with its normal Inspector. Create assets saves the edited set. Cancel, closing this window, entering Play or script reload discards unsaved drafts.", HelpBoxMessageType.Info));
            _availability = new HelpBox(string.Empty, HelpBoxMessageType.Info) { name = "draft-availability" };
            _create = new Button(() =>
            {
                if (!_draft.CanCreate(out string admission)) { ShowAdmission(admission); Refresh(); return; }
                try { completed(_draft.CreateAssets()); }
                catch (UiDraftAdmissionException error) { ShowAdmission(error.Message); Refresh(); }
                catch (Exception error)
                {
                    _result.text = "Failed: " + error.Message + " Any files already created are retained; existing files were not replaced.";
                    _result.messageType = HelpBoxMessageType.Error;
                    _result.style.display = DisplayStyle.Flex;
                    ForgeLog.Exception(error, null, "UserInterface");
                    Refresh();
                }
            }) { text = "Create assets", name = "commit-draft" };
            _create.AddToClassList("forge-primary");
            CriticalControls.Add(_availability);
            CriticalControls.Add(_create);
            CriticalControls.Add(new Button(cancelled) { text = "Cancel draft", name = "cancel-draft" });
            _result = new HelpBox(string.Empty, HelpBoxMessageType.Info) { name = "draft-result" };
            _result.style.display = DisplayStyle.None;
            CriticalControls.Add(_result);
            Add(CriticalControls);
            foreach (var entry in draft.Assets)
            {
                var cache = new ForgeAuthoringValidation(() => Evaluate(entry)); _validation.Add(cache);
                cache.Invalidated += ScheduleRefresh;
                var section = new ForgeAuthoringSection(entry.Asset.GetType().Name, "", cache, entry.Asset == draft.Primary, "Geurts.UI.Draft." + entry.Path);
                _sections.Add(section);
                var foldout = section.Controls;
                var filename = new TextField("File name") { value = entry.Asset.name };
                var destination = new Label(entry.Path);
                destination.style.whiteSpace = WhiteSpace.Normal;
                _refreshNames.Add(() =>
                {
                    if (!entry.Asset) return;
                    filename.SetValueWithoutNotify(entry.Asset.name);
                    destination.text = entry.Path;
                });
                filename.RegisterValueChangedCallback(evt =>
                {
                    Undo.RecordObject(entry.Asset, "Rename UI draft");
                    entry.Asset.name = evt.newValue;
                    destination.text = entry.Path;
                    Refresh();
                });
                foldout.Add(filename);
                foldout.Add(destination);
                var editor = entry.Asset is UiAuthoringAsset ? UnityEditor.Editor.CreateEditor(entry.Asset) :
                    UnityEditor.Editor.CreateEditor(entry.Asset, typeof(UiDraftPanelEditor));
                _editors.Add(editor);
                foldout.Add(new IMGUIContainer(() =>
                {
                    if (_disposed || !entry.Asset || !editor) return;
                    EditorGUI.BeginChangeCheck();
                    editor.OnInspectorGUI();
                    if (EditorGUI.EndChangeCheck()) Refresh();
                }));
                Add(section.Root);
            }
            Undo.undoRedoPerformed += Refresh;
            EditorApplication.projectChanged += Refresh;
            Refresh();
        }

        /// <summary>Provides shared source and draft admission findings for a temporary asset.</summary>
        /// <param name="entry">The temporary draft asset and its proposed destination.</param>
        /// <returns>The current checks for the selected draft entry.</returns>
        private IEnumerable<ForgeAuthoringObjectResult> Evaluate(UiDraftAsset entry)
        {
            yield return UiAuthoringRules.Source(entry.Asset);
            string issue = _draft.AssetAdmission(entry);
            bool busy = EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode;
            yield return new ForgeAuthoringObjectResult(entry.Asset ? entry.Asset.name + " / destination" : "Missing draft", busy ? FORGE_AUTHORING_STATE.UNAVAILABLE : FORGE_AUTHORING_STATE.CHECKED,
                issue == null || busy ? Array.Empty<ForgeAuthoringFinding>() : new[] { new ForgeAuthoringFinding("", "File name / references", issue) }, busy ? "Create in Edit Mode after compiling/importing." : entry.Path);
            yield return UiAuthoringRules.OperationEvidence(entry.Asset);
        }

        /// <summary>Updates draft findings, controls and the explanation beside the Create action.</summary>
        private void Refresh()
        {
            if (_disposed) return;
            _refreshScheduled?.Pause(); _refreshScheduled = null;
            _refreshing = true;
            try
            {
                foreach (var refresh in _refreshNames) refresh();
                foreach (var cache in _validation) cache.Invalidate();
                foreach (var section in _sections) section.Refresh();
                bool ready = _draft.CanCreate(out string reason);
                _create.SetEnabled(ready);
                _availability.text = ready ? "Ready: create " + _draft.Assets.Count + " edited assets at the paths shown below." : "Unavailable: " + reason;
                _availability.messageType = ready ? HelpBoxMessageType.Info : HelpBoxMessageType.Warning;
            }
            finally { _refreshing = false; }
            Changed?.Invoke();
        }

        /// <summary>Queues a single pending refresh for validation or authoring changes.</summary>
        private void ScheduleRefresh()
        {
            if (_disposed || _refreshing || _refreshScheduled != null) return;
            _refreshScheduled = schedule.Execute(() => { _refreshScheduled = null; if (!_disposed) Refresh(); });
        }

        /// <summary>Shows why draft creation is unavailable and how to correct the request.</summary>
        /// <param name="reason">The explanatory reason shown beside the affected control.</param>
        private void ShowAdmission(string reason)
        {
            _result.text = "Unavailable: " + reason + " Correct the draft and try again. No files were written.";
            _result.messageType = HelpBoxMessageType.Warning; _result.style.display = DisplayStyle.Flex;
        }

        /// <summary>Releases Inspector resources and cancels only unsaved draft objects.</summary>
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _refreshScheduled?.Pause(); _refreshScheduled = null;
            Undo.undoRedoPerformed -= Refresh;
            EditorApplication.projectChanged -= Refresh;
            foreach (var editor in _editors) if (editor) UnityEngine.Object.DestroyImmediate(editor);
            _editors.Clear();
            foreach (var section in _sections) section.Dispose(); _sections.Clear();
            foreach (var cache in _validation) cache.Dispose(); _validation.Clear(); Changed = null;
            _refreshNames.Clear();
            _draft.Dispose();
            CriticalControls.RemoveFromHierarchy();
            RemoveFromHierarchy();
        }
    }

    /// <summary>Hosts the shared themed inspector for temporary draft assets.</summary>
    internal sealed class UiDraftPanelEditor : ForgeThemedEditor { }
}
