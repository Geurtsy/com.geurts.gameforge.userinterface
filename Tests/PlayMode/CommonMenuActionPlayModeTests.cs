// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Geurts.GameForge.UserInterface.Tests
{
    /// <summary>Exercises authored menu bindings with synthetic UI Toolkit events and a harmless instance-owned quit callback.</summary>
    public sealed class CommonMenuActionPlayModeTests
    {
        private readonly List<ScriptableObject> _assets = new List<ScriptableObject>();
        private GameObject _owner;
        private PanelSettings _panel;
        private VisualElement _root;
        private ScreenNavigator _navigator;
        private float _timeScale;

        /// <summary>Creates isolated fixture inputs and captures state needed for restoration after this test.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _timeScale = Time.timeScale;
            _panel = ScriptableObject.CreateInstance<PanelSettings>();
            _owner = new GameObject("UI Foundations common action tests");
            var document = _owner.AddComponent<UIDocument>();
            document.panelSettings = _panel;
            yield return null;
            _root = document.rootVisualElement;
            _root.style.width = 800;
            _root.style.height = 600;
            _navigator = new ScreenNavigator(_root);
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
            foreach (var asset in _assets) UnityEngine.Object.Destroy(asset);
            _assets.Clear();
            yield return null;
        }

        /// <summary>Asserts existing Serialized Button Operations Retain Their Meaning using isolated fixture state.</summary>
        [Test]
        public void ExistingSerializedButtonOperationsRetainTheirMeaning()
        {
            var legacy = new[]
            {
                UI_BUTTON_ACTION.OPEN_SCREEN, UI_BUTTON_ACTION.OPEN_POPUP,
                UI_BUTTON_ACTION.REPLACE_SCREEN, UI_BUTTON_ACTION.BACK,
                UI_BUTTON_ACTION.CLOSE, UI_BUTTON_ACTION.CLOSE_ALL,
                UI_BUTTON_ACTION.APPEARANCE, UI_BUTTON_ACTION.INVOKE_ACTION
            };
            for (int index = 0; index < legacy.Length; index++)
            {
                var binding = JsonUtility.FromJson<UiButtonBinding>("{\"Action\":" + index + "}");
                Assert.That(binding.Action, Is.EqualTo(legacy[index]), "Previously authored operation " + index);
            }
        }

        /// <summary>Asserts settings Appearance And Resume Retain Underlying Caller While Paused using isolated fixture state.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator SettingsAppearanceAndResumeRetainUnderlyingCallerWhilePaused()
        {
            Time.timeScale = 0;
            int resumes = 0;
            var resumed = NewAction(() => resumes++);
            Register("main", Binding("settings", UI_BUTTON_ACTION.OPEN_SETTINGS), Binding("resume", UI_BUTTON_ACTION.RESUME, resumed));
            Register("pause", Binding("settings", UI_BUTTON_ACTION.OPEN_SETTINGS));
            Register("settings", Binding("back", UI_BUTTON_ACTION.BACK), Binding("appearance", UI_BUTTON_ACTION.APPEARANCE), Binding("resume", UI_BUTTON_ACTION.RESUME, resumed));
            Register("appearance", Binding("back", UI_BUTTON_ACTION.BACK));
            _navigator.Open("main");
            yield return null;
            var main = _navigator.CurrentView;
            yield return Submit(main.Q<Button>("settings"));
            yield return null;
            Assert.That(_navigator.CurrentId, Is.EqualTo("settings"));
            Assert.That(_navigator.ScreenCount, Is.EqualTo(1));
            yield return Submit(_navigator.CurrentView.Q<Button>("back"));
            Assert.That(_navigator.CurrentView, Is.SameAs(main));
            yield return Submit(main.Q<Button>("resume"));
            Assert.That(_navigator.CurrentView, Is.SameAs(main), "Resume without pause must not discard another screen.");
            Assert.That(resumes, Is.Zero);

            _navigator.OpenPopup("pause");
            yield return null;
            yield return Submit(_navigator.CurrentView.Q<Button>("settings"));
            yield return null;
            var settings = _navigator.CurrentView;
            yield return Submit(settings.Q<Button>("appearance"));
            yield return null;
            Assert.That(_navigator.PopupCount, Is.EqualTo(3));
            yield return Submit(_navigator.CurrentView.Q<Button>("back"));
            Assert.That(_navigator.CurrentView, Is.SameAs(settings));
            yield return Submit(settings.Q<Button>("resume"));
            Assert.That(_navigator.CurrentView, Is.SameAs(main));
            Assert.That(_navigator.PopupCount, Is.Zero);
            Assert.That(_navigator.ScreenCount, Is.EqualTo(1));
            Assert.That(resumes, Is.EqualTo(1));
            Assert.That(Time.timeScale, Is.Zero);
        }

        /// <summary>Asserts return To Main Requires Its Target And Replaces The Whole Menu Stack using isolated fixture state.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator ReturnToMainRequiresItsTargetAndReplacesTheWholeMenuStack()
        {
            int returned = 0;
            var returning = NewAction(() => returned++);
            Register("game-menu", Binding("return", UI_BUTTON_ACTION.RETURN_TO_MAIN, returning));
            Register("pause", Binding("return", UI_BUTTON_ACTION.RETURN_TO_MAIN, returning));
            _navigator.Open("game-menu");
            yield return null;
            var original = _navigator.CurrentView;
            yield return Submit(original.Q<Button>("return"));
            Assert.That(_navigator.CurrentView, Is.SameAs(original), "An unknown main screen must leave current navigation intact.");
            Assert.That(returned, Is.Zero);
            Register("main", Binding("back", UI_BUTTON_ACTION.BACK));
            _navigator.OpenPopup("pause");
            yield return null;
            yield return Submit(_navigator.CurrentView.Q<Button>("return"));
            Assert.That(_navigator.CurrentId, Is.EqualTo("main"));
            Assert.That(_navigator.ScreenCount, Is.EqualTo(1));
            Assert.That(_navigator.PopupCount, Is.Zero);
            Assert.That(_navigator.Contains("game-menu"), Is.False);
            Assert.That(returned, Is.EqualTo(1));
        }

        /// <summary>Asserts quit Needs Confirmation And Retired Bindings Cannot Request Exit using isolated fixture state.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator QuitNeedsConfirmationAndRetiredBindingsCannotRequestExit()
        {
            Time.timeScale = 0;
            var calls = new List<string>();
            var quitting = NewAction(() => calls.Add("hook"));
            Register("main", Binding("back", UI_BUTTON_ACTION.BACK));
            var confirmation = NewScreen("confirm-quit",
                Binding("cancel", UI_BUTTON_ACTION.CLOSE), Binding("confirm", UI_BUTTON_ACTION.QUIT_APPLICATION, quitting));
            _navigator.Register(confirmation.ToDefinition(_navigator, null, () => calls.Add("quit")));
            _navigator.Open("main");
            _navigator.OpenPopup("confirm-quit");
            yield return null;
            var retired = _navigator.CurrentView.Q<Button>("confirm");
            yield return Submit(_navigator.CurrentView.Q<Button>("cancel"));
            Assert.That(calls, Is.Empty);
            Assert.That(_navigator.CurrentId, Is.EqualTo("main"));
            _root.Add(retired);
            yield return Submit(retired);
            Assert.That(calls, Is.Empty, "A released confirmation must not retain its quit callback.");
            retired.RemoveFromHierarchy();

            _navigator.OpenPopup("confirm-quit");
            yield return null;
            var active = _navigator.CurrentView.Q<Button>("confirm");
            yield return Submit(active);
            CollectionAssert.AreEqual(new[] { "hook", "quit" }, calls);
            Assert.That(_navigator.CurrentId, Is.EqualTo("confirm-quit"), "Requesting exit must not pretend that the player has already stopped.");
            Assert.That(Time.timeScale, Is.Zero);
            _navigator.Dispose();
            _root.Add(active);
            yield return Submit(active);
            CollectionAssert.AreEqual(new[] { "hook", "quit" }, calls);
        }

        /// <summary>Asserts quit Hook That Stops Its Owner Does Not Leave An Exit Callback Running using isolated fixture state.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator QuitHookThatStopsItsOwnerDoesNotLeaveAnExitCallbackRunning()
        {
            int quitCalls = 0;
            var stop = NewAction(() => _navigator.Dispose());
            var screen = NewScreen("quit", Binding("confirm", UI_BUTTON_ACTION.QUIT_APPLICATION, stop));
            _navigator.Register(screen.ToDefinition(_navigator, null, () => quitCalls++));
            _navigator.Open("quit");
            yield return null;
            yield return Submit(_navigator.CurrentView.Q<Button>("confirm"));
            Assert.That(_navigator.IsDisposed, Is.True);
            Assert.That(quitCalls, Is.Zero);
        }

        /// <summary>Creates a fixture action and subscribes its explicit game callback.</summary>
        /// <param name="callback">The test callback invoked by the authored action.</param>
        /// <returns>The tracked action asset used by the test.</returns>
        private UiAction NewAction(Action callback)
        {
            var action = ScriptableObject.CreateInstance<UiAction>();
            action.Invoked += callback;
            _assets.Add(action);
            return action;
        }

        /// <summary>Creates a fixture screen with the requested authored button actions.</summary>
        /// <param name="id">The stable identity of the screen, setting or selected authored control.</param>
        /// <param name="bindings">The authored fixture button bindings.</param>
        /// <returns>The tracked screen asset used by the test.</returns>
        private ScreenAsset NewScreen(string id, params UiButtonBinding[] bindings)
        {
            var screen = ScriptableObject.CreateInstance<ScreenAsset>();
            screen.Configure(id, null, null, bindings[0].ElementName, true, bindings);
            _assets.Add(screen);
            return screen;
        }

        /// <summary>Registers a fixture screen and rejects any unexpected Quit callback.</summary>
        /// <param name="id">The stable identity of the screen, setting or selected authored control.</param>
        /// <param name="bindings">The authored fixture button bindings.</param>
        private void Register(string id, params UiButtonBinding[] bindings)
        {
            _navigator.Register(NewScreen(id, bindings).ToDefinition(_navigator, null, () => Assert.Fail("Unexpected quit request.")));
        }

        /// <summary>Creates a button binding with an optional authored game callback.</summary>
        /// <param name="name">The name used to find or create the specific fixture item.</param>
        /// <param name="action">The expected authored button operation.</param>
        /// <param name="hook">The optional game-owned callback asset for the button.</param>
        /// <returns>The configured fixture button binding.</returns>
        private static UiButtonBinding Binding(string name, UI_BUTTON_ACTION action, UiAction hook = null)
            => new UiButtonBinding { ElementName = name, Action = action, GameAction = hook };

        /// <summary>Submits the selected button through the fixture&#x27;s keyboard interaction.</summary>
        /// <param name="button">The fixture button receiving the submit input.</param>
        /// <returns>The coroutine that lets the UI process the submitted action.</returns>
        private static IEnumerator Submit(Button button)
        {
            Assert.That(button, Is.Not.Null);
            yield return null;
            Assert.That(button.panel, Is.Not.Null, "The synthetic submit requires an attached panel.");
            button.Focus();
            yield return null;
            Assert.That(button.panel.focusController.focusedElement, Is.SameAs(button), "Submit must route through the intended focused button.");
            using (var submit = NavigationSubmitEvent.GetPooled()) button.SendEvent(submit);
        }
    }
}
