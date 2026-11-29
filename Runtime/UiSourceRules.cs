// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using Geurts.GameForge.God;

namespace Geurts.GameForge.UserInterface
{
    /// <summary>Read-only source predicates. Never constructs a view, reads a session channel, invokes callbacks or changes authored data.</summary>
    public static class UiSourceRules
    {
        /// <summary>A structured, owner-scoped UI authoring diagnosis associated with its exact inspected target.</summary>
        public sealed class Finding
        {
            public string Section { get; }
            public string Field { get; }
            public string Message { get; }
            /// <summary>Captures the exact authoring field and message for a source rule failure.</summary>
            /// <param name="section">The Inspector section identifying the issue.</param>
            /// <param name="field">The affected authoring field.</param>
            /// <param name="message">The diagnostic shown to the developer.</param>
            public Finding(string section, string field, string message) { Section = section; Field = field; Message = message; }
        }

        /// <summary>Collects actual menu/draft source admission failures without opening navigation or appearance.</summary>
        /// <param name="menu">Caller-supplied MenuAsset input selecting the menu for this operation.</param>
        /// <returns>The IReadOnlyList&lt;Finding&gt; result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static IReadOnlyList<Finding> Menu(MenuAsset menu)
        {
            if (!menu) throw new ArgumentNullException(nameof(menu));
            var findings = new List<Finding>();
            if (!menu.Theme) findings.Add(new Finding("Shared appearance", "Theme", "Select a Theme."));
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var screen in menu.Screens)
                if (!screen || string.IsNullOrWhiteSpace(screen.Id) || screen.Id == "appearance" || !ids.Add(screen.Id))
                    findings.Add(new Finding("Screens", "Screens", "Screens must have unique, non-reserved ids and no empty entries."));
            if (!string.IsNullOrEmpty(menu.InitialScreenId) && !ids.Contains(menu.InitialScreenId)) findings.Add(new Finding("Screens", "Initial Screen Id", "Initial Screen Id must match a screen in this Menu."));
            if (!string.IsNullOrEmpty(menu.PauseScreenId) && !ids.Contains(menu.PauseScreenId)) findings.Add(new Finding("Pause entry", "Pause Screen Id", "Pause Screen Id must match a screen in this Menu or be empty."));
            return findings;
        }

        /// <summary>Collects source-only control failures. UXML element compatibility and live navigation require explicit native operation checks.</summary>
        /// <param name="screen">Caller-supplied ScreenAsset input selecting the screen for this operation.</param>
        /// <returns>The IReadOnlyList&lt;Finding&gt; result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static IReadOnlyList<Finding> Screen(ScreenAsset screen)
        {
            if (!screen) throw new ArgumentNullException(nameof(screen));
            var findings = new List<Finding>();
            if (string.IsNullOrWhiteSpace(screen.Id) || screen.Id == "appearance") findings.Add(new Finding("Identity", "Id", "Enter a non-reserved screen id."));
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var binding in screen.Controls)
            {
                if (binding == null || string.IsNullOrWhiteSpace(binding.ElementName)) { findings.Add(new Finding("Controls", "Element name", "Each control binding needs an element name.")); continue; }
                string name = binding.ElementName;
                if (!names.Add(name)) findings.Add(new Finding("Controls", name, "Duplicate control binding: " + name));
                switch (binding.Kind)
                {
                    case UI_CONTROL_KIND.SLIDER:
                        if (binding.SliderValue && !UiFloatValue.IsFinite(binding.SliderValue.DefaultValue)) findings.Add(new Finding("Controls", name, "UI float values must be finite. Correct the assigned channel's authored default."));
                        if (!UiControlBinding.HasValidSliderLimits(binding.SliderMinimum, binding.SliderMaximum)) findings.Add(new Finding("Controls", name, "Slider " + name + " requires finite limits with minimum smaller than maximum."));
                        if (!binding.SliderValue && !UiControlBinding.HasValidSliderDefault(binding.SliderDefault, binding.SliderMinimum, binding.SliderMaximum)) findings.Add(new Finding("Controls", name, "Slider " + name + " requires a finite default within its limits."));
                        break;
                    case UI_CONTROL_KIND.DROPDOWN:
                        if (!UiControlBinding.HasValidDropdownChoices(binding.DropdownChoices)) findings.Add(new Finding("Controls", name, "Dropdown " + name + " requires nonempty, unique choices."));
                        if (!binding.DropdownValue && !UiControlBinding.HasValidDropdownDefault(binding.DropdownDefault, binding.DropdownChoices)) findings.Add(new Finding("Controls", name, "Dropdown " + name + " requires a default included in its choices."));
                        break;
                    case UI_CONTROL_KIND.SETTING:
                        var reference = binding.SettingReference as IForgeSettingReference;
                        if (binding.SettingReference != null && reference == null) findings.Add(new Finding("Controls", name, "Setting Reference must implement IForgeSettingReference."));
                        else if (!ForgeSettingDescriptor.ValidId(reference?.Id ?? binding.SettingId)) findings.Add(new Finding("Controls", name, "Assign an owner-qualified setting identity for " + name));
                        break;
                    case UI_CONTROL_KIND.BUTTON: case UI_CONTROL_KIND.TOGGLE: case UI_CONTROL_KIND.HEADING: break;
                    default: findings.Add(new Finding("Controls", name, "Unknown control kind for " + name + ".")); break;
                }
            }
            return findings;
        }

        /// <summary>Retains existing preference normalization without modifying the inspected input.</summary>
        /// <param name="value">The int value checked or used by this operation; invalid inputs follow the owner&apos;s reported failure contract.</param>
        /// <returns>The int result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static int NormalizeMaximumDepth(int value) => UnityEngine.Mathf.Clamp(value, 1, 128);
    }
}
