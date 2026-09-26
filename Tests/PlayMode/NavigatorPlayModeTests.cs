// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Geurts.GameForge.UserInterface.Tests
{
    public sealed class NavigatorPlayModeTests
    {
        private GameObject _owner;
        private PanelSettings _panel;
        private UIDocument _document;
        private ScreenNavigator _navigator;
        private float _timeScale;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _timeScale = Time.timeScale;
            _panel = ScriptableObject.CreateInstance<PanelSettings>();
            _owner = new GameObject("UI Foundations navigation tests");
            _document = _owner.AddComponent<UIDocument>();
            _document.panelSettings = _panel;
            yield return null;
            _document.rootVisualElement.style.width = 800;
            _document.rootVisualElement.style.height = 600;
            _navigator = new ScreenNavigator(_document.rootVisualElement);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            _navigator?.Dispose();
            Time.timeScale = _timeScale;
            UnityEngine.Object.Destroy(_owner);
            UnityEngine.Object.Destroy(_panel);
            yield return null;
        }

        [UnityTest]
        public IEnumerator PausedPopupCyclesTabAndRestoresScreenFocusOnCancel()
        {
            Time.timeScale = 0;
            _navigator.Register(new ScreenDefinition("main", CreateButtons, "second"));
            _navigator.Register(new ScreenDefinition("popup", CreateButtons, "first"));
            _navigator.Open("main");
            yield return null;
            VisualElement main = _navigator.CurrentView;
            Button originalFocus = main.Q<Button>("second");
            Assert.That(originalFocus.focusController.focusedElement, Is.SameAs(originalFocus));
            _navigator.OpenPopup("popup");
            yield return null;
            VisualElement popup = _navigator.CurrentView;
            Button first = popup.Q<Button>("first");
            Button second = popup.Q<Button>("second");
            Assert.That(first.focusController.focusedElement, Is.SameAs(first));
            SendTab(first, true);
            Assert.That(first.focusController.focusedElement, Is.SameAs(second));
            SendTab(second, false);
            Assert.That(first.focusController.focusedElement, Is.SameAs(first));
            using (NavigationCancelEvent cancel = NavigationCancelEvent.GetPooled()) first.SendEvent(cancel);
            yield return null;
            Assert.That(_navigator.CurrentView, Is.SameAs(main));
            Assert.That(originalFocus.focusController.focusedElement, Is.SameAs(originalFocus));
            Assert.That(Time.timeScale, Is.Zero);
        }

        [UnityTest]
        public IEnumerator DisposingRestoresOutsideFocusAndReleasedBindingsCannotRun()
        {
            var outside = new Button { name = "outside", text = "Outside" };
            _document.rootVisualElement.Add(outside);
            outside.Focus();
            int callbacks = 0;
            IDisposable binding = null;
            _navigator.Register(new ScreenDefinition("view", () =>
            {
                VisualElement root = CreateButtons();
                binding = UiControls.BindButton(root, "first", () => callbacks++);
                return root;
            }, "first", release: root => binding.Dispose()));
            _navigator.Open("view");
            yield return null;
            Button control = _navigator.CurrentView.Q<Button>("first");
            using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled()) control.SendEvent(submit);
            Assert.That(callbacks, Is.EqualTo(1));
            _navigator.Dispose();
            Assert.That(outside.focusController.focusedElement, Is.SameAs(outside));
            _document.rootVisualElement.Add(control);
            using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled()) control.SendEvent(submit);
            Assert.That(callbacks, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator ToggleAndSliderBindingsStopIndependentlyWhenDisposed()
        {
            var toggle = new Toggle { name = "toggle" };
            var slider = new Slider { name = "slider", lowValue = 0, highValue = 1 };
            _document.rootVisualElement.Add(toggle);
            _document.rootVisualElement.Add(slider);
            int toggleCalls = 0;
            int sliderCalls = 0;
            IDisposable toggleBinding = UiControls.BindToggle(_document.rootVisualElement, "toggle", value => toggleCalls++);
            IDisposable sliderBinding = UiControls.BindSlider(_document.rootVisualElement, "slider", value => sliderCalls++);
            yield return null;
            Assert.That(toggleCalls + sliderCalls, Is.Zero);
            toggle.value = true;
            slider.value = 0.5f;
            Assert.That(toggleCalls, Is.EqualTo(1));
            Assert.That(sliderCalls, Is.EqualTo(1));
            toggleBinding.Dispose();
            toggleBinding.Dispose();
            toggle.value = false;
            slider.value = 0.75f;
            Assert.That(toggleCalls, Is.EqualTo(1));
            Assert.That(sliderCalls, Is.EqualTo(2));
            sliderBinding.Dispose();
            slider.value = 1;
            Assert.That(sliderCalls, Is.EqualTo(2));
        }

        private static VisualElement CreateButtons()
        {
            var root = new VisualElement();
            root.style.flexGrow = 1;
            root.Add(new Button { name = "first", text = "First" });
            root.Add(new Button { name = "second", text = "Second" });
            return root;
        }

        private static void SendTab(VisualElement target, bool reverse)
        {
            var input = new Event { type = EventType.KeyDown, keyCode = KeyCode.Tab, character = '\t', modifiers = reverse ? EventModifiers.Shift : EventModifiers.None };
            using (KeyDownEvent key = KeyDownEvent.GetPooled(input)) target.SendEvent(key);
        }
    }
}
