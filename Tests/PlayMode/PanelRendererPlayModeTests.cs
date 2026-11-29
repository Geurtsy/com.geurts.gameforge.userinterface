// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Geurts.GameForge.UserInterface.Tests
{
    /// <summary>Exercises Panel Renderer Play Mode behavior with isolated inputs and owned fixture cleanup.</summary>
    public sealed class PanelRendererPlayModeTests
    {
        private GameObject _owner;
        private PanelRenderer _renderer;
        private PanelSettings _panel;
        private UiTheme _theme;
        private MenuAsset _menu;
        private ScreenAsset _main, _pause;
        private UiAction _opened, _closed;
        private UserInterfaceHost _host;
        private UserInterfaceService _service;
        private VisualTreeAsset _replacement;
        private int _openCalls, _closeCalls;

        /// <summary>Creates isolated fixture inputs and captures state needed for restoration after this test.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _openCalls = _closeCalls = 0;
            _theme = ScriptableObject.CreateInstance<UiTheme>();
            _main = Screen("main"); _pause = Screen("pause");
            _opened = ScriptableObject.CreateInstance<UiAction>(); _opened.Invoked += () => _openCalls++;
            _closed = ScriptableObject.CreateInstance<UiAction>(); _closed.Invoked += () => _closeCalls++;
            _menu = ScriptableObject.CreateInstance<MenuAsset>();
            _menu.Configure(_theme, new[] { _main, _pause }, "main");
            _menu.ConfigurePauseActions(_opened, _closed);
            _panel = ScriptableObject.CreateInstance<PanelSettings>();
            _owner = new GameObject("Panel Renderer lifecycle test");
            _owner.SetActive(false);
            _renderer = _owner.AddComponent<PanelRenderer>(); _renderer.panelSettings = _panel;
            _host = _owner.AddComponent<UserInterfaceHost>(); _host.Configure(_menu);
            _owner.SetActive(true);
            yield return null; yield return null;
            // Remove fixture registry subscriptions while keeping the actual component enabled for native reload callbacks.
            Call("OnDisable");
            _service = (UserInterfaceService)Activator.CreateInstance(typeof(UserInterfaceService),
                BindingFlags.Instance | BindingFlags.NonPublic, null, new object[] { new UserInterfacePreferences() }, null);
            Call("Attach", _service, null);
            Assert.That(_host.Navigator, Is.Not.Null, _host.Status);
            Assert.That(_host.Navigator.CurrentView.panel, Is.Not.Null);
        }

        /// <summary>Restores retained fixture state and removes only resources created by this test.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_host) Call("OnDisable");
            _service?.Dispose();
            foreach (var value in new UnityEngine.Object[] { _owner, _panel, _theme, _menu, _main, _pause, _opened, _closed, _replacement })
                if (value) UnityEngine.Object.Destroy(value);
            yield return null;
        }

        /// <summary>Asserts native Reload Preserves Navigation And Does Not Repeat Pause Actions using isolated fixture state.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator NativeReloadPreservesNavigationAndDoesNotRepeatPauseActions()
        {
            Assert.That(_host.OpenPopup("pause"), Is.True);
            var previous = _host.Navigator;
            Assert.That(_openCalls, Is.EqualTo(1));
            _replacement = ScriptableObject.CreateInstance<VisualTreeAsset>();
            _renderer.visualTreeAsset = _replacement;
            for (int i = 0; i < 30 && ReferenceEquals(previous, _host.Navigator); i++) yield return null;
            Assert.That(previous.IsDisposed, Is.True, "The native reload callback must replace the previous navigation tree.");
            Assert.That(_host.Navigator.ScreenCount, Is.EqualTo(1));
            Assert.That(_host.Navigator.PopupCount, Is.EqualTo(1));
            Assert.That(_host.Navigator.CurrentId, Is.EqualTo("pause"));
            Assert.That(_host.Navigator.CurrentView.panel, Is.Not.Null);
            Assert.That(_openCalls, Is.EqualTo(1));
            Assert.That(_closeCalls, Is.Zero);
            Assert.That(_host.Resume(), Is.True);
            Assert.That(_closeCalls, Is.EqualTo(1));
        }

        /// <summary>Asserts disabling Host Removes Owned Ui And Reload Subscription using isolated fixture state.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator DisablingHostRemovesOwnedUiAndReloadSubscription()
        {
            var previous = _host.Navigator;
            int ready = 0; _host.Ready += _ => ready++;
            _host.enabled = false;
            Assert.That(previous.IsDisposed, Is.True);
            Assert.That(_host.Navigator, Is.Null);
            _replacement = ScriptableObject.CreateInstance<VisualTreeAsset>();
            _renderer.visualTreeAsset = _replacement;
            yield return null; yield return null;
            Assert.That(ready, Is.Zero);
            Assert.That(_host.Navigator, Is.Null);
            _host.enabled = true;
            yield return null;
            Call("OnDisable");
            Call("Attach", _service, null);
            Assert.That(_host.Navigator.CurrentId, Is.EqualTo("main"));
            Assert.That(_host.Navigator.CurrentView.panel, Is.Not.Null);
        }

        /// <summary>Asserts repeated Binding Does Not Duplicate Callbacks Or Owned Views using isolated fixture state.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator RepeatedBindingDoesNotDuplicateCallbacksOrOwnedViews()
        {
            var original = _host.Navigator;
            Call("BindSurface"); Call("BindSurface");
            yield return null;
            Assert.That(_host.Navigator, Is.SameAs(original));
            Assert.That(_host.Navigator.ScreenCount, Is.EqualTo(1));
            _main.ConfigurePresentation("Changed title", "Live authoring");
            _main.NotifyChanged();
            yield return null; yield return null;
            Assert.That(original.IsDisposed, Is.True);
            Assert.That(_host.Navigator.ScreenCount, Is.EqualTo(1));
            Assert.That(_host.Navigator.CurrentView.Q<Label>("menu-title").text, Is.EqualTo("Changed title"));
        }

        /// <summary>Creates a screen definition for the native panel host fixture.</summary>
        /// <param name="id">The stable identity of the screen, setting or selected authored control.</param>
        /// <returns>The configured fixture screen asset.</returns>
        private static ScreenAsset Screen(string id)
        {
            var screen = ScriptableObject.CreateInstance<ScreenAsset>();
            screen.ConfigureControls(id, null, null, "back", true,
                new[] { new UiControlBinding { ElementName = "back", Kind = UI_CONTROL_KIND.BUTTON, Caption = "Back", Action = UI_BUTTON_ACTION.BACK } });
            return screen;
        }

        /// <summary>Invokes a private method on the fixture&#x27;s panel host.</summary>
        /// <param name="method">The exact private fixture method name.</param>
        /// <param name="args">Arguments supplied to the fixture method.</param>
        private void Call(string method, params object[] args)
            => typeof(UserInterfaceHost).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_host, args);
    }
}
