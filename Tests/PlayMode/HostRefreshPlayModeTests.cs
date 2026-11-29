// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Geurts.GameForge.God;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Geurts.GameForge.UserInterface.Tests
{
    /// <summary>Exercises effective text fonts on a runtime panel without desktop input or player launches.</summary>
    public sealed class FontAppearancePlayModeTests
    {
        private const string SampleText = "WWW iii MMM 111 Font choice";
        private GameObject _owner;
        private PanelSettings _panel;
        private UiTheme _theme;
        private UiAppearanceService _service;
        private IDisposable _attachment;
        private VisualElement _root;
        private Font _panelFont, _choiceFont, _defaultFont;
        private string _directory;

        /// <summary>Creates an owned runtime panel and a conflicting inherited font definition.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _directory = Path.Combine(Path.GetTempPath(), "ForgeUiFontTest-" + Guid.NewGuid().ToString("N"));
            _panelFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            // Test-only fonts distinguish measured glyph widths; production choices remain imported assets.
            _choiceFont = Font.CreateDynamicFontFromOSFont("Courier New", 24);
            _defaultFont = Font.CreateDynamicFontFromOSFont("Times New Roman", 24);
            Assert.That(_panelFont && _choiceFont && _defaultFont, Is.True);
            _theme = ScriptableObject.CreateInstance<UiTheme>();
            ConfigureFonts(null, null, null);
            _service = new UiAppearanceService(_theme, new BrickSettingsStore(_directory));
            _panel = ScriptableObject.CreateInstance<PanelSettings>();
            _owner = new GameObject("UI Foundations font regression panel");
            var document = _owner.AddComponent<UIDocument>();
            document.panelSettings = _panel;
            var cascade = new VisualElement();
            cascade.style.unityFontDefinition = FontDefinition.FromFont(_panelFont);
            cascade.style.fontSize = 24;
            document.rootVisualElement.Add(cascade);
            _root = new VisualElement();
            cascade.Add(_root);
            yield return null;
            Assert.That(_root.panel, Is.Not.Null, "These checks require an actual runtime panel.");
        }

        /// <summary>Releases only test-owned assets, subscriptions, panel and temporary preferences.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            _attachment?.Dispose();
            _service?.Dispose();
            foreach (UnityEngine.Object owned in new UnityEngine.Object[] { _owner, _panel, _theme, _choiceFont, _defaultFont })
                if (owned) UnityEngine.Object.Destroy(owned);
            if (!string.IsNullOrEmpty(_directory) && Directory.Exists(_directory)) Directory.Delete(_directory, true);
            yield return null;
        }

        /// <summary>Each role must replace the inherited font definition and change actual text measurement immediately.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator FontChoicesOverrideInheritedDefinitionForEveryRole()
        {
            var heading = AddText(_root, "ggf-heading");
            var body = AddText(_root, "ggf-body");
            var button = new Button { text = SampleText };
            _root.Add(button);
            _attachment = _service.Attach(_root);
            yield return null;
            var roles = new[] { UI_FONT_ROLE.HEADING, UI_FONT_ROLE.BODY, UI_FONT_ROLE.BUTTON };
            var texts = new TextElement[] { heading, body, button };
            var baselineWidths = new[] { Measure(heading), Measure(body), Measure(button) };
            for (int i = 0; i < roles.Length; i++)
            {
                Assert.That(_service.SetFontChoice(roles[i], "approved"), Is.True, _service.LastError);
                yield return null;
                AssertEffectiveFont(texts[i], _choiceFont, roles[i] + " choice");
                Assert.That(Mathf.Abs(Measure(texts[i]) - baselineWidths[i]), Is.GreaterThan(1f), roles[i] + " must change measured glyph widths, not only stored selection.");
            }
        }

        /// <summary>Native nested text inherits its semantic role even when that child already defines a font.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator FontChoicesReachNestedNativeTextAndRespectRoleBoundaries()
        {
            var headingContainer = new VisualElement(); headingContainer.AddToClassList("ggf-heading"); _root.Add(headingContainer);
            var heading = AddText(headingContainer, null);
            var bodyContainer = new VisualElement(); bodyContainer.AddToClassList("ggf-body"); _root.Add(bodyContainer);
            var dropdown = new DropdownField("Body field", new List<string> { SampleText }, 0);
            bodyContainer.Add(dropdown);
            var bodyText = dropdown.Q<TextElement>(className: "unity-base-popup-field__text");
            Assert.That(bodyText, Is.Not.Null, "Verify native control structure before testing its font.");
            bodyText.style.unityFontDefinition = FontDefinition.FromFont(_panelFont);
            var button = new Button { text = SampleText }; bodyContainer.Add(button);
            var buttonText = AddText(button, null);
            buttonText.style.unityFontDefinition = FontDefinition.FromFont(_panelFont);
            var explicitHeading = AddText(button, "ggf-heading");
            _attachment = _service.Attach(_root);
            Assert.That(_service.SetFontChoice(UI_FONT_ROLE.HEADING, "approved"), Is.True);
            Assert.That(_service.SetFontChoice(UI_FONT_ROLE.BODY, "approved"), Is.True);
            Assert.That(_service.SetFontChoice(UI_FONT_ROLE.BUTTON, "approved"), Is.True);
            yield return null;
            foreach (var text in new[] { heading, bodyText, buttonText, explicitHeading }) AssertEffectiveFont(text, _choiceFont, text.name);
            Assert.That(_service.SetFontChoice(UI_FONT_ROLE.HEADING, string.Empty), Is.True);
            yield return null;
            AssertEffectiveFont(heading, _panelFont, "Heading Default");
            AssertEffectiveFont(explicitHeading, _choiceFont, "Null nested Heading resumes the selected Button's normal inherited cascade");
            AssertEffectiveFont(buttonText, _choiceFont, "Unchanged Button selection");
            AssertEffectiveFont(bodyText, _choiceFont, "Unchanged Body selection");
        }

        /// <summary>A Body-only choice must leave null Heading and Button defaults on the panel font.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator BodyChoiceDoesNotReplaceNullHeadingOrButtonDefaults()
        {
            var heading = AddText(_root, "ggf-heading");
            var body = AddText(_root, null);
            var button = new Button { text = SampleText }; _root.Add(button);
            var nestedButton = AddText(button, null);
            _attachment = _service.Attach(_root);
            Assert.That(_service.SetFontChoice(UI_FONT_ROLE.BODY, "approved"), Is.True);
            yield return null;
            AssertEffectiveFont(body, _choiceFont, "Unclassified text uses Body");
            AssertEffectiveFont(heading, _panelFont, "Null Heading retains panel font");
            AssertEffectiveFont(button, _panelFont, "Null Button retains panel font");
            AssertEffectiveFont(nestedButton, _panelFont, "Nested null Button retains panel font");
        }

        /// <summary>Default selection and Reset restore current developer fonts, including null roles beside a non-null Body.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator DefaultAndResetRestoreCurrentDeveloperFontDefinitions()
        {
            ConfigureFonts(null, _defaultFont, null);
            var heading = AddText(_root, "ggf-heading");
            var body = AddText(_root, "ggf-body");
            var button = new Button { text = SampleText }; _root.Add(button);
            _attachment = _service.Attach(_root);
            foreach (UI_FONT_ROLE role in Enum.GetValues(typeof(UI_FONT_ROLE))) Assert.That(_service.SetFontChoice(role, "approved"), Is.True);
            yield return null;
            Assert.That(_service.SetFontChoice(UI_FONT_ROLE.BODY, string.Empty), Is.True);
            yield return null;
            AssertEffectiveFont(body, _defaultFont, "Body Default");
            AssertEffectiveFont(heading, _choiceFont, "Heading remains selected");
            Assert.That(_service.Reset(), Is.True);
            yield return null;
            AssertEffectiveFont(heading, _panelFont, "Reset null Heading");
            AssertEffectiveFont(body, _defaultFont, "Reset authored Body");
            AssertEffectiveFont(button, _panelFont, "Reset null Button");
            ConfigureFonts(_defaultFont, null, _defaultFont);
            yield return null;
            AssertEffectiveFont(heading, _defaultFont, "Updated developer Heading");
            AssertEffectiveFont(body, _panelFont, "Updated developer null Body");
            AssertEffectiveFont(button, _defaultFont, "Updated developer Button");
        }

        /// <summary>Configures the explicit heading, body and button fonts for the host refresh fixture.</summary>
        /// <param name="heading">The font assigned to the heading role.</param>
        /// <param name="body">The font assigned to the body role.</param>
        /// <param name="button">The font assigned to the button role.</param>
        private void ConfigureFonts(Font heading, Font body, Font button)
        {
            _theme.Configure("font-regression", Array.Empty<UiColorRole>(), new[]
            {
                new UiFontRole(UI_FONT_ROLE.HEADING, heading, true, new UiFontChoice("approved", "Approved", _choiceFont)),
                new UiFontRole(UI_FONT_ROLE.BODY, body, true, new UiFontChoice("approved", "Approved", _choiceFont)),
                new UiFontRole(UI_FONT_ROLE.BUTTON, button, true, new UiFontChoice("approved", "Approved", _choiceFont))
            });
        }

        /// <summary>Adds sample text under the parent with an optional authored appearance role.</summary>
        /// <param name="parent">The UI container receiving the new elements.</param>
        /// <param name="roleClass">An optional appearance role class for the sample.</param>
        /// <returns>The attached fixture label.</returns>
        private static Label AddText(VisualElement parent, string roleClass)
        {
            var text = new Label(SampleText) { name = roleClass ?? "nested-text" };
            if (roleClass != null) text.AddToClassList(roleClass);
            parent.Add(text);
            return text;
        }

        /// <summary>Checks which font the test element resolves after a host or appearance change.</summary>
        /// <param name="element">The specific element queried by the test.</param>
        /// <param name="expected">The font the fixture expects to resolve.</param>
        /// <param name="reason">The explanatory reason shown beside the affected control.</param>
        private static void AssertEffectiveFont(TextElement element, Font expected, string reason)
        {
            var definition = element.resolvedStyle.unityFontDefinition;
            var actual = definition.fontAsset ? definition.fontAsset.sourceFontFile : definition.font ? definition.font : element.resolvedStyle.unityFont;
            Assert.That(actual, Is.SameAs(expected), reason + ": resolve the definition that Unity text generation prioritizes.");
            Assert.That(Measure(element), Is.GreaterThan(0f), reason + ": text must remain measurable.");
        }

        /// <summary>Measures the fixture&#x27;s sample text width for the existing font assertions.</summary>
        /// <param name="element">The specific element queried by the test.</param>
        /// <returns>The width reported by UI Toolkit for the sample text.</returns>
        private static float Measure(TextElement element) => element.MeasureTextSize(SampleText, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x;
    }

    /// <summary>Exercises Host Refresh Play Mode behavior with isolated inputs and owned fixture cleanup.</summary>
    public sealed class HostRefreshPlayModeTests
    {
        private GameObject _owner;
        private PanelSettings _panel;
        private UserInterfaceHost _host;
        private UserInterfaceService _service;
        private UiTheme _theme;
        private MenuAsset _menu;
        private ScreenAsset _main, _details, _pause;
        private UiAction _opened, _closed, _replacementClosed;
        private int _openCalls, _closeCalls, _replacementCloseCalls;
        private GameObject _eventsOwner, _otherSelection;
        private EventSystem _previousEvents;
        private readonly List<EventSystem> _suspendedEvents = new List<EventSystem>();

        /// <summary>Creates isolated fixture inputs and captures state needed for restoration after this test.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _openCalls = _closeCalls = _replacementCloseCalls = 0;
            _previousEvents = EventSystem.current;
            // An existing fixture EventSystem can claim the panel before the late owner is created.
            // Suspend and restore those systems; Unity must create the native handler itself.
            _suspendedEvents.Clear();
            foreach (var existing in UnityEngine.Object.FindObjectsByType<EventSystem>())
                if (existing.enabled)
                {
                    _suspendedEvents.Add(existing);
                    existing.enabled = false;
                }
            _theme = ScriptableObject.CreateInstance<UiTheme>();
            _main = NewScreen("main"); _details = NewScreen("details"); _pause = NewScreen("pause");
            _opened = ScriptableObject.CreateInstance<UiAction>();
            _closed = ScriptableObject.CreateInstance<UiAction>();
            _replacementClosed = ScriptableObject.CreateInstance<UiAction>();
            _opened.Invoked += () => _openCalls++;
            _closed.Invoked += () => _closeCalls++;
            _replacementClosed.Invoked += () => _replacementCloseCalls++;
            _menu = ScriptableObject.CreateInstance<MenuAsset>();
            _menu.Configure(_theme, new[] { _main, _details, _pause }, "main");
            _menu.ConfigurePauseActions(_opened, _closed);
            _panel = ScriptableObject.CreateInstance<PanelSettings>();
            _owner = new GameObject("UI Foundations host refresh tests");
            _owner.AddComponent<UIDocument>().panelSettings = _panel;
            _host = _owner.AddComponent<UserInterfaceHost>();
            _host.enabled = false;
            _host.Configure(_menu);
            yield return null;
            // Isolate the host from the project's God registry while exercising its actual view/rebuild lifecycle.
            _service = (UserInterfaceService)Activator.CreateInstance(typeof(UserInterfaceService),
                BindingFlags.Instance | BindingFlags.NonPublic, null, new object[] { new UserInterfacePreferences() }, null);
            CallHost("Attach", _service, null);
            Assert.That(_host.Navigator, Is.Not.Null, _host.Status);
        }

        /// <summary>Restores retained fixture state and removes only resources created by this test.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_host) CallHost("Release");
            _service?.Dispose();
            if (_eventsOwner) UnityEngine.Object.Destroy(_eventsOwner);
            if (_otherSelection) UnityEngine.Object.Destroy(_otherSelection);
            foreach (UnityEngine.Object asset in new UnityEngine.Object[] { _owner, _panel, _theme, _menu, _main, _details, _pause, _opened, _closed, _replacementClosed })
                if (asset) UnityEngine.Object.Destroy(asset);
            yield return null;
            foreach (var existing in _suspendedEvents)
                if (existing) existing.enabled = true;
            _suspendedEvents.Clear();
            if (_previousEvents) EventSystem.current = _previousEvents;
        }

        /// <summary>Asserts initial Focus Connects When Native Panel Handler Appears Later using isolated fixture state.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator InitialFocusConnectsWhenNativePanelHandlerAppearsLater()
        {
            var first = new Button { name = "late-panel-first", text = "First" };
            _host.Navigator.CurrentView.Add(first);
            first.Focus();
            Assert.That(first.focusController.focusedElement, Is.SameAs(first));
            var events = CreateLateEventSystem();
            Assert.That(events.currentSelectedGameObject, Is.Null);
            yield return null;
            yield return null;
            PanelEventHandler matching = FindMatchingHandler(events);
            Assert.That(matching, Is.Not.Null, "Unity creates its native panel handler in EventSystem.Update.");
            Assert.That(events.currentSelectedGameObject, Is.Null, "Creating a handler does not replay pre-existing element focus.");
            CallHost("LateUpdate");
            Assert.That(events.currentSelectedGameObject, Is.SameAs(matching.gameObject));
            Assert.That(first.focusController.focusedElement, Is.SameAs(first));

            // A rebuild/re-enable attachment receives a fresh bounded attempt without retaining the old view.
            CallHost("Release");
            CallHost("Attach", _service, null);
            yield return null;
            CallHost("LateUpdate");
            Assert.That(events.currentSelectedGameObject, Is.SameAs(matching.gameObject));
        }

        /// <summary>Asserts deferred Panel Hookup Does Not Take Existing Selection Or Survive Release using isolated fixture state.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator DeferredPanelHookupDoesNotTakeExistingSelectionOrSurviveRelease()
        {
            var first = new Button { name = "late-panel-first", text = "First" };
            _host.Navigator.CurrentView.Add(first);
            first.Focus();
            var events = CreateLateEventSystem();
            yield return null;
            yield return null;
            Assert.That(FindMatchingHandler(events), Is.Not.Null);
            _otherSelection = new GameObject("Other UI selection");
            events.SetSelectedGameObject(_otherSelection);
            CallHost("LateUpdate");
            Assert.That(events.currentSelectedGameObject, Is.SameAs(_otherSelection));
            events.SetSelectedGameObject(null);
            CallHost("LateUpdate");
            Assert.That(events.currentSelectedGameObject, Is.Null, "A skipped hookup must not steal focus later.");
            CallHost("Release");
            CallHost("LateUpdate");
            Assert.That(events.currentSelectedGameObject, Is.Null, "Release cancels pending panel selection.");
        }

        /// <summary>Creates the delayed EventSystem used to exercise the host&#x27;s focus retry.</summary>
        /// <returns>The active fixture EventSystem.</returns>
        private EventSystem CreateLateEventSystem()
        {
            _eventsOwner = new GameObject("Late UI Foundations EventSystem", typeof(EventSystem));
            var events = _eventsOwner.GetComponent<EventSystem>();
            EventSystem.current = events;
            return events;
        }

        /// <summary>Finds the event handler belonging to this host&#x27;s runtime panel.</summary>
        /// <param name="events">The current fixture EventSystem.</param>
        /// <returns>The registered handler or null when it is unavailable.</returns>
        private PanelEventHandler FindMatchingHandler(EventSystem events)
        {
            foreach (var handler in events.GetComponentsInChildren<PanelEventHandler>())
                if (ReferenceEquals(handler.panel, _owner.GetComponent<UIDocument>().rootVisualElement.panel)) return handler;
            return null;
        }

        /// <summary>Asserts source Refresh Preserves History Pause Popup And Empty Navigation using isolated fixture state.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator SourceRefreshPreservesHistoryPausePopupAndEmptyNavigation()
        {
            Assert.That(_host.Open("details"), Is.True);
            Assert.That(_host.OpenPopup("pause"), Is.True);
            Assert.That(_host.OpenPopup("appearance"), Is.True);
            Assert.That(_openCalls, Is.EqualTo(1));
            var previous = _host.Navigator;
            _pause.ConfigurePresentation("Edited pause", "Preview without changing the current menu flow.");
            _pause.NotifyChanged();
            CallHost("LateUpdate");
            yield return null;
            Assert.That(previous.IsDisposed, Is.True);
            Assert.That(_host.Navigator.ScreenCount, Is.EqualTo(2));
            Assert.That(_host.Navigator.PopupCount, Is.EqualTo(2));
            Assert.That(_host.Navigator.CurrentId, Is.EqualTo("appearance"));
            Assert.That(_openCalls, Is.EqualTo(1));
            Assert.That(_closeCalls, Is.Zero);
            _host.Close();
            Assert.That(_host.Navigator.CurrentId, Is.EqualTo("pause"));
            Assert.That(_host.Navigator.CurrentView.Q<Label>("menu-title").text, Is.EqualTo("Edited pause"));
            Assert.That(_closeCalls, Is.Zero);
            _host.Close();
            Assert.That(_host.Navigator.CurrentId, Is.EqualTo("details"));
            Assert.That(_closeCalls, Is.EqualTo(1));
            _host.Back();
            Assert.That(_host.Navigator.CurrentId, Is.EqualTo("main"));
            _host.Navigator.Clear();
            _main.NotifyChanged();
            CallHost("LateUpdate");
            Assert.That(_host.Navigator.ScreenCount + _host.Navigator.PopupCount, Is.Zero);
            Assert.That(_openCalls, Is.EqualTo(1));
            Assert.That(_closeCalls, Is.EqualTo(1));
        }

        /// <summary>Asserts removing Paused Source Balances Its Original Close Action Once using isolated fixture state.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator RemovingPausedSourceBalancesItsOriginalCloseActionOnce()
        {
            _host.Navigator.Clear();
            _host.OpenPopup("pause");
            _host.OpenPopup("appearance");
            _menu.Configure(_theme, new[] { _main }, "main");
            _menu.ConfigurePauseActions(_opened, _replacementClosed);
            _menu.NotifyChanged();
            CallHost("LateUpdate");
            yield return null;
            Assert.That(_host.Navigator.ScreenCount, Is.Zero);
            Assert.That(_host.Navigator.PopupCount, Is.EqualTo(1));
            Assert.That(_host.Navigator.CurrentId, Is.EqualTo("appearance"));
            Assert.That(_openCalls, Is.EqualTo(1));
            Assert.That(_closeCalls, Is.EqualTo(1));
            Assert.That(_replacementCloseCalls, Is.Zero);
            _host.Close();
            _service.Dispose();
            Assert.That(_host.Navigator, Is.Null);
            Assert.That(_closeCalls, Is.EqualTo(1));
            Assert.That(_replacementCloseCalls, Is.Zero);
        }

        /// <summary>Creates the authored screen used by the host fixture.</summary>
        /// <param name="id">The stable identity of the screen, setting or selected authored control.</param>
        /// <returns>The in-memory fixture screen.</returns>
        private static ScreenAsset NewScreen(string id)
        {
            var screen = ScriptableObject.CreateInstance<ScreenAsset>();
            screen.Configure(id, null, null, null, true, Array.Empty<UiButtonBinding>());
            return screen;
        }

        /// <summary>Calls the requested private stage of the owned test host.</summary>
        /// <param name="method">The exact private fixture method name.</param>
        /// <param name="arguments">Arguments supplied to the fixture method.</param>
        private void CallHost(string method, params object[] arguments)
        {
            typeof(UserInterfaceHost).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_host, arguments);
        }
    }
}
