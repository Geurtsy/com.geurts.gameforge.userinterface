// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Geurts.GameForge.UserInterface.Tests
{
    /// <summary>Exercises Navigator Play Mode behavior with isolated inputs and owned fixture cleanup.</summary>
    public sealed class NavigatorPlayModeTests
    {
        private GameObject _owner;
        private PanelSettings _panel;
        private UIDocument _document;
        private ScreenNavigator _navigator;
        private float _timeScale;

        /// <summary>Creates isolated fixture inputs and captures state needed for restoration after this test.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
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
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Assert.That(font, Is.Not.Null, "Native text editing needs valid glyph layout in this isolated panel.");
            _document.rootVisualElement.style.unityFontDefinition = FontDefinition.FromFont(font);
            _navigator = new ScreenNavigator(_document.rootVisualElement);
        }

        /// <summary>Restores retained fixture state and removes only resources created by this test.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            _navigator?.Dispose();
            Time.timeScale = _timeScale;
            UnityEngine.Object.Destroy(_owner);
            UnityEngine.Object.Destroy(_panel);
            yield return null;
        }

        /// <summary>Asserts paused Popup Cycles Tab And Restores Screen Focus On Cancel using isolated fixture state.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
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

        /// <summary>Asserts disposing Restores Outside Focus And Released Bindings Cannot Run using isolated fixture state.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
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

        /// <summary>Asserts toggle And Slider Bindings Stop Independently When Disposed using isolated fixture state.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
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

        /// <summary>Modal Tab includes native numeric inputs and traverses each composite leaf in both directions.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator PopupTabTraversesCompositeSlidersAndKeepsNumericInputEditable()
        {
            Time.timeScale = 0;
            VisualElement leaf = null;
            var popup = new VisualElement();
            popup.RegisterCallback<FocusInEvent>(evt => leaf = evt.target as VisualElement, TrickleDown.TrickleDown);
            popup.Add(new Label("Audio") { name = "heading", focusable = false });
            var first = new Slider("Master", 0, 100) { name = "master", showInputField = true, value = 80 };
            var second = new Slider("Music", 0, 100) { name = "music", showInputField = true, value = 60 };
            popup.Add(first); popup.Add(second);
            popup.Add(new Toggle("Fullscreen") { name = "fullscreen" });
            popup.Add(new DropdownField("Quality", new List<string> { "Low", "High" }, 1) { name = "quality" });
            popup.Add(new Button { name = "back", text = "Back" });
            _navigator.Register(new ScreenDefinition("main", CreateButtons, "second"));
            _navigator.Register(new ScreenDefinition("settings", () => popup, "master"));
            _navigator.Open("main"); yield return null;
            _navigator.OpenPopup("settings"); yield return null; yield return null;
            first.Focus(); yield return null;
            Assert.That(leaf, Is.Not.Null);
            var initial = leaf;
            var visited = new List<VisualElement>();
            for (int step = 0; step < 24; step++)
            {
                Assert.That(popup.Contains(leaf), Is.True, "Tab must stay inside the active popup.");
                Assert.That(visited.Contains(leaf), Is.False, "Tab returned to a native leaf before completing its cycle.");
                visited.Add(leaf);
                SendTab(popup, false); yield return null;
                if (ReferenceEquals(leaf, initial)) break;
            }
            Assert.That(leaf, Is.SameAs(initial), "Forward Tab must wrap within the popup.");
            var rows = visited.Select(item => RowName(popup, item)).Distinct().ToArray();
            Assert.That(rows, Is.EqualTo(new[] { "master", "music", "fullscreen", "quality", "back" }));
            var firstInput = first.Q<TextField>();
            var secondInput = second.Q<TextField>();
            Assert.That(firstInput, Is.Not.Null); Assert.That(secondInput, Is.Not.Null);
            Assert.That(visited.Exists(item => firstInput.Contains(item)), Is.True, "Master's numeric input must have a keyboard stop.");
            Assert.That(visited.Exists(item => secondInput.Contains(item)), Is.True, "Music's numeric input must have a keyboard stop.");
            for (int index = visited.Count - 1; index >= 0; index--)
            {
                SendTab(popup, true); yield return null;
                Assert.That(leaf, Is.SameAs(visited[index]), "Shift+Tab must reverse the native leaf order.");
            }
            firstInput.Focus(); yield return null;
            Assert.That(firstInput.Contains(leaf), Is.True);
            firstInput.SelectAll(); yield return null;
            using (var key = KeyDownEvent.GetPooled('4', KeyCode.Alpha4, EventModifiers.None)) popup.SendEvent(key);
            using (var key = KeyUpEvent.GetPooled('4', KeyCode.Alpha4, EventModifiers.None)) popup.SendEvent(key);
            yield return null;
            Assert.That(firstInput.value, Is.EqualTo("4"), "The first key must replace the selected numeric text before another key is sent.");
            using (var key = KeyDownEvent.GetPooled('2', KeyCode.Alpha2, EventModifiers.None)) popup.SendEvent(key);
            using (var key = KeyUpEvent.GetPooled('2', KeyCode.Alpha2, EventModifiers.None)) popup.SendEvent(key);
            yield return null;
            Assert.That(firstInput.value, Is.EqualTo("42"), "Ordinary character input must still reach the native numeric editor.");
            Assert.That(first.value, Is.EqualTo(42));
            Assert.That(Time.timeScale, Is.Zero);
        }

        /// <summary>The native ring honours positive tab order and excludes headings, hidden and disabled controls.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator PopupTabHonoursExplicitOrderAndSkipsUnavailableControls()
        {
            var popup = new VisualElement();
            var zero = new Button { name = "zero", text = "Default order", tabIndex = 0 };
            var second = new Button { name = "second", text = "Second", tabIndex = 2 };
            var first = new Button { name = "first", text = "First", tabIndex = 1 };
            var disabled = new Button { name = "disabled", text = "Disabled", tabIndex = 1 }; disabled.SetEnabled(false);
            var hidden = new Button { name = "hidden", text = "Hidden", tabIndex = 1 }; hidden.style.display = DisplayStyle.None;
            foreach (var button in new[] { zero, second, first, disabled, hidden }) button.style.height = 24;
            popup.Add(zero); popup.Add(second); popup.Add(new Label("Heading") { focusable = false });
            popup.Add(disabled); popup.Add(hidden); popup.Add(first);
            _navigator.Register(new ScreenDefinition("popup", () => popup));
            _navigator.OpenPopup("popup"); yield return null; yield return null;
            Assert.That(popup.focusController.focusedElement, Is.SameAs(first));
            foreach (var expected in new[] { second, zero, first })
            {
                SendTab(popup, false); yield return null;
                Assert.That(popup.focusController.focusedElement, Is.SameAs(expected));
            }
            foreach (var expected in new[] { zero, second, first })
            {
                SendTab(popup, true); yield return null;
                Assert.That(popup.focusController.focusedElement, Is.SameAs(expected));
            }
        }

        /// <summary>Pending layout focus work yields to independent UI and is released on disposal.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator InitialFocusRetryDoesNotReclaimOutsideFocusAfterAUserChoiceOrDisposal()
        {
            var outside = new Button { text = "Independent UI" }; outside.style.height = 24;
            _document.rootVisualElement.Add(outside); yield return null;
            _navigator.Register(new ScreenDefinition("empty", () => new VisualElement()));
            _navigator.OpenPopup("empty");
            outside.Focus();
            for (int frame = 0; frame < 5; frame++) yield return null;
            Assert.That(outside.focusController.focusedElement, Is.SameAs(outside));
            _navigator.Close();
            _navigator.OpenPopup("empty");
            _navigator.Dispose();
            outside.Focus();
            for (int frame = 0; frame < 5; frame++) yield return null;
            Assert.That(outside.focusController.focusedElement, Is.SameAs(outside));
        }
        /// <summary>A deferred focus callback can choose another UI without the next retry reclaiming it.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator DeferredFocusCallbackCanYieldToIndependentUi()
        {
            var outside = new Button { text = "Independent UI" }; outside.style.height = 24;
            _document.rootVisualElement.Add(outside); yield return null;
            int transfers = 0;
            _navigator.Register(new ScreenDefinition("popup", () =>
            {
                var view = CreateButtons();
                view.Q<Button>("first").RegisterCallback<FocusEvent>(_ =>
                {
                    if (transfers++ == 0) outside.Focus();
                });
                return view;
            }));
            _navigator.OpenPopup("popup");
            for (int frame = 0; frame < 6; frame++) yield return null;
            Assert.That(transfers, Is.EqualTo(1));
            Assert.That(outside.focusController.focusedElement, Is.SameAs(outside));
        }

        /// <summary>An older retry cannot cancel the initial focus work of a popup opened by its callback.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator DeferredFocusCallbackCanOpenAnotherPopupWithoutLosingItsFocusWork()
        {
            int opened = 0;
            _navigator.Register(new ScreenDefinition("second-popup", CreateButtons));
            _navigator.Register(new ScreenDefinition("first-popup", () =>
            {
                var view = CreateButtons();
                view.Q<Button>("first").RegisterCallback<FocusEvent>(_ =>
                {
                    if (opened++ == 0) _navigator.OpenPopup("second-popup");
                });
                return view;
            }));
            _navigator.OpenPopup("first-popup");
            for (int frame = 0; frame < 6; frame++) yield return null;
            Assert.That(opened, Is.EqualTo(1));
            Assert.That(_navigator.CurrentId, Is.EqualTo("second-popup"));
            Assert.That(_navigator.PopupCount, Is.EqualTo(2));
            var expected = _navigator.CurrentView.Q<Button>("first");
            Assert.That(expected.focusController.focusedElement, Is.SameAs(expected));
        }
        /// <summary>The immediate initial-focus callback can retain the previously focused independent control.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator InitialFocusCallbackCanReturnToTheOriginalIndependentControl()
        {
            var outside = new Button { text = "Independent UI" }; outside.style.height = 24;
            _document.rootVisualElement.Add(outside); yield return null;
            outside.Focus();
            int transfers = 0;
            _navigator.Register(new ScreenDefinition("popup", () =>
            {
                var view = CreateButtons();
                view.Q<Button>("first").RegisterCallback<FocusEvent>(_ =>
                {
                    if (transfers++ == 0) outside.Focus();
                });
                return view;
            }, "first"));
            _navigator.OpenPopup("popup");
            for (int frame = 0; frame < 6; frame++) yield return null;
            Assert.That(transfers, Is.EqualTo(1));
            Assert.That(outside.focusController.focusedElement, Is.SameAs(outside));
        }
        /// <summary>Walks up to the row directly owned by the supplied view.</summary>
        /// <param name="root">The root of the fixture tree being inspected.</param>
        /// <param name="element">The specific element queried by the test.</param>
        /// <returns>The owning row name or null when the element is outside the view.</returns>
        private static string RowName(VisualElement root, VisualElement element)
        {
            while (element != null && element.parent != root) element = element.parent;
            return element?.name;
        }
        /// <summary>Builds the fixture menu with individually identifiable focus targets.</summary>
        /// <returns>The menu root containing the test buttons.</returns>
        private static VisualElement CreateButtons()
        {
            var root = new VisualElement();
            root.style.flexGrow = 1;
            root.Add(new Button { name = "first", text = "First" });
            root.Add(new Button { name = "second", text = "Second" });
            return root;
        }

        /// <summary>Sends the selected direction of Tab navigation to the fixture target.</summary>
        /// <param name="target">The focused element receiving the synthetic key event.</param>
        /// <param name="reverse">Whether to send Shift+Tab instead of forward Tab.</param>
        private static void SendTab(VisualElement target, bool reverse)
        {
            var input = new Event { type = EventType.KeyDown, keyCode = KeyCode.Tab, character = '\t', modifiers = reverse ? EventModifiers.Shift : EventModifiers.None };
            using (KeyDownEvent key = KeyDownEvent.GetPooled(input)) target.SendEvent(key);
        }
    }
}
