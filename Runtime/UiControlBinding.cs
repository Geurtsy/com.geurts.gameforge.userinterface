// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Geurts.GameForge.UserInterface
{
    /// <summary>Native control kinds; zero preserves existing serialized buttons.</summary>
    public enum UI_CONTROL_KIND { BUTTON = 0, TOGGLE = 1, SLIDER = 2, HEADING = 3, DROPDOWN = 4, SETTING = 5 }

    /// <summary>One ordered menu element, generated in menu-actions or bound to a named UXML control.</summary>
    [Serializable]
    public class UiControlBinding
    {
        [Tooltip("Control to generate or bind. Headings separate groups and do not accept input.")]
        public UI_CONTROL_KIND Kind;
        [Required, Tooltip("Unique control name. Matches the existing UXML element or names the generated element.")]
        public string ElementName;
        [Tooltip("Caption or section heading. Empty keeps existing UXML text; generated elements use their name.")]
        public string Caption;
        [ShowIf(nameof(IsSetting)), Tooltip("Optional definition implementing God's IForgeSettingReference. Settings is an optional package.")]
        public ScriptableObject SettingReference;
        [ShowIf(nameof(IsSetting)), Tooltip("Stable setting identity when no definition asset is assigned. Never interpreted as code or a member name.")]
        public string SettingId;
        [ShowIf(nameof(IsButton)), Tooltip("Use shared Accent and On Accent colors for this button.")]
        public bool Primary;
        [ShowIf(nameof(IsButton)), Tooltip("Button operation. Start, Continue and Restart remain game-owned hooks.")]
        public UI_BUTTON_ACTION Action;
        [ShowIf(nameof(NeedsTarget)), Tooltip("Registered target screen id.")]
        public string TargetScreen;
        [ShowIf(nameof(SupportsGameAction)), Tooltip("Optional game action after successful navigation, by Invoke Action, or before Quit. Reset Local Controls never invokes a game action.")]
        public UiAction GameAction;
        [ShowIf(nameof(IsToggle)), Tooltip("Optional shared runtime value. Connect its user-change event to game behavior; it never saves settings automatically.")]
        public UiBoolValue ToggleValue;
        [ShowIf(nameof(UsesToggleDefault)), Tooltip("Initial view-local value when no value channel is assigned.")]
        public bool ToggleDefault;
        [ShowIf(nameof(IsSlider)), Tooltip("Optional shared runtime value. External values are displayed within this slider's limits without changing the channel.")]
        public UiFloatValue SliderValue;
        [ShowIf(nameof(IsSlider)), ValidateInput(nameof(ValidMinimum), "Choose a finite minimum smaller than the maximum."), Tooltip("Finite lower limit; must be smaller than the upper limit.")]
        public float SliderMinimum;
        [ShowIf(nameof(IsSlider)), ValidateInput(nameof(ValidMaximum), "Choose a finite maximum greater than the minimum."), Tooltip("Finite upper limit; must be greater than the lower limit.")]
        public float SliderMaximum = 1;
        [ShowIf(nameof(UsesSliderDefault)), ValidateInput(nameof(ValidDefault), "Choose a finite default within the slider limits."), Tooltip("Initial view-local value when no channel is assigned. Must lie within the slider limits.")]
        public float SliderDefault;
        [ShowIf(nameof(IsSlider)), Tooltip("Show the native editable number field next to the slider.")]
        public bool SliderShowInputField = true;
        [ShowIf(nameof(IsDropdown)), ValidateInput(nameof(ValidChoices), "Add at least one nonempty choice with no duplicates."), Tooltip("Ordered nonempty, unique choices. Matching is case-sensitive; a view captures its own copy.")]
        public string[] DropdownChoices = Array.Empty<string>();
        [ShowIf(nameof(IsDropdown)), Tooltip("Optional shared string value. Unknown external values display the first choice without changing the channel.")]
        public UiStringValue DropdownValue;
        [ShowIf(nameof(UsesDropdownDefault)), ValidateInput(nameof(ValidDropdownDefault), "Choose a default included in Dropdown Choices."), Tooltip("Initial view-local choice when no channel is assigned. Must match a listed choice exactly.")]
        public string DropdownDefault;

        private bool IsButton => Kind == UI_CONTROL_KIND.BUTTON;
        private bool IsSetting => Kind == UI_CONTROL_KIND.SETTING;
        private bool SupportsGameAction => IsButton && Action != UI_BUTTON_ACTION.RESET_LOCAL_CONTROLS;
        private bool IsToggle => Kind == UI_CONTROL_KIND.TOGGLE;
        private bool IsSlider => Kind == UI_CONTROL_KIND.SLIDER;
        private bool IsDropdown => Kind == UI_CONTROL_KIND.DROPDOWN;
        private bool UsesToggleDefault => IsToggle && !ToggleValue;
        private bool UsesSliderDefault => IsSlider && !SliderValue;
        private bool UsesDropdownDefault => IsDropdown && !DropdownValue;
        private bool NeedsTarget => IsButton && (Action == UI_BUTTON_ACTION.OPEN_SCREEN || Action == UI_BUTTON_ACTION.OPEN_POPUP || Action == UI_BUTTON_ACTION.REPLACE_SCREEN);
        /// <summary>Validates an authored slider minimum against its paired maximum.</summary>
        /// <param name="value">The proposed minimum value.</param>
        /// <returns>Whether the minimum is acceptable for this control.</returns>
        private bool ValidMinimum(float value) => !IsSlider || HasValidSliderLimits(value, SliderMaximum);
        /// <summary>Validates an authored slider maximum against its paired minimum.</summary>
        /// <param name="value">The proposed maximum value.</param>
        /// <returns>Whether the maximum is acceptable for this control.</returns>
        private bool ValidMaximum(float value) => !IsSlider || HasValidSliderLimits(SliderMinimum, value);
        /// <summary>Validates a view-local slider default against the control limits.</summary>
        /// <param name="value">The proposed default value.</param>
        /// <returns>Whether this control can use the default.</returns>
        private bool ValidDefault(float value) => !UsesSliderDefault || HasValidSliderDefault(value, SliderMinimum, SliderMaximum);
        /// <summary>Validates a dropdown's authored option list when the binding uses it.</summary>
        /// <param name="values">The proposed dropdown choices.</param>
        /// <returns>Whether the choices are acceptable for this control.</returns>
        private bool ValidChoices(string[] values) => !IsDropdown || HasValidDropdownChoices(values);
        /// <summary>Validates a view-local dropdown default against the authored option list.</summary>
        /// <param name="value">The proposed default choice.</param>
        /// <returns>Whether this control can use the default.</returns>
        private bool ValidDropdownDefault(string value) => !UsesDropdownDefault || HasValidDropdownDefault(value, DropdownChoices);
        /// <summary>Pure shared choice validation; never reads session values or installs bindings.</summary>
        /// <param name="values">Caller-supplied string[] input selecting the values for this operation.</param>
        /// <returns>True when the requested condition or operation succeeds; otherwise false according to the owning operation&apos;s status.</returns>
        public static bool HasValidDropdownChoices(string[] values)
        {
            if (values == null || values.Length == 0) return false;
            var unique = new HashSet<string>(StringComparer.Ordinal);
            foreach (string value in values) if (string.IsNullOrWhiteSpace(value) || !unique.Add(value)) return false;
            return true;
        }
        /// <summary>Pure shared finite-limit admission used by runtime construction and authoring.</summary>
        /// <param name="minimum">Caller-supplied float input selecting the minimum for this operation.</param>
        /// <param name="maximum">Caller-supplied float input selecting the maximum for this operation.</param>
        /// <returns>True when the requested condition or operation succeeds; otherwise false according to the owning operation&apos;s status.</returns>
        public static bool HasValidSliderLimits(float minimum, float maximum) => UiFloatValue.IsFinite(minimum) && UiFloatValue.IsFinite(maximum) && minimum < maximum;
        /// <summary>Pure shared view-local slider default admission.</summary>
        /// <param name="value">The float value checked or used by this operation; invalid inputs follow the owner&apos;s reported failure contract.</param>
        /// <param name="minimum">Caller-supplied float input selecting the minimum for this operation.</param>
        /// <param name="maximum">Caller-supplied float input selecting the maximum for this operation.</param>
        /// <returns>True when the requested condition or operation succeeds; otherwise false according to the owning operation&apos;s status.</returns>
        public static bool HasValidSliderDefault(float value, float minimum, float maximum) => UiFloatValue.IsFinite(value) && value >= minimum && value <= maximum;
        /// <summary>Pure shared view-local dropdown default admission.</summary>
        /// <param name="value">The string value checked or used by this operation; invalid inputs follow the owner&apos;s reported failure contract.</param>
        /// <param name="choices">Caller-supplied string[] input selecting the choices for this operation.</param>
        /// <returns>True when the requested condition or operation succeeds; otherwise false according to the owning operation&apos;s status.</returns>
        public static bool HasValidDropdownDefault(string value, string[] choices) => choices != null && Array.IndexOf(choices, value) >= 0;
    }
}
