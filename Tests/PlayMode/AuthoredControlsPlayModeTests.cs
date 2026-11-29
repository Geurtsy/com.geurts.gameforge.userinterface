// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Geurts.GameForge.UserInterface.Tests
{
    /// <summary>Exercises mixed authored controls and typed game connections on a runtime panel without desktop input.</summary>
    public sealed class AuthoredControlsPlayModeTests
    {
        private readonly List<ScriptableObject> _assets = new List<ScriptableObject>();
        private GameObject _owner, _listeners;
        private PanelSettings _panel;
        private VisualElement _root;
        private ScreenNavigator _navigator;
        private UiBoolValue _toggleValue;
        private UiFloatValue _sliderValue;

        /// <summary>Creates isolated fixture inputs and captures state needed for restoration after this test.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _panel = ScriptableObject.CreateInstance<PanelSettings>();
            _owner = new GameObject("Authored controls runtime panel");
            _owner.AddComponent<UIDocument>().panelSettings = _panel;
            yield return null;
            _root = _owner.GetComponent<UIDocument>().rootVisualElement;
            _root.style.width = 800; _root.style.height = 600;
            _navigator = new ScreenNavigator(_root);
            _toggleValue = Asset<UiBoolValue>(); _toggleValue.ConfigureDefault(true);
            _sliderValue = Asset<UiFloatValue>(); _sliderValue.ConfigureDefault(.65f);
        }

        /// <summary>Restores retained fixture state and removes only resources created by this test.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            _navigator?.Dispose();
            if (_listeners) UnityEngine.Object.Destroy(_listeners);
            UnityEngine.Object.Destroy(_owner); UnityEngine.Object.Destroy(_panel);
            foreach (var asset in _assets) if (asset) UnityEngine.Object.Destroy(asset);
            _assets.Clear();
            yield return null;
        }

        /// <summary>Headings share the ordered list but never become keyboard controls or invoke actions.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator MixedRowsKeepOrderAndHeadingsStayNoninteractive()
        {
            int actions = 0;
            var action = Asset<UiAction>(); action.Invoked += () => actions++;
            Register("settings", new UiControlBinding { Kind = UI_CONTROL_KIND.HEADING, ElementName = "section", Caption = "Audio", GameAction = action },
                Toggle(), Slider(), new UiControlBinding { Kind = UI_CONTROL_KIND.BUTTON, ElementName = "apply", Caption = "Apply", Action = UI_BUTTON_ACTION.INVOKE_ACTION, GameAction = action });
            Assert.That(_navigator.Open("settings"), Is.True);
            yield return null;
            var view = _navigator.CurrentView;
            CollectionAssert.AreEqual(new[] { "section", "toggle", "slider", "apply" }, view.Q("menu-actions").Children().Select(item => item.name).ToArray());
            var heading = view.Q<Label>("section");
            Assert.That(heading.text, Is.EqualTo("Audio"));
            Assert.That(heading.ClassListContains("ggf-heading"), Is.True);
            Assert.That(heading.focusable, Is.False);
            using (var submit = NavigationSubmitEvent.GetPooled()) heading.SendEvent(submit);
            Assert.That(actions, Is.Zero);
            var button = view.Q<Button>("apply"); button.Focus();
            using (var submit = NavigationSubmitEvent.GetPooled()) button.SendEvent(submit);
            Assert.That(actions, Is.EqualTo(1));
        }

        /// <summary>Opening and external hydration update visible values without applying settings or emitting user changes.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator HydrationAndReopeningReadCurrentValuesWithoutSubmitting()
        {
            int submissions = 0;
            _toggleValue.UserChanged += _ => submissions++;
            _sliderValue.UserChanged += _ => submissions++;
            _toggleValue.SetValue(false); _sliderValue.SetValue(.8f);
            Register("settings", Toggle(), Slider());
            _navigator.Open("settings"); yield return null;
            Assert.That(_navigator.CurrentView.Q<Toggle>("toggle").value, Is.False);
            Assert.That(_navigator.CurrentView.Q<Slider>("slider").value, Is.EqualTo(.8f));
            _toggleValue.SetValue(true); _sliderValue.SetValue(.25f);
            Assert.That(_navigator.CurrentView.Q<Toggle>("toggle").value, Is.True);
            Assert.That(_navigator.CurrentView.Q<Slider>("slider").value, Is.EqualTo(.25f));
            _navigator.Close(); _navigator.Open("settings"); yield return null;
            Assert.That(_navigator.CurrentView.Q<Slider>("slider").value, Is.EqualTo(.25f));
            Assert.That(submissions, Is.Zero);
            Assert.That(_toggleValue.DefaultValue, Is.True);
            Assert.That(_sliderValue.DefaultValue, Is.EqualTo(.65f));
        }

        /// <summary>Two simultaneously bound views synchronize through one channel and submit only once per user change.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator UserChangesSynchronizeOtherViewsAndDeliverTypedValuesOnce()
        {
            var toggles = new List<bool>(); var sliders = new List<float>();
            _toggleValue.UserChanged += toggles.Add; _sliderValue.UserChanged += sliders.Add;
            Register("first", Toggle(), Slider()); Register("second", Toggle(), Slider());
            _navigator.Open("first"); var first = _navigator.CurrentView;
            _navigator.OpenPopup("second"); var second = _navigator.CurrentView;
            yield return null;
            second.Q<Toggle>("toggle").value = false;
            second.Q<Slider>("slider").value = .4f;
            Assert.That(first.Q<Toggle>("toggle").value, Is.False);
            Assert.That(first.Q<Slider>("slider").value, Is.EqualTo(.4f));
            CollectionAssert.AreEqual(new[] { false }, toggles);
            CollectionAssert.AreEqual(new[] { .4f }, sliders);
            second.Q<Slider>("slider").value = .4f;
            Assert.That(sliders.Count, Is.EqualTo(1));
        }

        /// <summary>Range limits constrain presentation without changing external state merely because a menu opens.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator OutOfRangeExternalValueClampsDisplayWithoutChangingChannel()
        {
            int submissions = 0; _sliderValue.UserChanged += _ => submissions++;
            _sliderValue.SetValue(5f);
            Register("settings", Slider()); _navigator.Open("settings"); yield return null;
            var slider = _navigator.CurrentView.Q<Slider>("slider");
            Assert.That(slider.value, Is.EqualTo(1f));
            Assert.That(_sliderValue.Value, Is.EqualTo(5f));
            _sliderValue.SetValue(-3f);
            Assert.That(slider.value, Is.Zero); Assert.That(_sliderValue.Value, Is.EqualTo(-3f));
            Assert.That(submissions, Is.Zero);
            Assert.Throws<ArgumentOutOfRangeException>(() => _sliderValue.SetValue(float.NaN));
            Assert.That(_sliderValue.Value, Is.EqualTo(-3f));
        }

        /// <summary>Retired views release both directions of binding even if their tree is later attached elsewhere.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator ClosedViewCannotSubmitOrReceiveChannelUpdates()
        {
            int submissions = 0; _toggleValue.UserChanged += _ => submissions++;
            Register("settings", Toggle(), Slider()); _navigator.Open("settings"); yield return null;
            var retired = _navigator.CurrentView;
            var toggle = retired.Q<Toggle>("toggle"); var slider = retired.Q<Slider>("slider");
            _navigator.Close(); _root.Add(retired); yield return null;
            toggle.value = false; slider.value = .3f;
            Assert.That(_toggleValue.Value, Is.True); Assert.That(_sliderValue.Value, Is.EqualTo(.65f));
            Assert.That(submissions, Is.Zero);
            _toggleValue.SetValue(false); _toggleValue.SetValue(true); _sliderValue.SetValue(.9f);
            Assert.That(toggle.value, Is.False); Assert.That(slider.value, Is.EqualTo(.3f));
        }

        /// <summary>Scene connections receive dynamic payloads, ignore hydration and unsubscribe across disable/enable.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator SceneListenersUseTypedUnityEventsWithoutDuplicateSubscriptions()
        {
            _listeners = new GameObject("Typed game callbacks"); _listeners.SetActive(false);
            var toggle = _listeners.AddComponent<UiBoolValueListener>(); toggle.Configure(_toggleValue);
            var slider = _listeners.AddComponent<UiFloatValueListener>(); slider.Configure(_sliderValue);
            var boolCalls = new List<bool>(); var floatCalls = new List<float>();
            Response<bool>(toggle).AddListener(boolCalls.Add); Response<float>(slider).AddListener(floatCalls.Add);
            _listeners.SetActive(true); yield return null;
            _toggleValue.SetValue(false); _sliderValue.SetValue(.2f);
            Assert.That(boolCalls, Is.Empty); Assert.That(floatCalls, Is.Empty);
            _toggleValue.SubmitValue(true); _sliderValue.SubmitValue(.3f);
            CollectionAssert.AreEqual(new[] { true }, boolCalls); CollectionAssert.AreEqual(new[] { .3f }, floatCalls);
            _listeners.SetActive(false);
            _toggleValue.SubmitValue(false); _sliderValue.SubmitValue(.4f);
            _listeners.SetActive(true); _listeners.SetActive(false); _listeners.SetActive(true);
            _toggleValue.SubmitValue(true); _sliderValue.SubmitValue(.5f);
            Assert.That(boolCalls.Count, Is.EqualTo(2)); Assert.That(floatCalls.Count, Is.EqualTo(2));
            Assert.That(floatCalls[1], Is.EqualTo(.5f));
        }

        /// <summary>Registers a fixture screen with the supplied typed control bindings.</summary>
        /// <param name="id">The stable identity of the screen, setting or selected authored control.</param>
        /// <param name="controls">The authored controls assigned to the fixture screen.</param>
        private void Register(string id, params UiControlBinding[] controls)
        {
            var screen = Asset<ScreenAsset>();
            screen.ConfigureControls(id, null, null, null, true, controls);
            _navigator.Register(screen.ToDefinition(_navigator));
        }
        /// <summary>Creates a fixture toggle connected to the authored boolean value.</summary>
        /// <returns>The authored control binding.</returns>
        private UiControlBinding Toggle() => new UiControlBinding { Kind = UI_CONTROL_KIND.TOGGLE, ElementName = "toggle", Caption = "Enable feature", ToggleValue = _toggleValue };
        /// <summary>Creates a bounded fixture slider connected to the authored float value.</summary>
        /// <returns>The authored control binding.</returns>
        private UiControlBinding Slider() => new UiControlBinding { Kind = UI_CONTROL_KIND.SLIDER, ElementName = "slider", Caption = "Amount", SliderValue = _sliderValue, SliderMinimum = 0, SliderMaximum = 1 };
        /// <summary>Creates a temporary typed asset and records it for test cleanup.</summary>
        /// <typeparam name="T">The fixture object or callback value type selected by the test.</typeparam>
        /// <returns>The in-memory fixture asset.</returns>
        private T Asset<T>() where T : ScriptableObject { var asset = ScriptableObject.CreateInstance<T>(); _assets.Add(asset); return asset; }
        /// <summary>Reads the typed callback from the owning scene listener.</summary>
        /// <typeparam name="T">The fixture object or callback value type selected by the test.</typeparam>
        /// <param name="listener">The scene listener supplying the serialized event.</param>
        /// <returns>The user-change event used by the fixture.</returns>
        private static UnityEvent<T> Response<T>(Component listener)
            => (UnityEvent<T>)listener.GetType().GetField("_onUserChanged", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(listener);
    }
}
