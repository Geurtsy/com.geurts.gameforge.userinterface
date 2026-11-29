// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Geurts.GameForge.God;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Geurts.GameForge.UserInterface.Tests
{
    /// <summary>Verifies generic dropdowns and view-local reset through attached native controls, without desktop input.</summary>
    public sealed class DropdownResetPlayModeTests
    {
        private readonly List<UnityEngine.Object> _assets = new List<UnityEngine.Object>();
        private GameObject _owner;
        private VisualElement _root;
        private ScreenNavigator _navigator;
        private UiAppearanceService _appearance;

        /// <summary>Creates an owned runtime panel and navigator without opening an Editor window.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            var panel = Asset<PanelSettings>();
            _owner = new GameObject("Dropdown reset runtime panel");
            _owner.AddComponent<UIDocument>().panelSettings = panel;
            yield return null;
            _root = _owner.GetComponent<UIDocument>().rootVisualElement;
            _root.style.width = 800; _root.style.height = 600;
            _navigator = new ScreenNavigator(_root);
        }

        /// <summary>Releases the owned view callbacks, theme service and Unity objects.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            _navigator.Dispose(); _appearance?.Dispose(); _appearance = null;
            UnityEngine.Object.Destroy(_owner);
            foreach (var item in _assets) if (item) UnityEngine.Object.Destroy(item);
            _assets.Clear(); yield return null;
        }

        /// <summary>Reordering changes real generated children while dropdowns remain focusable.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator ReorderedChildrenAndDropdownFocusFollowAuthoredConfiguration()
        {
            var dropdown = Dropdown(); var heading = Heading(); var toggle = Toggle();
            var screen = Register("settings", new[] { heading, dropdown, toggle, Reset() }, "quality");
            _navigator.Open("settings"); yield return null; yield return null;
            Assert.That(Names(), Is.EqualTo(new[] { "section", "quality", "toggle", "reset" }));
            var control = _navigator.CurrentView.Q<DropdownField>("quality"); control.Focus(); yield return null;
            Assert.That(control.focusController.focusedElement, Is.SameAs(control));
            Assert.That(_navigator.CurrentView.Q<Label>("section").focusable, Is.False);
            _navigator.Close();
            screen.ConfigureControls("settings", null, null, "quality", true, new[] { toggle, heading, dropdown, Reset() });
            _navigator.Open("settings"); yield return null;
            Assert.That(Names(), Is.EqualTo(new[] { "toggle", "section", "quality", "reset" }));
        }

        /// <summary>Reset remains silent and view-local after detach and source-authoring changes.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator ResetUsesCapturedLocalDefaultsAndLeavesOtherViewsChannelsAndHooksUntouched()
        {
            var boolean = Asset<UiBoolValue>(); boolean.ConfigureDefault(true);
            var number = Asset<UiFloatValue>(); number.ConfigureDefault(.5f);
            var text = Asset<UiStringValue>(); text.ConfigureDefault("High");
            var toggle = Toggle(); var slider = Slider(); var dropdown = Dropdown();
            var action = Asset<UiAction>(); int hooks = 0; action.Invoked += () => hooks++;
            var reset = Reset(); reset.GameAction = action;
            var controls = new[] { toggle, slider, dropdown,
                new UiControlBinding { Kind = UI_CONTROL_KIND.TOGGLE, ElementName = "shared-toggle", ToggleValue = boolean },
                new UiControlBinding { Kind = UI_CONTROL_KIND.SLIDER, ElementName = "shared-slider", SliderValue = number },
                new UiControlBinding { Kind = UI_CONTROL_KIND.DROPDOWN, ElementName = "shared-dropdown", DropdownChoices = new[] { "High", "Low" }, DropdownValue = text }, reset };
            Register("first", controls); Register("second", controls);
            _navigator.Open("first"); yield return null;
            var first = _navigator.CurrentView; SetLocal(first, false, .2f, "Low");
            _navigator.OpenPopup("second"); yield return null;
            var second = _navigator.CurrentView; SetLocal(second, false, .3f, "Low");
            boolean.SetValue(false); number.SetValue(.8f); text.SetValue("Low");
            toggle.ToggleDefault = false; slider.SliderDefault = .9f; slider.SliderMaximum = 10;
            dropdown.DropdownDefault = "Low"; dropdown.DropdownChoices[0] = "Changed";
            var parent = second.parent; second.RemoveFromHierarchy(); yield return null; parent.Add(second); yield return null;
            int changed = 0, users = 0;
            second.RegisterCallback<ChangeEvent<bool>>(_ => changed++);
            second.RegisterCallback<ChangeEvent<float>>(_ => changed++);
            second.RegisterCallback<ChangeEvent<string>>(_ => changed++);
            boolean.UserChanged += _ => users++; number.UserChanged += _ => users++; text.UserChanged += _ => users++;
            yield return Submit(second.Q<Button>("reset"));
            AssertLocal(second, true, .5f, "High"); AssertLocal(first, false, .2f, "Low");
            Assert.That(second.Q<DropdownField>("quality").choices, Is.EqualTo(new[] { "High", "Low" }));
            Assert.That(second.Q<Slider>("amount").highValue, Is.EqualTo(1));
            Assert.That(boolean.Value, Is.False); Assert.That(number.Value, Is.EqualTo(.8f)); Assert.That(text.Value, Is.EqualTo("Low"));
            Assert.That(changed, Is.Zero); Assert.That(users, Is.Zero); Assert.That(hooks, Is.Zero);
        }

        /// <summary>Dropdowns share valid user values while invalid external hydration never mutates the channel.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator SharedDropdownHydrationAndUserChangesSynchronizeOnceWithoutChangingUnknownValues()
        {
            var value = Asset<UiStringValue>(); value.ConfigureDefault("High");
            var binding = Dropdown(); binding.DropdownValue = value;
            Register("first", new[] { binding }); Register("second", new[] { binding });
            _navigator.Open("first"); var first = _navigator.CurrentView.Q<DropdownField>("quality");
            _navigator.OpenPopup("second"); yield return null;
            var second = _navigator.CurrentView.Q<DropdownField>("quality");
            int users = 0; value.UserChanged += _ => users++;
            value.SetValue("Unavailable");
            Assert.That(value.Value, Is.EqualTo("Unavailable")); Assert.That(first.text, Is.EqualTo("High")); Assert.That(second.text, Is.EqualTo("High"));
            Assert.That(second.value, Is.EqualTo("Unavailable")); Assert.That(second.index, Is.EqualTo(-1));
            Assert.That(users, Is.Zero);
            // Selecting the first displayed choice must reconcile an unknown raw channel value as one user change.
            second.index = 0;
            Assert.That(value.Value, Is.EqualTo("High")); Assert.That(first.value, Is.EqualTo("High")); Assert.That(users, Is.EqualTo(1));
            second.value = "Low";
            Assert.That(value.Value, Is.EqualTo("Low")); Assert.That(first.value, Is.EqualTo("Low")); Assert.That(users, Is.EqualTo(2));
            second.value = "Low"; Assert.That(users, Is.EqualTo(2));
            // Even a synthetic invalid choice cannot escape the captured list into the game channel.
            second.value = "Invalid"; Assert.That(value.Value, Is.EqualTo("Low")); Assert.That(users, Is.EqualTo(2));
            value.ResetValue(); Assert.That(first.value, Is.EqualTo("High")); Assert.That(second.value, Is.EqualTo("High")); Assert.That(users, Is.EqualTo(2));
        }

        /// <summary>Reattaching a released tree cannot revive either control bindings or Reset.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator ReleasedViewCannotSubmitDropdownChangesOrResetWhenReattached()
        {
            var value = Asset<UiStringValue>(); value.ConfigureDefault("High");
            var binding = Dropdown(); binding.DropdownValue = value;
            Register("settings", new[] { Toggle(), binding, Reset() });
            _navigator.Open("settings"); yield return null;
            var retired = _navigator.CurrentView; var dropdown = retired.Q<DropdownField>("quality");
            Assert.That(dropdown.formatSelectedValueCallback, Is.Not.Null);
            _navigator.Close(); _root.Add(retired); yield return null;
            Assert.That(dropdown.formatSelectedValueCallback, Is.Null, "The view releases only its owned fallback formatter.");
            retired.Q<Toggle>("toggle").value = false; dropdown.value = "Low";
            Assert.That(value.Value, Is.EqualTo("High"));
            value.SetValue("Low"); value.SetValue("High"); Assert.That(dropdown.value, Is.EqualTo("Low"));
            yield return Submit(retired.Q<Button>("reset")); Assert.That(retired.Q<Toggle>("toggle").value, Is.False);
        }

        /// <summary>Theme changes reach native text without replacing the view's values or focus.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator SharedThemeRefreshUpdatesTextRolesWithoutChangingLocalValuesOrFocus()
        {
            var headingFont = Font.CreateDynamicFontFromOSFont("Courier New", 20); _assets.Add(headingFont);
            var bodyFont = Font.CreateDynamicFontFromOSFont("Times New Roman", 20); _assets.Add(bodyFont);
            Assert.That(headingFont, Is.Not.Null); Assert.That(bodyFont, Is.Not.Null);
            var theme = Asset<UiTheme>();
            theme.Configure("dropdown-fonts", new[] { new UiColorRole(UI_COLOR_ROLE.TEXT, Color.white) },
                new[] { new UiFontRole(UI_FONT_ROLE.HEADING, headingFont), new UiFontRole(UI_FONT_ROLE.BODY, bodyFont), new UiFontRole(UI_FONT_ROLE.BUTTON, headingFont) });
            _appearance = new UiAppearanceService(theme, new BrickSettingsStore(Path.Combine(Path.GetTempPath(), "DropdownTheme-" + Guid.NewGuid().ToString("N"))));
            Register("settings", new[] { Heading(), Toggle(), Slider(), Dropdown(), Reset() });
            _navigator.Open("settings"); yield return null; yield return null;
            var view = _navigator.CurrentView; SetLocal(view, false, .2f, "Low");
            var dropdown = view.Q<DropdownField>("quality"); dropdown.Focus(); yield return null;
            AssertFont(view.Q<Label>("section"), headingFont);
            var dropdownText = dropdown.Q<TextElement>(className: "unity-base-popup-field__text");
            Assert.That(dropdownText, Is.Not.Null);
            AssertFont(dropdownText, bodyFont); AssertFont(view.Q<Button>("reset"), headingFont);
            theme.Configure("dropdown-fonts", new[] { new UiColorRole(UI_COLOR_ROLE.TEXT, Color.cyan) },
                new[] { new UiFontRole(UI_FONT_ROLE.HEADING, bodyFont), new UiFontRole(UI_FONT_ROLE.BODY, headingFont), new UiFontRole(UI_FONT_ROLE.BUTTON, bodyFont) });
            yield return null; yield return null;
            AssertFont(view.Q<Label>("section"), bodyFont);
            AssertFont(dropdownText, headingFont); AssertFont(view.Q<Button>("reset"), bodyFont);
            AssertLocal(view, false, .2f, "Low"); Assert.That(dropdown.focusController.focusedElement, Is.SameAs(dropdown));
        }

        /// <summary>Registers a fixture screen with authored controls and an optional focus target.</summary>
        /// <param name="id">The stable identity of the screen, setting or selected authored control.</param>
        /// <param name="controls">The authored controls assigned to the fixture screen.</param>
        /// <param name="focus">The optional name of the screen control that receives initial focus.</param>
        /// <returns>The registered fixture screen asset.</returns>
        private ScreenAsset Register(string id, UiControlBinding[] controls, string focus = null)
        {
            var screen = Asset<ScreenAsset>(); screen.ConfigureControls(id, null, null, focus, true, controls);
            _navigator.Register(screen.ToDefinition(_navigator, _appearance)); return screen;
        }
        /// <summary>Creates a typed source that the fixture will release after the test.</summary>
        /// <typeparam name="T">The fixture object or callback value type selected by the test.</typeparam>
        /// <returns>The new in-memory fixture asset.</returns>
        private T Asset<T>() where T : ScriptableObject { var value = ScriptableObject.CreateInstance<T>(); _assets.Add(value); return value; }
        /// <summary>Reads the authored names on the current menu&#x27;s control rows.</summary>
        /// <returns>The visible control names in tree order.</returns>
        private string[] Names() => _navigator.CurrentView.Q("menu-actions").Children().Select(item => item.name).ToArray();
        /// <summary>Defines the heading used to verify the control order.</summary>
        /// <returns>The display heading control binding.</returns>
        private static UiControlBinding Heading() => new UiControlBinding { Kind = UI_CONTROL_KIND.HEADING, ElementName = "section", Caption = "Display" };
        /// <summary>Defines the toggle and its expected starting value.</summary>
        /// <returns>The fixture toggle binding.</returns>
        private static UiControlBinding Toggle() => new UiControlBinding { Kind = UI_CONTROL_KIND.TOGGLE, ElementName = "toggle", Caption = "Enabled", ToggleDefault = true };
        /// <summary>Defines the amount slider and its expected starting value.</summary>
        /// <returns>The fixture slider binding.</returns>
        private static UiControlBinding Slider() => new UiControlBinding { Kind = UI_CONTROL_KIND.SLIDER, ElementName = "amount", Caption = "Amount", SliderDefault = .5f };
        /// <summary>Defines the quality dropdown and its approved choices.</summary>
        /// <returns>The fixture dropdown binding.</returns>
        private static UiControlBinding Dropdown() => new UiControlBinding { Kind = UI_CONTROL_KIND.DROPDOWN, ElementName = "quality", Caption = "Quality", DropdownChoices = new[] { "High", "Low" }, DropdownDefault = "High" };
        /// <summary>Defines the explicit local-only reset action.</summary>
        /// <returns>The fixture reset button binding.</returns>
        private static UiControlBinding Reset() => new UiControlBinding { Kind = UI_CONTROL_KIND.BUTTON, ElementName = "reset", Caption = "Reset", Action = UI_BUTTON_ACTION.RESET_LOCAL_CONTROLS };
        /// <summary>Changes each local control without applying external settings.</summary>
        /// <param name="view">The current test view containing the control bindings.</param>
        /// <param name="toggle">The fixture boolean control value.</param>
        /// <param name="amount">The expected fixture slider value.</param>
        /// <param name="quality">The fixture dropdown selection.</param>
        private static void SetLocal(VisualElement view, bool toggle, float amount, string quality)
        { view.Q<Toggle>("toggle").value = toggle; view.Q<Slider>("amount").value = amount; view.Q<DropdownField>("quality").value = quality; }
        /// <summary>Checks the current local toggle, amount and quality values.</summary>
        /// <param name="view">The current test view containing the control bindings.</param>
        /// <param name="toggle">The fixture boolean control value.</param>
        /// <param name="amount">The expected fixture slider value.</param>
        /// <param name="quality">The fixture dropdown selection.</param>
        private static void AssertLocal(VisualElement view, bool toggle, float amount, string quality)
        { Assert.That(view.Q<Toggle>("toggle").value, Is.EqualTo(toggle)); Assert.That(view.Q<Slider>("amount").value, Is.EqualTo(amount)); Assert.That(view.Q<DropdownField>("quality").value, Is.EqualTo(quality)); }
        /// <summary>Focuses and submits a button through the fixture&#x27;s keyboard path.</summary>
        /// <param name="button">The fixture button receiving the submit input.</param>
        /// <returns>The coroutine waiting for focus and submission.</returns>
        private static IEnumerator Submit(Button button)
        {
            button.Focus(); yield return null;
            Assert.That(button.focusController.focusedElement, Is.SameAs(button));
            using (var evt = NavigationSubmitEvent.GetPooled()) button.SendEvent(evt);
        }
        /// <summary>Checks the effective font definition on the supplied test element.</summary>
        /// <param name="element">The specific element queried by the test.</param>
        /// <param name="expected">The font the fixture expects to resolve.</param>
        private static void AssertFont(TextElement element, Font expected)
        {
            var definition = element.resolvedStyle.unityFontDefinition;
            var actual = definition.fontAsset ? definition.fontAsset.sourceFontFile : definition.font ? definition.font : element.resolvedStyle.unityFont;
            Assert.That(actual, Is.SameAs(expected), element.name);
        }
    }
}
