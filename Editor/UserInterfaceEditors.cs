// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using Geurts.GameForge.God.Editor;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Geurts.GameForge.UserInterface.Editor
{
    /// <summary>Shared Odin authoring Inspector with exact-asset automatic Play Mode persistence status.</summary>
    public abstract class UiAuthoringEditor : ForgeThemedEditor
    {
        private ForgeEditorTheme _statusTheme;
        protected virtual string AuthoringHelp => null;
        /// <summary>Collects source findings and operation evidence for each inspected authoring asset.</summary>
        /// <returns>The read-only validation results grouped by selected asset.</returns>
        protected override IEnumerable<ForgeAuthoringObjectResult> EvaluateAuthoring()
        {
            foreach (var item in targets) { yield return UiAuthoringRules.Source(item); yield return UiAuthoringRules.OperationEvidence(item); }
        }
        /// <summary>Tracks the selected source assets and subscribes to persistence status updates.</summary>
        protected override void OnEnable()
        {
            base.OnEnable();
            foreach (var item in targets) if (item is UiAuthoringAsset asset) UiAuthoringPersistence.Track(asset);
            UiAuthoringPersistence.StatusChanged += Saved;
        }
        /// <summary>Repaints only when a save result changes for a selected asset.</summary>
        /// <param name="asset">The owned UI source whose saved or validation state is being observed.</param>
        private void Saved(UiAuthoringAsset asset) { foreach (var item in targets) if (item == asset) Repaint(); }
        /// <summary>Draws persistent source authoring with truthful save feedback and retry on failures.</summary>
        public override void OnInspectorGUI()
        {
            _statusTheme = _statusTheme ?? new ForgeEditorTheme();
            using (_statusTheme.Scope())
            {
                if (targets.Length == 1 && UiCreationDraft.IsDraft(target))
                {
                    EditorGUILayout.HelpBox("Draft: edit before creation. No asset file exists yet. Use Create assets to save, or Cancel draft to discard.", MessageType.Info);
                    base.OnInspectorGUI();
                    return;
                }
                EditorGUILayout.HelpBox(UiAuthoringPersistence.WorkflowLabel + ". Player Appearance choices are stored separately.", MessageType.Info);
                if (!string.IsNullOrEmpty(AuthoringHelp)) EditorGUILayout.HelpBox(AuthoringHelp, MessageType.Info);
                var serializedBefore = new string[targets.Length];
                for (int index = 0; index < targets.Length; index++)
                    if (targets[index] is UiAuthoringAsset source) serializedBefore[index] = EditorJsonUtility.ToJson(source);
                EditorGUI.BeginChangeCheck();
                base.OnInspectorGUI();
                if (EditorGUI.EndChangeCheck())
                    for (int index = 0; index < targets.Length; index++)
                        if (targets[index] is UiAuthoringAsset asset && serializedBefore[index] != EditorJsonUtility.ToJson(asset))
                            UiAuthoringPersistence.MarkChanged(asset);
                foreach (var item in targets)
                {
                    if (!(item is UiAuthoringAsset asset)) continue;
                    var status = UiAuthoringPersistence.GetStatus(asset);
                    var severity = status.State == UI_AUTHORING_SAVE_STATE.FAILED ? MessageType.Error : status.State == UI_AUTHORING_SAVE_STATE.UNAVAILABLE ? MessageType.Warning : MessageType.Info;
                    EditorGUILayout.HelpBox(status.State + ": " + status.Message, severity);
                    if ((status.State == UI_AUTHORING_SAVE_STATE.FAILED || status.State == UI_AUTHORING_SAVE_STATE.UNAVAILABLE) && GUILayout.Button("Retry saving this asset")) UiAuthoringPersistence.Save(asset);
                }
            }
        }
        /// <summary>Untracks selected sources and withdraws persistence and theme resources.</summary>
        protected override void OnDisable()
        {
            UiAuthoringPersistence.StatusChanged -= Saved;
            foreach (var item in targets) if (item is UiAuthoringAsset asset) UiAuthoringPersistence.Untrack(asset);
            _statusTheme?.Dispose(); _statusTheme = null;
            base.OnDisable();
        }
    }
    /// <summary>Shows host validation and the explicit migration from UI Document to Panel Renderer.</summary>
    [CustomEditor(typeof(UserInterfaceHost)), CanEditMultipleObjects]
    internal sealed class UserInterfaceHostEditor : ForgeThemedEditor
    {
        /// <summary>Collects component findings and operation evidence for each selected host.</summary>
        /// <returns>The read-only results for the inspected hosts.</returns>
        protected override IEnumerable<ForgeAuthoringObjectResult> EvaluateAuthoring()
        {
            foreach (var item in targets) { yield return UiAuthoringRules.Component(item); yield return UiAuthoringRules.OperationEvidence(item); }
        }
        private ForgeEditorTheme _upgradeTheme;
        private string _upgradeError;

        /// <summary>Draws the explicit host upgrade and its current eligibility and failure feedback.</summary>
        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();
            if (targets.Length != 1 || !(target is UserInterfaceHost host) || !host.GetComponent<UnityEngine.UIElements.UIDocument>()) return;
            _upgradeTheme = _upgradeTheme ?? new ForgeEditorTheme();
            using (_upgradeTheme.Scope())
            {
                EditorGUILayout.HelpBox("This host uses Unity's legacy UI Document. Upgrade to Panel Renderer to remove its migration warning. Your Menu, Theme and panel configuration are retained. Other scripts that access UI Document must be updated first.", MessageType.Info);
                bool available = UiPanelUpgradeUtility.CanUpgrade(host, out string reason);
                if (!available) EditorGUILayout.HelpBox(reason, MessageType.Warning);
                using (new EditorGUI.DisabledScope(!available))
                    if (GUILayout.Button("Upgrade to Panel Renderer") && EditorUtility.DisplayDialog("Upgrade menu host?",
                        "Replace the UI Document on '" + host.name + "' with a Panel Renderer? Menu and panel settings are retained. This affects only this host, supports Undo, and does not save the scene or prefab.", "Upgrade", "Cancel"))
                        try { UiPanelUpgradeUtility.Upgrade(host); _upgradeError = null; }
                        catch (System.Exception error) { _upgradeError = error.Message; }
                if (!string.IsNullOrEmpty(_upgradeError)) EditorGUILayout.HelpBox("Upgrade failed: " + _upgradeError, MessageType.Error);
            }
        }

        /// <summary>Disposes the upgrade theme and releases shared inspector resources.</summary>
        protected override void OnDisable() { _upgradeTheme?.Dispose(); _upgradeTheme = null; base.OnDisable(); }
    }
    /// <summary>Provides shared source validation and save feedback for authored screens.</summary>
    [CustomEditor(typeof(ScreenAsset)), CanEditMultipleObjects]
    internal sealed class ScreenAssetEditor : UiAuthoringEditor { }
    /// <summary>Provides shared source validation and save feedback for authored menus.</summary>
    [CustomEditor(typeof(MenuAsset)), CanEditMultipleObjects]
    internal sealed class MenuAssetEditor : UiAuthoringEditor { }
    /// <summary>Provides shared source validation and save feedback for authored actions.</summary>
    [CustomEditor(typeof(UiAction)), CanEditMultipleObjects]
    internal sealed class UiActionEditor : UiAuthoringEditor { }
    /// <summary>Explains authored defaults, transient values and scene callbacks in value inspectors.</summary>
    internal abstract class UiValueEditor : UiAuthoringEditor
    {
        protected override string AuthoringHelp => "Default Value is authored configuration. Runtime Value is session state and is not saved. User changes invoke the typed callbacks; SetValue updates connected controls without invoking game callbacks. Use a value listener for scene objects.";
    }
    /// <summary>Provides typed default-value authoring for boolean UI values.</summary>
    [CustomEditor(typeof(UiBoolValue)), CanEditMultipleObjects]
    internal sealed class UiBoolValueEditor : UiValueEditor { }
    /// <summary>Provides typed default-value authoring for floating-point UI values.</summary>
    [CustomEditor(typeof(UiFloatValue)), CanEditMultipleObjects]
    internal sealed class UiFloatValueEditor : UiValueEditor { }
    /// <summary>Provides typed default-value authoring for string UI values.</summary>
    [CustomEditor(typeof(UiStringValue)), CanEditMultipleObjects]
    internal sealed class UiStringValueEditor : UiValueEditor { }
    /// <summary>Shows shared validation and scene ownership guidance for listener components.</summary>
    internal abstract class UiSceneListenerEditor : ForgeThemedEditor
    {
        /// <summary>Collects source findings and operation evidence for each selected scene listener.</summary>
        /// <returns>The read-only results for the inspected listener components.</returns>
        protected override IEnumerable<ForgeAuthoringObjectResult> EvaluateAuthoring()
        {
            foreach (var item in targets) { yield return UiAuthoringRules.Component(item); yield return UiAuthoringRules.OperationEvidence(item); }
        }
        private ForgeEditorTheme _noteTheme;
        /// <summary>Draws scene and prefab callback guidance above the shared listener inspector.</summary>
        public override void OnInspectorGUI()
        {
            _noteTheme = _noteTheme ?? new ForgeEditorTheme();
            using (_noteTheme.Scope())
            {
                EditorGUILayout.HelpBox("Scene callback wiring uses Unity's scene/prefab workflow. Configure it before Play or edit the prefab source. Menu, Screen, Action, Value and Theme source assets support automatic Play Mode saving; live values are not authoring changes.", MessageType.Info);
                base.OnInspectorGUI();
            }
        }
        /// <summary>Disposes the listener note theme and releases shared inspector resources.</summary>
        protected override void OnDisable() { _noteTheme?.Dispose(); _noteTheme = null; base.OnDisable(); }
    }
    /// <summary>Provides callback authoring for scene listeners wired to UI actions.</summary>
    [CustomEditor(typeof(UiActionListener)), CanEditMultipleObjects]
    internal sealed class UiActionListenerEditor : UiSceneListenerEditor { }
    /// <summary>Provides callback authoring for scene listeners wired to boolean values.</summary>
    [CustomEditor(typeof(UiBoolValueListener)), CanEditMultipleObjects]
    internal sealed class UiBoolValueListenerEditor : UiSceneListenerEditor { }
    /// <summary>Provides callback authoring for scene listeners wired to floating-point values.</summary>
    [CustomEditor(typeof(UiFloatValueListener)), CanEditMultipleObjects]
    internal sealed class UiFloatValueListenerEditor : UiSceneListenerEditor { }
    /// <summary>Provides callback authoring for scene listeners wired to string values.</summary>
    [CustomEditor(typeof(UiStringValueListener)), CanEditMultipleObjects]
    internal sealed class UiStringValueListenerEditor : UiSceneListenerEditor { }
}
