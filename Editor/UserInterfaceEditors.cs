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
        protected override IEnumerable<ForgeAuthoringObjectResult> EvaluateAuthoring()
        {
            foreach (var item in targets) { yield return UiAuthoringRules.Source(item); yield return UiAuthoringRules.OperationEvidence(item); }
        }
        protected override void OnEnable()
        {
            base.OnEnable();
            foreach (var item in targets) if (item is UiAuthoringAsset asset) UiAuthoringPersistence.Track(asset);
            UiAuthoringPersistence.StatusChanged += Saved;
        }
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
        protected override void OnDisable()
        {
            UiAuthoringPersistence.StatusChanged -= Saved;
            foreach (var item in targets) if (item is UiAuthoringAsset asset) UiAuthoringPersistence.Untrack(asset);
            _statusTheme?.Dispose(); _statusTheme = null;
            base.OnDisable();
        }
    }
    [CustomEditor(typeof(UserInterfaceHost)), CanEditMultipleObjects]
    internal sealed class UserInterfaceHostEditor : ForgeThemedEditor
    {
        protected override IEnumerable<ForgeAuthoringObjectResult> EvaluateAuthoring()
        {
            foreach (var item in targets) { yield return UiAuthoringRules.Component(item); yield return UiAuthoringRules.OperationEvidence(item); }
        }
        private ForgeEditorTheme _upgradeTheme;
        private string _upgradeError;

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

        protected override void OnDisable() { _upgradeTheme?.Dispose(); _upgradeTheme = null; base.OnDisable(); }
    }
    [CustomEditor(typeof(ScreenAsset)), CanEditMultipleObjects]
    internal sealed class ScreenAssetEditor : UiAuthoringEditor { }
    [CustomEditor(typeof(MenuAsset)), CanEditMultipleObjects]
    internal sealed class MenuAssetEditor : UiAuthoringEditor { }
    [CustomEditor(typeof(UiAction)), CanEditMultipleObjects]
    internal sealed class UiActionEditor : UiAuthoringEditor { }
    internal abstract class UiValueEditor : UiAuthoringEditor
    {
        protected override string AuthoringHelp => "Default Value is authored configuration. Runtime Value is session state and is not saved. User changes invoke the typed callbacks; SetValue updates connected controls without invoking game callbacks. Use a value listener for scene objects.";
    }
    [CustomEditor(typeof(UiBoolValue)), CanEditMultipleObjects]
    internal sealed class UiBoolValueEditor : UiValueEditor { }
    [CustomEditor(typeof(UiFloatValue)), CanEditMultipleObjects]
    internal sealed class UiFloatValueEditor : UiValueEditor { }
    [CustomEditor(typeof(UiStringValue)), CanEditMultipleObjects]
    internal sealed class UiStringValueEditor : UiValueEditor { }
    internal abstract class UiSceneListenerEditor : ForgeThemedEditor
    {
        protected override IEnumerable<ForgeAuthoringObjectResult> EvaluateAuthoring()
        {
            foreach (var item in targets) { yield return UiAuthoringRules.Component(item); yield return UiAuthoringRules.OperationEvidence(item); }
        }
        private ForgeEditorTheme _noteTheme;
        public override void OnInspectorGUI()
        {
            _noteTheme = _noteTheme ?? new ForgeEditorTheme();
            using (_noteTheme.Scope())
            {
                EditorGUILayout.HelpBox("Scene callback wiring uses Unity's scene/prefab workflow. Configure it before Play or edit the prefab source. Menu, Screen, Action, Value and Theme source assets support automatic Play Mode saving; live values are not authoring changes.", MessageType.Info);
                base.OnInspectorGUI();
            }
        }
        protected override void OnDisable() { _noteTheme?.Dispose(); _noteTheme = null; base.OnDisable(); }
    }
    [CustomEditor(typeof(UiActionListener)), CanEditMultipleObjects]
    internal sealed class UiActionListenerEditor : UiSceneListenerEditor { }
    [CustomEditor(typeof(UiBoolValueListener)), CanEditMultipleObjects]
    internal sealed class UiBoolValueListenerEditor : UiSceneListenerEditor { }
    [CustomEditor(typeof(UiFloatValueListener)), CanEditMultipleObjects]
    internal sealed class UiFloatValueListenerEditor : UiSceneListenerEditor { }
    [CustomEditor(typeof(UiStringValueListener)), CanEditMultipleObjects]
    internal sealed class UiStringValueListenerEditor : UiSceneListenerEditor { }
}
