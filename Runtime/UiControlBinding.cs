// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Geurts.GameForge.UserInterface
{
    /// <summary>Native control kinds; zero preserves existing serialized buttons.</summary>
    public enum UI_CONTROL_KIND { BUTTON = 0, TOGGLE = 1, SLIDER = 2, HEADING = 3 }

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
        [ShowIf(nameof(IsButton)), Tooltip("Use shared Accent and On Accent colors for this button.")]
        public bool Primary;
        [ShowIf(nameof(IsButton)), Tooltip("Button operation. Start, Continue and Restart remain game-owned hooks.")]
        public UI_BUTTON_ACTION Action;
        [ShowIf(nameof(NeedsTarget)), Tooltip("Registered target screen id.")]
        public string TargetScreen;
        [ShowIf(nameof(IsButton)), Tooltip("Optional game action after successful navigation, by Invoke Action, or before Quit.")]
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

        private bool IsButton => Kind == UI_CONTROL_KIND.BUTTON;
        private bool IsToggle => Kind == UI_CONTROL_KIND.TOGGLE;
        private bool IsSlider => Kind == UI_CONTROL_KIND.SLIDER;
        private bool UsesToggleDefault => IsToggle && !ToggleValue;
        private bool UsesSliderDefault => IsSlider && !SliderValue;
        private bool NeedsTarget => IsButton && (Action == UI_BUTTON_ACTION.OPEN_SCREEN || Action == UI_BUTTON_ACTION.OPEN_POPUP || Action == UI_BUTTON_ACTION.REPLACE_SCREEN);
        private bool ValidMinimum(float value) => !IsSlider || UiFloatValue.IsFinite(value) && UiFloatValue.IsFinite(SliderMaximum) && value < SliderMaximum;
        private bool ValidMaximum(float value) => !IsSlider || UiFloatValue.IsFinite(value) && UiFloatValue.IsFinite(SliderMinimum) && value > SliderMinimum;
        private bool ValidDefault(float value) => !UsesSliderDefault || UiFloatValue.IsFinite(value) && value >= SliderMinimum && value <= SliderMaximum;
    }
}
