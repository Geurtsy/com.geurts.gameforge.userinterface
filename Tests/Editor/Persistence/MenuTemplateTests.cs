// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Linq;
using Geurts.GameForge.UserInterface.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.UIElements;

namespace Geurts.GameForge.UserInterface.Tests
{
    /// <summary>Imports actual editable template UXML and checks local demo ownership without changing game settings.</summary>
    public sealed class MenuTemplateTests
    {
        private string _folder;
        private MenuAsset _menu;

        /// <summary>Creates only a uniquely owned template folder through the supported authoring API.</summary>
        [SetUp]
        public void SetUp()
        {
            _folder = "Assets/_Project/UI/MenuTemplateTests_" + Guid.NewGuid().ToString("N");
            _menu = MenuTemplateUtility.Create(_folder);
        }

        /// <summary>Removes only this test's generated assets.</summary>
        [TearDown]
        public void TearDown() { if (!string.IsNullOrEmpty(_folder)) AssetDatabase.DeleteAsset(_folder); }

        /// <summary>Asserts generated Host Uses Panel Renderer With The Authored Menu And Panel using isolated fixture state.</summary>
        [Test]
        public void GeneratedHostUsesPanelRendererWithTheAuthoredMenuAndPanel()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(_folder + "/UI_UserInterface_MenuHost.prefab");
            Assert.That(prefab.GetComponent<UIDocument>(), Is.Null);
            Assert.That(prefab.GetComponent<PanelRenderer>().panelSettings, Is.Not.Null);
            Assert.That(prefab.GetComponent<UserInterfaceHost>().Menu, Is.SameAs(_menu));
        }

        /// <summary>Additional screens are saved, use ordered controls and preserve all previous menu configuration.</summary>
        [Test]
        public void AdditionalScreenIsSavedAndAppendedWithoutChangingExistingScreens()
        {
            var existing = _menu.Screens;
            var theme = _menu.Theme;
            var pauseOpened = _menu.PauseOpened;
            var mainPath = AssetDatabase.GetAssetPath(existing[0]);
            byte[] mainBytes = File.ReadAllBytes(mainPath);
            var unrelated = existing[1];
            var unrelatedPath = AssetDatabase.GetAssetPath(unrelated);
            byte[] unrelatedBytes = File.ReadAllBytes(unrelatedPath);
            unrelated.ConfigurePresentation("Unsaved pause title", "Keep this dirty");
            EditorUtility.SetDirty(unrelated);

            var added = MenuScreenUtility.CreateAndAdd(_menu, "credits", "Credits");
            string path = AssetDatabase.GetAssetPath(added);
            Assert.That(path, Is.EqualTo(_folder + "/Screens/DATA_UserInterface_CreditsScreen.asset"));
            Assert.That(_menu.Screens.Take(existing.Length), Is.EqualTo(existing));
            Assert.That(_menu.Screens.Last(), Is.SameAs(added));
            Assert.That(_menu.Theme, Is.SameAs(theme));
            Assert.That(_menu.InitialScreenId, Is.EqualTo("main"));
            Assert.That(_menu.PauseScreenId, Is.EqualTo("pause"));
            Assert.That(_menu.PauseOpened, Is.SameAs(pauseOpened));
            Assert.That(added.Layout, Is.Null);
            Assert.That(added.Title, Is.EqualTo("Credits"));
            Assert.That(added.Controls.Single().Action, Is.EqualTo(UI_BUTTON_ACTION.BACK));
            Assert.That(added.ToDefinition().InitialFocus, Is.EqualTo("back"));
            Assert.That(EditorUtility.IsDirty(_menu), Is.False);
            Assert.That(EditorUtility.IsDirty(added), Is.False);
            Assert.That(File.ReadAllBytes(mainPath), Is.EqualTo(mainBytes));
            Assert.That(File.ReadAllBytes(unrelatedPath), Is.EqualTo(unrelatedBytes));
            Assert.That(EditorUtility.IsDirty(unrelated), Is.True);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset(AssetDatabase.GetAssetPath(_menu), ImportAssetOptions.ForceUpdate);
            Assert.That(_menu.Screens.Last().Id, Is.EqualTo("credits"));
        }

