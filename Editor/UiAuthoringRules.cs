// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Linq;
using Geurts.GameForge.God;
using Geurts.GameForge.God.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Geurts.GameForge.UserInterface.Editor
{
    /// <summary>Read-only actual source rules. Native views, callback wiring and device/input acceptance are never inferred from these metadata checks.</summary>
    public static class UiAuthoringRules
    {
        /// <summary>Reads the selected authored source and returns owner findings without creating native views or runtime services.</summary>
        /// <param name="value">The Object value checked or used by this operation; invalid inputs follow the owner&apos;s reported failure contract.</param>
        /// <returns>The ForgeAuthoringObjectResult result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static ForgeAuthoringObjectResult Source(Object value)
        {
            if (!value) return new ForgeAuthoringObjectResult("Missing source", FORGE_AUTHORING_STATE.UNAVAILABLE);
            var findings = new List<ForgeAuthoringFinding>();
            if (value is UiTheme theme)
                foreach (string error in theme.ValidateConfiguration()) findings.Add(ForgeAuthoringFinding.Detailed(error.Contains("Theme Id") ? "Identity" : error.Contains("font") || error.Contains("Font") ? "Fonts" : "Colors", "Configuration", error, ruleId: "theme_configuration", ownerPackageId: "com.geurts.gameforge.userinterface", remedy: "Correct the indicated source using the owner rule detail; inspection changes nothing."));
            else if (value is MenuAsset menu) findings.AddRange(UiSourceRules.Menu(menu).Select(Adapt));
            else if (value is ScreenAsset screen) findings.AddRange(UiSourceRules.Screen(screen).Select(Adapt));
            else if (value is UiFloatValue number && !UiFloatValue.IsFinite(number.DefaultValue)) findings.Add(ForgeAuthoringFinding.Detailed("Default", "Default Value", "Choose a finite default.", ruleId: "finite_default", ownerPackageId: "com.geurts.gameforge.userinterface", remedy: "Correct the indicated source using the owner rule detail; inspection changes nothing."));
            else if (!(value is UiAuthoringAsset)) return new ForgeAuthoringObjectResult(value.name, FORGE_AUTHORING_STATE.NOT_CHECKED, detail: "No shared source rule applies to this object.");
            return ForgeAuthoringObjectResult.Checked(value, findings.Select(finding => finding.Target.Label == "Missing object" ? finding.ForObject(value, finding.Field == "Menu" ? "_menu" : finding.Field == "Default Value" ? "_defaultValue" : finding.Field) : finding).ToArray());
        }
        /// <summary>Maps a domain finding to the shared Editor result with the original field and message.</summary>
        /// <param name="finding">The shared source finding to attribute to this owner.</param>
        /// <returns>The finding with User Interface ownership and remediation.</returns>
        private static ForgeAuthoringFinding Adapt(UiSourceRules.Finding finding) => ForgeAuthoringFinding.Detailed(finding.Section, finding.Field, finding.Message, ruleId: "source_configuration", ownerPackageId: "com.geurts.gameforge.userinterface", remedy: "Correct the indicated source using the owner rule detail; inspection changes nothing.");

        /// <summary>Separately reports operation evidence so clean metadata cannot certify layout factories or callback behavior.</summary>
        /// <param name="value">The Object value checked or used by this operation; invalid inputs follow the owner&apos;s reported failure contract.</param>
        /// <returns>The ForgeAuthoringObjectResult result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static ForgeAuthoringObjectResult OperationEvidence(Object value) => new ForgeAuthoringObjectResult(value ? value.name : "Missing source", value ? FORGE_AUTHORING_STATE.NOT_CHECKED : FORGE_AUTHORING_STATE.UNAVAILABLE,
            detail: value is ScreenAsset ? "Native UXML binding, navigation and callbacks require an explicit creation/preview/player check. Metadata evaluation never builds a view or reads live channels."
                : value is MenuAsset ? "Host, navigation, callback and input behavior require native operation acceptance."
                : "Listening, physical input, callback wiring and runtime presentation are not certified by source metadata.");

        /// <summary>Reads the supplied preference values and returns owner rules; unavailable preferences remain explicit.</summary>
        /// <param name="value">The UserInterfacePreferences value checked or used by this operation; invalid inputs follow the owner&apos;s reported failure contract.</param>
        /// <returns>The ForgeAuthoringObjectResult result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static ForgeAuthoringObjectResult Preferences(UserInterfacePreferences value)
        {
            if (value == null) return new ForgeAuthoringObjectResult("UI preferences", FORGE_AUTHORING_STATE.UNAVAILABLE, detail: "Enable UI Foundations in God to make its preferences available.");
            var findings = new List<ForgeAuthoringFinding>();
            if (UiSourceRules.NormalizeMaximumDepth(value.MaximumDepth) != value.MaximumDepth) findings.Add(ForgeAuthoringFinding.Detailed("Navigation", "MaximumDepth", "Choose a maximum navigation depth from 1 to 128. Runtime normalization is unchanged; inspection does not change this value.", ruleId: "navigation_depth", ownerPackageId: "com.geurts.gameforge.userinterface", remedy: "Correct the indicated source using the owner rule detail; inspection changes nothing."));
            return new ForgeAuthoringObjectResult("UI preferences", FORGE_AUTHORING_STATE.CHECKED, findings, "Player appearance choices and physical navigation remain separate runtime evidence.");
        }

        /// <summary>Checks authored component references without instantiating views, channels or runtime callbacks.</summary>
        /// <param name="value">The Object value checked or used by this operation; invalid inputs follow the owner&apos;s reported failure contract.</param>
        /// <returns>The ForgeAuthoringObjectResult result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static ForgeAuthoringObjectResult Component(Object value)
        {
            if (!value) return new ForgeAuthoringObjectResult("Missing component", FORGE_AUTHORING_STATE.UNAVAILABLE);
            var findings = new List<ForgeAuthoringFinding>();
            using (var data = new SerializedObject(value))
            {
                if (value is UserInterfaceHost host)
                {
                    if (!host.Menu || !host.Menu.Theme) findings.Add(ForgeAuthoringFinding.Detailed("Authoring source", "Menu", "Assign a Menu asset with a shared Theme.", ruleId: "menu_reference", ownerPackageId: "com.geurts.gameforge.userinterface", remedy: "Correct the indicated source using the owner rule detail; inspection changes nothing."));
                    else foreach (var issue in UiSourceRules.Menu(host.Menu)) findings.Add(ForgeAuthoringFinding.Detailed("Authoring source", issue.Field, host.Menu.name + ": " + issue.Message, ruleId: "menu_configuration", ownerPackageId: "com.geurts.gameforge.userinterface", remedy: "Correct the indicated source using the owner rule detail; inspection changes nothing."));
                    var renderer = host.GetComponent<PanelRenderer>(); var document = renderer ? null : host.GetComponent<UIDocument>();
                    if (renderer ? !renderer.panelSettings : !document || !document.panelSettings) findings.Add(ForgeAuthoringFinding.Detailed("Authoring source", "Panel Settings", "Assign Panel Settings to the existing Panel Renderer or supported UI Document. Inspection does not migrate or create a component.", ruleId: "panel_settings_reference", ownerPackageId: "com.geurts.gameforge.userinterface", remedy: "Correct the indicated source using the owner rule detail; inspection changes nothing."));
                    var actions = data.FindProperty("_gameplayActions").objectReferenceValue as UnityEngine.InputSystem.InputActionAsset;
                    var maps = data.FindProperty("_gameplayMaps");
                    if (actions) for (int index = 0; index < maps.arraySize; index++)
                    {
                        string map = maps.GetArrayElementAtIndex(index).stringValue;
                        if (string.Equals(map, "UI", StringComparison.OrdinalIgnoreCase)) findings.Add(ForgeAuthoringFinding.Detailed("Optional gameplay input", "Map " + index, "Keep the UI action map enabled.", ruleId: "ui_input_map", ownerPackageId: "com.geurts.gameforge.userinterface", remedy: "Correct the indicated source using the owner rule detail; inspection changes nothing."));
                        else if (string.IsNullOrWhiteSpace(map) || actions.FindActionMap(map) == null) findings.Add(ForgeAuthoringFinding.Detailed("Optional gameplay input", "Map " + index, "Gameplay map not found: " + map, ruleId: "gameplay_input_map", ownerPackageId: "com.geurts.gameforge.userinterface", remedy: "Correct the indicated source using the owner rule detail; inspection changes nothing."));
                    }
                }
                else
                {
                    var source = data.FindProperty(value is UiActionListener ? "_action" : "_value");
                    if (source == null) return new ForgeAuthoringObjectResult(value.name, FORGE_AUTHORING_STATE.NOT_CHECKED, detail: "No component source rule registered.");
                    if (!source.objectReferenceValue) findings.Add(ForgeAuthoringFinding.Detailed("Source", source.displayName, "Assign the existing action or typed value source. Inspection creates nothing.", target: ForgeTarget.Capture(value, source.propertyPath), ruleId: "value_source_reference", ownerPackageId: "com.geurts.gameforge.userinterface", remedy: "Correct the indicated source using the owner rule detail; inspection changes nothing."));
                }
            }
            return ForgeAuthoringObjectResult.Checked(value, findings.Select(finding => finding.Target.Label == "Missing object" ? finding.ForObject(value, finding.Field == "Menu" ? "_menu" : finding.Field == "Default Value" ? "_defaultValue" : finding.Field) : finding).ToArray());
        }
    }

    /// <summary>Keeps UI preference validation attached to the current preference owner in the Editor.</summary>
    [InitializeOnLoad]
    internal static class UiPreferencesValidation
    {
        private static IDisposable _registration;
        private static UserInterfacePreferences _observed;
        private static int _depth;
        private static bool _logging;
        /// <summary>Registers the initial validator and subscribes to Editor lifecycle boundaries.</summary>
        static UiPreferencesValidation() { Register(); EditorApplication.update += Observe; AssemblyReloadEvents.beforeAssemblyReload += Dispose; EditorApplication.quitting += Dispose; }
        /// <summary>Replaces the active preference validation registration and disposes the old token.</summary>
        private static void Register() { var previous = _registration; _registration = ForgeSettingsValidationRegistry.Register<UserInterfacePreferences>(UiAuthoringRules.Preferences); previous?.Dispose(); }
        /// <summary>Observes preference store replacement and refreshes registration when its owner changes.</summary>
        private static void Observe()
        {
            var current = (BrickHost.Current?.Find(UserInterfaceBrick.PackageId)?.Brick as UserInterfaceBrick)?.Preferences;
            if (ReferenceEquals(current, _observed) && (current == null || current.MaximumDepth == _depth && current.LogNavigation == _logging)) return;
            _observed = current; _depth = current?.MaximumDepth ?? 0; _logging = current?.LogNavigation ?? false; Register();
        }
        /// <summary>Withdraws callbacks and releases the current preference validation registration.</summary>
        private static void Dispose() { EditorApplication.update -= Observe; AssemblyReloadEvents.beforeAssemblyReload -= Dispose; EditorApplication.quitting -= Dispose; _registration?.Dispose(); _registration = null; _observed = null; }
    }
}
