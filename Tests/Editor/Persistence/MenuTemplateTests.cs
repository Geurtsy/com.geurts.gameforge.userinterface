// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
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

        /// <summary>Checks editable source copies, ordinary navigation, confirmations, and deliberately unconnected game hooks.</summary>
        [Test]
        public void TemplateIncludesSettingsAndSafeCommonActions()
        {
            Assert.That(_menu.Screens.Select(screen => screen.Id), Is.EquivalentTo(new[] { "main", "pause", "settings", "controls-example", "confirm-return", "confirm-restart", "confirm-quit" }));
            foreach (var screen in _menu.Screens)
            {
                Assert.That(AssetDatabase.GetAssetPath(screen), Does.StartWith(_folder + "/Screens/"));
                if (screen.Id == "controls-example") Assert.That(screen.Layout, Is.Null, "The reusable example is authored through the standard Controls list.");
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
            Assert.That(AssetDatabase.GetAssetPath(toggle), Is.EqualTo(_folder + "/Actions/ExampleToggleValue.asset"));
            Assert.That(AssetDatabase.GetAssetPath(slider), Is.EqualTo(_folder + "/Actions/ExampleSliderValue.asset"));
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
            var layout = Screen("settings").Layout;
            string path = AssetDatabase.GetAssetPath(layout);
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
            var layout = Screen("settings").Layout;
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
            var panel = Screen("settings").Layout.CloneTree().Q<SettingsDemoPanel>();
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

        private ScreenAsset Screen(string id) => _menu.Screens.Single(screen => screen.Id == id);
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