        /// <summary>Undo affects membership only, preserving the screen asset and allowing Redo.</summary>
        [Test]
        public void AdditionalScreenSupportsUndoAndRedoWithoutDeletingItsAsset()
        {
            int before = _menu.Screens.Length;
            var added = MenuScreenUtility.CreateAndAdd(_menu, "help", "Help", false);
            string path = AssetDatabase.GetAssetPath(added);
            Assert.That(added.Controls, Is.Empty);
            Undo.PerformUndo();
            Assert.That(_menu.Screens.Length, Is.EqualTo(before));
            Assert.That(AssetDatabase.LoadAssetAtPath<ScreenAsset>(path), Is.Not.Null);
            Undo.PerformRedo();
            Assert.That(_menu.Screens.Length, Is.EqualTo(before + 1));
            Assert.That(_menu.Screens.Last(), Is.SameAs(added));
            AssetDatabase.SaveAssetIfDirty(_menu);
            Assert.That(EditorUtility.IsDirty(_menu), Is.False);
        }

        /// <summary>Invalid requests neither create assets nor rewrite the selected menu.</summary>
        /// <param name="id">Stable identity selecting the requested owner, definition or authored route; existing saved identities are retained.</param>
        /// <param name="title">Caller-supplied string input selecting the title for this operation.</param>
        [TestCase("main", "Another main")]
        [TestCase("appearance", "Reserved")]
        [TestCase("../escape", "Invalid path")]
        [TestCase("two words", "Invalid id")]
        [TestCase("", "Missing id")]
        [TestCase("valid", "   ")]
        public void AdditionalScreenRejectsInvalidRequestsWithoutWriting(string id, string title)
        {
            string menuPath = AssetDatabase.GetAssetPath(_menu);
            byte[] before = File.ReadAllBytes(menuPath);
            var paths = AssetDatabase.FindAssets("", new[] { _folder });
            Assert.That(MenuScreenUtility.CanCreate(_menu, id, title, out string reason), Is.False);
            Assert.That(reason, Is.Not.Empty);
            Assert.Throws<InvalidOperationException>(() => MenuScreenUtility.CreateAndAdd(_menu, id, title));
            Assert.That(File.ReadAllBytes(menuPath), Is.EqualTo(before));
            Assert.That(AssetDatabase.FindAssets("", new[] { _folder }), Is.EquivalentTo(paths));
        }

