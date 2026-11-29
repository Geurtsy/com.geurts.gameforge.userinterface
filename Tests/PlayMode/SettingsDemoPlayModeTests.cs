// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using Geurts.GameForge.God;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Geurts.GameForge.UserInterface.Tests
{
    /// <summary>Exercises editable Settings demo controls on an actual runtime panel without desktop input.</summary>
    public sealed class SettingsDemoPlayModeTests
    {
        private const string Templates = "Packages/com.geurts.gameforge.userinterface/Runtime/Templates/";
        private GameObject _owner;
        private PanelSettings _panel;
        private VisualElement _root;
        private VisualTreeAsset _layout;
        private SettingsDemoPanel _demo;
        private UiTheme _theme;
        private UiAppearanceService _appearance;
        private IDisposable _attachment;
        private string _directory, _preferencesBefore, _themeBefore, _playerPath, _playerBefore;
        private float _audioVolume;
        private bool _audioPaused;
        private FullScreenMode _screenMode;
        private int _quality;

        /// <summary>Clones the shipped editable UXML and records global and authored state before interaction.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _layout = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Templates + "SettingsDemo.uxml");
            Assert.That(_layout, Is.Not.Null, "The package must ship its editable Settings demo layout.");
            _panel = ScriptableObject.CreateInstance<PanelSettings>();
            _panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(Templates + "RuntimeTheme.tss");
            _owner = new GameObject("Settings demo runtime panel tests");
            var document = _owner.AddComponent<UIDocument>();
            document.panelSettings = _panel;
            _root = document.rootVisualElement;
            _root.style.width = 800; _root.style.height = 700;
            _demo = AddDemo();
            _directory = Path.Combine(Path.GetTempPath(), "ForgeUiSettingsDemo-" + Guid.NewGuid().ToString("N"));
            var store = new BrickSettingsStore(_directory);
            store.Save(UserInterfaceBrick.PackageId, new UserInterfacePreferences { MaximumDepth = 73, LogNavigation = true });
            _preferencesBefore = File.ReadAllText(Path.Combine(_directory, UserInterfaceBrick.PackageId + ".json"));
            _theme = ScriptableObject.CreateInstance<UiTheme>();
            _appearance = new UiAppearanceService(_theme, store);
            _attachment = _appearance.Attach(_root);
            _themeBefore = JsonUtility.ToJson(_theme);
            _audioVolume = AudioListener.volume; _audioPaused = AudioListener.pause;
            _screenMode = Screen.fullScreenMode; _quality = QualitySettings.GetQualityLevel();
            _playerPath = Path.Combine(Application.persistentDataPath, "GeurtsGameForge", UserInterfaceBrick.PackageId + ".json");
            _playerBefore = ReadOptional(_playerPath);
            yield return null;
            Assert.That(_demo.panel, Is.Not.Null);
            _demo.Initialize();
        }

        /// <summary>Releases only owned panel, theme and temporary test preferences.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            _attachment?.Dispose(); _appearance?.Dispose();
            foreach (UnityEngine.Object owned in new UnityEngine.Object[] { _owner, _panel, _theme })
                if (owned) UnityEngine.Object.Destroy(owned);
            if (!string.IsNullOrEmpty(_directory) && Directory.Exists(_directory))
            {
                string full = Path.GetFullPath(_directory);
                string temporaryRoot = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
                Assert.That(full.StartsWith(temporaryRoot, StringComparison.OrdinalIgnoreCase), Is.True);
                Assert.That(Path.GetFileName(full), Does.StartWith("ForgeUiSettingsDemo-"));
                Directory.Delete(full, true);
            }
            yield return null;
        }

        /// <summary>Every native control updates a visible demo value without changing real settings or preferences.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator EveryControlUpdatesVisibleLocalValuesOnly()
        {
            var master = Required<Slider>(_demo, "demo-master-volume");
            var music = Required<Slider>(_demo, "demo-music-volume");
            var fullscreen = Required<Toggle>(_demo, "demo-fullscreen");
            var quality = Required<DropdownField>(_demo, "demo-quality");
            var values = Required<Label>(_demo, "demo-values");
            string previous = values.text;
            master.value = OtherValue(master);
            Assert.That(values.text, Is.Not.EqualTo(previous), "Master volume must update visible demo feedback.");
            previous = values.text;
            music.value = OtherValue(music);
            Assert.That(values.text, Is.Not.EqualTo(previous), "Music volume must update visible demo feedback.");
            previous = values.text;
            fullscreen.value = !fullscreen.value;
            Assert.That(values.text, Is.Not.EqualTo(previous), "Fullscreen must update visible demo feedback.");
            previous = values.text;
            Assert.That(quality.choices.Count, Is.GreaterThan(1));
            quality.index = (quality.index + 1) % quality.choices.Count;
            Assert.That(values.text, Is.Not.EqualTo(previous), "Quality must update visible demo feedback.");
            StringAssert.Contains(quality.value, values.text);
            yield return null;
            AssertUnrelatedState();
        }

        /// <summary>The real Reset button restores captured authored defaults and leaves another clone independent.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator ResetRestoresAuthoredDefaultsAndOnlyItsOwnDemo()
        {
            var master = Required<Slider>(_demo, "demo-master-volume");
            var music = Required<Slider>(_demo, "demo-music-volume");
            var fullscreen = Required<Toggle>(_demo, "demo-fullscreen");
            var quality = Required<DropdownField>(_demo, "demo-quality");
            float masterDefault = master.value, musicDefault = music.value;
            bool fullscreenDefault = fullscreen.value;
            string qualityDefault = quality.value;
            var second = AddDemo();
            yield return null;
            second.Initialize();
            Required<Slider>(second, "demo-master-volume").value = OtherValue(master);
            float secondValue = Required<Slider>(second, "demo-master-volume").value;
            master.value = OtherValue(master); music.value = OtherValue(music);
            fullscreen.value = !fullscreenDefault; quality.index = (quality.index + 1) % quality.choices.Count;
            int externalChanges = 0;
            master.RegisterValueChangedCallback(_ => externalChanges++);
            music.RegisterValueChangedCallback(_ => externalChanges++);
            fullscreen.RegisterValueChangedCallback(_ => externalChanges++);
            quality.RegisterValueChangedCallback(_ => externalChanges++);
            Submit(Required<Button>(_demo, "demo-reset"));
            Assert.That(master.value, Is.EqualTo(masterDefault));
            Assert.That(music.value, Is.EqualTo(musicDefault));
            Assert.That(fullscreen.value, Is.EqualTo(fullscreenDefault));
            Assert.That(quality.value, Is.EqualTo(qualityDefault));
            Assert.That(externalChanges, Is.Zero, "Reset must not emit consumer change callbacks.");
            Assert.That(Required<Slider>(second, "demo-master-volume").value, Is.EqualTo(secondValue));
            AssertUnrelatedState();
        }

        /// <summary>Detaching removes callbacks; repeated initialization and reattachment never recapture edited values as defaults.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator DetachedDemoStopsCallbacksAndReattachmentKeepsOriginalDefaults()
        {
            var master = Required<Slider>(_demo, "demo-master-volume");
            var values = Required<Label>(_demo, "demo-values");
            float original = master.value;
            master.value = OtherValue(master);
            string beforeDetach = values.text;
            string statusBeforeDetach = Required<Label>(_demo, "demo-status").text;
            _demo.RemoveFromHierarchy();
            master.value = original;
            Assert.That(values.text, Is.EqualTo(beforeDetach), "Detached control changes must not invoke the retired binding.");
            yield return null;
            Assert.That(Required<Label>(_demo, "demo-status").text, Is.EqualTo(statusBeforeDetach));
            _root.Add(_demo);
            yield return null;
            _demo.Initialize(); _demo.Initialize();
            string afterReattach = values.text;
            master.value = OtherValue(master);
            Assert.That(values.text, Is.Not.EqualTo(afterReattach), "Reattached controls must respond again.");
            Submit(Required<Button>(_demo, "demo-reset"));
            Assert.That(master.value, Is.EqualTo(original));
            AssertUnrelatedState();
        }

        /// <summary>Shared appearance refreshes the existing demo while retaining its local control values.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator SharedThemeRefreshPreservesEditedDemoValues()
        {
            var master = Required<Slider>(_demo, "demo-master-volume");
            var values = Required<Label>(_demo, "demo-values");
            master.value = OtherValue(master);
            float edited = master.value;
            _theme.Configure(_theme.ThemeId, new[] { new UiColorRole(UI_COLOR_ROLE.TEXT, Color.cyan) }, Array.Empty<UiFontRole>());
            yield return null;
            Assert.That(values.style.color.value, Is.EqualTo(Color.cyan));
            Assert.That(master.value, Is.EqualTo(edited));
            Assert.That(File.ReadAllText(Path.Combine(_directory, UserInterfaceBrick.PackageId + ".json")), Is.EqualTo(_preferencesBefore));
            Assert.That(ReadOptional(_playerPath), Is.EqualTo(_playerBefore));
        }

        /// <summary>Adds the supported Settings demo layout to the fixture root.</summary>
        /// <returns>The demo component attached to the test view.</returns>
        private SettingsDemoPanel AddDemo()
        {
            var tree = _layout.CloneTree(); _root.Add(tree);
            var demo = tree.Q<SettingsDemoPanel>();
            Assert.That(demo, Is.Not.Null, "Editable UXML must instantiate the production SettingsDemoPanel.");
            return demo;
        }

        /// <summary>Checks that the demo leaves global audio, time and unrelated settings at their original values.</summary>
        private void AssertUnrelatedState()
        {
            Assert.That(AudioListener.volume, Is.EqualTo(_audioVolume));
            Assert.That(AudioListener.pause, Is.EqualTo(_audioPaused));
            Assert.That(Screen.fullScreenMode, Is.EqualTo(_screenMode));
            Assert.That(QualitySettings.GetQualityLevel(), Is.EqualTo(_quality));
            Assert.That(JsonUtility.ToJson(_theme), Is.EqualTo(_themeBefore));
            Assert.That(File.ReadAllText(Path.Combine(_directory, UserInterfaceBrick.PackageId + ".json")), Is.EqualTo(_preferencesBefore));
            Assert.That(ReadOptional(_playerPath), Is.EqualTo(_playerBefore));
        }

        /// <summary>Finds the required typed fixture control and fails when it is absent.</summary>
        /// <typeparam name="T">The expected UI Toolkit control type.</typeparam>
        /// <param name="root">The root of the fixture tree being inspected.</param>
        /// <param name="name">The name used to find or create the specific fixture item.</param>
        /// <returns>The control selected by its authored name.</returns>
        private static T Required<T>(VisualElement root, string name) where T : VisualElement
        {
            T control = root.Q<T>(name); Assert.That(control, Is.Not.Null, name); return control;
        }
        /// <summary>Selects a different legal slider value for the fixture edit.</summary>
        /// <param name="slider">The fixture slider whose endpoints are available.</param>
        /// <returns>The slider endpoint different from its current value.</returns>
        private static float OtherValue(Slider slider) => Mathf.Approximately(slider.value, slider.lowValue) ? slider.highValue : slider.lowValue;
        /// <summary>Reads an optional fixture file without creating it.</summary>
        /// <param name="path">The relevant project-relative asset path.</param>
        /// <returns>The file contents, or null when no file exists.</returns>
        private static string ReadOptional(string path) => File.Exists(path) ? File.ReadAllText(path) : null;
        /// <summary>Sends a submit event to the fixture button.</summary>
        /// <param name="button">The fixture button receiving the submit input.</param>
        private static void Submit(Button button)
        {
            button.Focus();
            Assert.That(button.focusController.focusedElement, Is.SameAs(button), "Submit must target the intended focused control.");
            using (var submit = NavigationSubmitEvent.GetPooled()) button.SendEvent(submit);
        }
    }
}
#endif