        /// <summary>An existing filename belongs to its current asset even when no screen uses that id.</summary>
        [Test]
        public void AdditionalScreenUsesAUniquePathWithoutReplacingExistingAssets()
        {
            string occupied = _folder + "/Screens/DATA_UserInterface_CreditsScreen.asset";
            Assert.That(AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(_menu.Screens[0]), occupied), Is.True);
            byte[] before = File.ReadAllBytes(occupied);
            var screen = MenuScreenUtility.CreateAndAdd(_menu, "credits", "Credits");
            Assert.That(AssetDatabase.GetAssetPath(screen), Is.Not.EqualTo(occupied));
            Assert.That(File.ReadAllBytes(occupied), Is.EqualTo(before));
        }

        /// <summary>Saved menus without a Screens subfolder can still receive additional assets alongside them.</summary>
        [Test]
        public void AdditionalScreenUsesTheMenuFolderWhenNoScreensFolderExists()
        {
            AssetDatabase.CreateFolder(_folder, "OtherMenu");
            var menu = UnityEngine.ScriptableObject.CreateInstance<MenuAsset>();
            menu.Configure(_menu.Theme, Array.Empty<ScreenAsset>(), string.Empty);
            AssetDatabase.CreateAsset(menu, _folder + "/OtherMenu/Menu.asset");
            int originalCount = _menu.Screens.Length;
            var added = MenuScreenUtility.CreateAndAdd(menu, "help", "Help");
            Assert.That(AssetDatabase.GetAssetPath(added), Is.EqualTo(_folder + "/OtherMenu/DATA_UserInterface_HelpScreen.asset"));
            Assert.That(menu.Screens.Single(), Is.SameAs(added));
            Assert.That(_menu.Screens.Length, Is.EqualTo(originalCount));
            Assert.That(AssetDatabase.IsValidFolder(_folder + "/OtherMenu/Screens"), Is.False);
        }

        /// <summary>Read-only and transient menus are rejected before any creation.</summary>
        [Test]
        public void AdditionalScreenRequiresAWritableSavedMenu()
        {
            Assert.That(MenuScreenUtility.CanCreate(null, "help", "Help", out _), Is.False);
            var temporary = UnityEngine.ScriptableObject.CreateInstance<MenuAsset>();
            try { Assert.That(MenuScreenUtility.CanCreate(temporary, "help", "Help", out _), Is.False); }
            finally { UnityEngine.Object.DestroyImmediate(temporary); }
            string menuPath = AssetDatabase.GetAssetPath(_menu);
            FileAttributes attributes = File.GetAttributes(menuPath);
            try
            {
                File.SetAttributes(menuPath, attributes | FileAttributes.ReadOnly);
                Assert.That(MenuScreenUtility.CanCreate(_menu, "help", "Help", out string reason), Is.False);
                Assert.That(reason, Does.Contain("read-only"));
                Assert.Throws<InvalidOperationException>(() => MenuScreenUtility.CreateAndAdd(_menu, "help", "Help"));
            }
            finally { File.SetAttributes(menuPath, attributes); }
        }

        /// <summary>Checks editable source copies, ordinary navigation, confirmations, and deliberately unconnected game hooks.</summary>
        [Test]
        public void TemplateIncludesSettingsAndSafeCommonActions()
        {
            Assert.That(_menu.Screens.Select(screen => screen.Id), Is.EquivalentTo(new[] { "main", "pause", "settings", "controls-example", "confirm-return", "confirm-restart", "confirm-quit" }));
            foreach (var screen in _menu.Screens)
            {
                Assert.That(AssetDatabase.GetAssetPath(screen), Does.StartWith(_folder + "/Screens/"));
                if (screen.Id == "controls-example" || screen.Id == "settings") Assert.That(screen.Layout, Is.Null, "Reusable controls and Settings are authored through the standard Ordered controls list.");
                else Assert.That(AssetDatabase.GetAssetPath(screen.Layout), Does.StartWith(_folder + "/Layouts/"));
            }
            AssertAction("main", "start", UI_BUTTON_ACTION.INVOKE_ACTION);
            AssertAction("main", "continue", UI_BUTTON_ACTION.INVOKE_ACTION);
            AssertAction("main", "settings", UI_BUTTON_ACTION.OPEN_SETTINGS);
            AssertAction("pause", "settings", UI_BUTTON_ACTION.OPEN_SETTINGS);
            AssertAction("main", "controls-example", UI_BUTTON_ACTION.OPEN_POPUP);
            AssertAction("pause", "controls-example", UI_BUTTON_ACTION.OPEN_POPUP);
            AssertAction("pause", "resume", UI_BUTTON_ACTION.RESUME);
            AssertAction("settings", "back", UI_BUTTON_ACTION.BACK);
            AssertAction("confirm-return", "confirm", UI_BUTTON_ACTION.RETURN_TO_MAIN);
            AssertAction("confirm-restart", "confirm", UI_BUTTON_ACTION.INVOKE_ACTION);
            AssertAction("confirm-quit", "confirm", UI_BUTTON_ACTION.QUIT_APPLICATION);
            Assert.That(Screen("settings").ToDefinition().InitialFocus, Is.EqualTo(SettingsDemoPanel.MasterVolumeName));
        }

        /// <summary>The additional example demonstrates all reusable kinds with project-owned typed channels and no persistent game callback targets.</summary>
        [Test]
        public void ControlsExampleHasOrderedHeadingsAndTypedHooksWithoutRealSettings()
        {
            var screen = Screen("controls-example");
            var controls = screen.Controls;
            Assert.That(controls.Select(control => control.Kind), Is.EqualTo(new[]
            { UI_CONTROL_KIND.HEADING, UI_CONTROL_KIND.TOGGLE, UI_CONTROL_KIND.SLIDER, UI_CONTROL_KIND.HEADING, UI_CONTROL_KIND.BUTTON, UI_CONTROL_KIND.BUTTON }));
            var toggle = controls.Single(control => control.Kind == UI_CONTROL_KIND.TOGGLE).ToggleValue;
            var slider = controls.Single(control => control.Kind == UI_CONTROL_KIND.SLIDER).SliderValue;
            Assert.That(toggle.DefaultValue, Is.True);
            Assert.That(slider.DefaultValue, Is.EqualTo(0.65f));
            Assert.That(AssetDatabase.GetAssetPath(toggle), Is.EqualTo(_folder + "/Actions/DATA_UserInterface_ExampleToggleValue.asset"));
            Assert.That(AssetDatabase.GetAssetPath(slider), Is.EqualTo(_folder + "/Actions/DATA_UserInterface_ExampleSliderValue.asset"));
            Assert.That(controls.Single(control => control.ElementName == "example-action").GameAction, Is.Not.Null);
            Assert.That(screen.ToDefinition().InitialFocus, Is.EqualTo("example-toggle"));
            AssertAction("controls-example", "back", UI_BUTTON_ACTION.BACK);
            foreach (var source in new UnityEngine.Object[] { toggle, slider, controls.Single(control => control.ElementName == "example-action").GameAction })
            {
                var serialized = new SerializedObject(source);
                var iterator = serialized.GetIterator();
                while (iterator.Next(true))
                    if (iterator.propertyPath.EndsWith("m_PersistentCalls.m_Calls", StringComparison.Ordinal))
                        Assert.That(iterator.arraySize, Is.Zero, "Example hooks must not choose a real settings implementation.");
            }
        }

        /// <summary>Checks the imported UXML's defaults and that local Reset leaves source bytes unchanged.</summary>
        [Test]
        public void DemoChangesAndResetPreserveAuthoredDefaults()
        {
            string path = _folder + "/Layouts/LegacySettingsForTest.uxml";
            Assert.That(AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(LegacySettingsLayout()), path), Is.True);
            var layout = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(path);
            byte[] source = File.ReadAllBytes(path);
            var view = layout.CloneTree();
            var panel = view.Q<SettingsDemoPanel>();
            Assert.That(panel, Is.Not.Null);
            Assert.That(panel.Initialize(), Is.True);
            var master = panel.Q<Slider>(SettingsDemoPanel.MasterVolumeName);
            var music = panel.Q<Slider>(SettingsDemoPanel.MusicVolumeName);
            var fullscreen = panel.Q<Toggle>(SettingsDemoPanel.FullscreenName);
            var quality = panel.Q<DropdownField>(SettingsDemoPanel.QualityName);
            Assert.That(master.value, Is.EqualTo(80));
            Assert.That(music.value, Is.EqualTo(60));
            Assert.That(fullscreen.value, Is.True);
            Assert.That(quality.value, Is.EqualTo("High"));
            master.value = 15; music.value = 25; fullscreen.value = false; quality.value = "Low";
            panel.ResetValues();
            Assert.That(master.value, Is.EqualTo(80));
            Assert.That(music.value, Is.EqualTo(60));
            Assert.That(fullscreen.value, Is.True);
            Assert.That(quality.value, Is.EqualTo("High"));
            Assert.That(panel.Q<Label>(SettingsDemoPanel.StatusName).text, Does.Contain("Demo reset"));
            Assert.That(File.ReadAllBytes(path), Is.EqualTo(source));
            Assert.That(EditorUtility.IsDirty(layout), Is.False);
        }

        /// <summary>Checks two independently cloned views keep independent values and reset to their own authored defaults.</summary>
        [Test]
        public void DemoValuesDoNotLeakBetweenViews()
        {
            var layout = LegacySettingsLayout();
            var first = layout.CloneTree().Q<SettingsDemoPanel>();
            var second = layout.CloneTree().Q<SettingsDemoPanel>();
            first.Q<Slider>(SettingsDemoPanel.MasterVolumeName).SetValueWithoutNotify(37);
            first.Q<DropdownField>(SettingsDemoPanel.QualityName).SetValueWithoutNotify("Medium");
            Assert.That(first.Initialize(), Is.True);
            Assert.That(second.Initialize(), Is.True);
            first.Q<Slider>(SettingsDemoPanel.MasterVolumeName).value = 5;
            first.Q<DropdownField>(SettingsDemoPanel.QualityName).value = "Low";
            Assert.That(second.Q<Slider>(SettingsDemoPanel.MasterVolumeName).value, Is.EqualTo(80));
            Assert.That(second.Q<DropdownField>(SettingsDemoPanel.QualityName).value, Is.EqualTo("High"));
            first.ResetValues();
            Assert.That(first.Q<Slider>(SettingsDemoPanel.MasterVolumeName).value, Is.EqualTo(37));
            Assert.That(first.Q<DropdownField>(SettingsDemoPanel.QualityName).value, Is.EqualTo("Medium"));
        }

        /// <summary>Malformed editable layouts report a visible problem and remain unbound until repaired.</summary>
        [Test]
        public void MissingControlsReportAnErrorWithoutCapturingDefaults()
        {
            var panel = LegacySettingsLayout().CloneTree().Q<SettingsDemoPanel>();
            var master = panel.Q<Slider>(SettingsDemoPanel.MasterVolumeName);
            master.RemoveFromHierarchy();
            panel.Q<Label>(SettingsDemoPanel.StatusName).RemoveFromHierarchy();
            Assert.That(panel.Initialize(), Is.False);
            Assert.That(panel.Initialize(), Is.False);
            Assert.That(panel.Q<Label>("demo-configuration-error").text, Does.Contain("Demo unavailable"));
            master.SetValueWithoutNotify(43);
            panel.Add(master);
            panel.Add(new Label { name = SettingsDemoPanel.StatusName });
            Assert.That(panel.Initialize(), Is.True);
            master.value = 9;
            panel.ResetValues();
            Assert.That(master.value, Is.EqualTo(43));
            Assert.That(panel.Q("demo-configuration-error"), Is.Null);
        }

        /// <summary>New Settings screens serialize every editable row and default without legacy UXML, shared channels or game callbacks.</summary>
        [Test]
        public void SettingsUsesOrderedLocalControlsAndNoCopiedLegacyLayout()
        {
            var screen = Screen("settings");
            var controls = screen.Controls;
            Assert.That(screen.Layout, Is.Null);
            Assert.That(controls.Select(control => control.ElementName), Is.EqualTo(new[]
            { "audio-heading", "demo-master-volume", "demo-music-volume", "display-heading", "demo-fullscreen", "demo-quality", "demo-reset", "back" }));
            Assert.That(controls.Select(control => control.Kind), Is.EqualTo(new[]
            { UI_CONTROL_KIND.HEADING, UI_CONTROL_KIND.SLIDER, UI_CONTROL_KIND.SLIDER, UI_CONTROL_KIND.HEADING, UI_CONTROL_KIND.TOGGLE, UI_CONTROL_KIND.DROPDOWN, UI_CONTROL_KIND.BUTTON, UI_CONTROL_KIND.BUTTON }));
            Assert.That(controls[0].Caption, Is.EqualTo("Audio"));
            Assert.That(controls[3].Caption, Is.EqualTo("Display"));
            Assert.That(controls[1].SliderDefault, Is.EqualTo(80));
            Assert.That(controls[2].SliderDefault, Is.EqualTo(60));
            foreach (var slider in controls.Where(control => control.Kind == UI_CONTROL_KIND.SLIDER))
            {
                Assert.That(slider.SliderMinimum, Is.Zero);
                Assert.That(slider.SliderMaximum, Is.EqualTo(100));
                Assert.That(slider.SliderShowInputField, Is.True);
            }
            Assert.That(controls[4].ToggleDefault, Is.True);
            Assert.That(controls[5].DropdownChoices, Is.EqualTo(new[] { "Low", "Medium", "High" }));
            Assert.That(controls[5].DropdownDefault, Is.EqualTo("High"));
            Assert.That(controls[6].Action, Is.EqualTo(UI_BUTTON_ACTION.RESET_LOCAL_CONTROLS));
            Assert.That(controls[6].Caption, Is.EqualTo("Reset Demo"));
            Assert.That(controls[7].Action, Is.EqualTo(UI_BUTTON_ACTION.BACK));
            foreach (var control in controls)
            {
                Assert.That(control.ToggleValue, Is.Null);
                Assert.That(control.SliderValue, Is.Null);
                Assert.That(control.DropdownValue, Is.Null);
                Assert.That(control.GameAction, Is.Null);
            }
            Assert.That(File.Exists(_folder + "/Layouts/SettingsDemo.uxml"), Is.False);
            Assert.That(LegacySettingsLayout(), Is.Not.Null, "The package's old layout must remain usable by existing menus.");
        }

        /// <summary>Reordering and editing the saved list changes the real native tree without editing a hidden UXML layout.</summary>
        [Test]
        public void SettingsAuthoredOrderCaptionsAndDefaultsDriveNativeControlsAfterReimport()
        {
            var screen = Screen("settings");
            var controls = screen.Controls;
            controls[3].Caption = "Custom display";
            controls[5].Caption = "Preset";
            controls[5].DropdownChoices = new[] { "Draft", "Final" };
            controls[5].DropdownDefault = "Draft";
            controls[4].Caption = "Use fullscreen";
            controls[4].ToggleDefault = false;
            controls[2].Caption = "Custom music";
            controls[2].SliderDefault = 45;
            controls[1].SliderDefault = 35;
            var ordered = new[] { controls[3], controls[5], controls[4], controls[0], controls[2], controls[1], controls[6], controls[7] };
            screen.ConfigureControls("settings", null, null, "demo-quality", true, ordered);
            EditorUtility.SetDirty(screen);
            AssetDatabase.SaveAssetIfDirty(screen);
            string path = AssetDatabase.GetAssetPath(screen);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            screen = AssetDatabase.LoadAssetAtPath<ScreenAsset>(path);
            byte[] saved = File.ReadAllBytes(path);
            using (var navigator = new ScreenNavigator(new VisualElement()))
            {
                navigator.Register(screen.ToDefinition(navigator));
                Assert.That(navigator.Open("settings"), Is.True);
                var view = navigator.CurrentView;
                Assert.That(view.Q("menu-actions").Children().Select(child => child.name), Is.EqualTo(ordered.Select(control => control.ElementName)));
                Assert.That(view.Q<Label>("display-heading").text, Is.EqualTo("Custom display"));
                Assert.That(view.Q<DropdownField>("demo-quality").label, Is.EqualTo("Preset"));
                Assert.That(view.Q<DropdownField>("demo-quality").choices, Is.EqualTo(new[] { "Draft", "Final" }));
                Assert.That(view.Q<DropdownField>("demo-quality").value, Is.EqualTo("Draft"));
                Assert.That(view.Q<Toggle>("demo-fullscreen").label, Is.EqualTo("Use fullscreen"));
                Assert.That(view.Q<Toggle>("demo-fullscreen").value, Is.False);
                Assert.That(view.Q<Slider>("demo-music-volume").label, Is.EqualTo("Custom music"));
                Assert.That(view.Q<Slider>("demo-music-volume").value, Is.EqualTo(45));
                Assert.That(view.Q<Slider>("demo-master-volume").value, Is.EqualTo(35));
                Assert.That(view.Q<SettingsDemoPanel>(), Is.Null);
            }
            Assert.That(File.ReadAllBytes(path), Is.EqualTo(saved));
            Assert.That(EditorUtility.IsDirty(screen), Is.False);
        }

        /// <summary>Creating an adoption asset preserves an existing customized legacy screen, its unsaved edits, layout and menu references.</summary>
        [Test]
        public void StandaloneSettingsCreationPreservesCustomizedExistingMenuAndRejectsOverwrite()
        {
            string legacyPath = _folder + "/Layouts/CustomSettings.uxml";
            Assert.That(AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(LegacySettingsLayout()), legacyPath), Is.True);
            var legacy = UnityEngine.ScriptableObject.CreateInstance<ScreenAsset>();
            legacy.Configure("settings", AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(legacyPath), null, "demo-master-volume", true,
                new[] { new UiButtonBinding { ElementName = "back", Caption = "Custom back", Action = UI_BUTTON_ACTION.BACK } });
            legacy.ConfigurePresentation("Saved custom settings", "Retain my legacy layout.", 720);
            string legacyAssetPath = _folder + "/Screens/CustomSettings.asset";
            AssetDatabase.CreateAsset(legacy, legacyAssetPath);
            _menu.Configure(_menu.Theme, _menu.Screens.Select(screen => screen.Id == "settings" ? legacy : screen).ToArray(), _menu.InitialScreenId);
            EditorUtility.SetDirty(_menu);
            AssetDatabase.SaveAssetIfDirty(_menu);
            legacy.ConfigurePresentation("Unsaved custom settings", "This edit must not be saved by the new asset action.", 775);
            EditorUtility.SetDirty(legacy);
            string legacyJson = EditorJsonUtility.ToJson(legacy);
            var sourcePaths = Directory.GetFiles(_folder, "*", SearchOption.AllDirectories);
            var sourceBytes = sourcePaths.Select(File.ReadAllBytes).ToArray();
            string replacementPath = _folder + "/Screens/OrderedSettings.asset";
            var replacement = SettingsTemplateUtility.Create(replacementPath);
            Assert.That(replacement.Id, Is.EqualTo("settings"));
            Assert.That(replacement.Layout, Is.Null);
            Assert.That(Screen("settings"), Is.SameAs(legacy), "The caller must deliberately replace the menu entry.");
            Assert.That(EditorUtility.IsDirty(legacy), Is.True);
            Assert.That(EditorJsonUtility.ToJson(legacy), Is.EqualTo(legacyJson));
            Assert.Throws<IOException>(() => SettingsTemplateUtility.Create(legacyAssetPath));
            Assert.Throws<IOException>(() => SettingsTemplateUtility.Create(replacementPath));
            Assert.Throws<ArgumentException>(() => SettingsTemplateUtility.Create("Assets/OutsideSettings.asset"));
            Assert.Throws<IOException>(() => SettingsTemplateUtility.Create(_folder + "/Missing/Settings.asset"));
            Assert.That(AssetDatabase.IsValidFolder(_folder + "/Missing"), Is.False);
            for (int index = 0; index < sourcePaths.Length; index++)
                Assert.That(File.ReadAllBytes(sourcePaths[index]), Is.EqualTo(sourceBytes[index]), sourcePaths[index]);
        }

        /// <summary>Loads the existing Settings demo layout used by the compatibility test.</summary>
        /// <returns>The maintained Settings demo layout asset.</returns>
        private static VisualTreeAsset LegacySettingsLayout()
            => AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Packages/com.geurts.gameforge.userinterface/Runtime/Templates/SettingsDemo.uxml");

        /// <summary>Finds the selected screen in the fixture&#x27;s authored menu.</summary>
        /// <param name="id">The stable identity of the screen, setting or selected authored control.</param>
        /// <returns>The single screen with the given identity.</returns>
        private ScreenAsset Screen(string id) => _menu.Screens.Single(screen => screen.Id == id);
        /// <summary>Checks the authored action assigned to a specific template button.</summary>
        /// <param name="screenId">The stable identity of the selected screen.</param>
        /// <param name="button">The name of the authored button under test.</param>
        /// <param name="action">The expected authored button operation.</param>
        private void AssertAction(string screenId, string button, UI_BUTTON_ACTION action)
        {
            var serialized = new SerializedObject(Screen(screenId));
            var buttons = serialized.FindProperty("_buttons");
            for (int index = 0; index < buttons.arraySize; index++)
            {
                var binding = buttons.GetArrayElementAtIndex(index);
                if (binding.FindPropertyRelative("ElementName").stringValue != button) continue;
                Assert.That(binding.FindPropertyRelative("Action").intValue, Is.EqualTo((int)action));
                return;
            }
            Assert.Fail("Missing button " + screenId + "/" + button);
        }
    }
}
