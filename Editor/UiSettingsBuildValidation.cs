// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Linq;
using Geurts.GameForge.God;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace Geurts.GameForge.UserInterface.Editor
{
    /// <summary>Optional UI-side validation of neutral setting references, renderer inclusion and legacy callback bypasses.</summary>
    public sealed class UiSettingsBuildValidation : IPreprocessBuildWithReport
    {
        public int callbackOrder => 1;
        /// <summary>Stops a build with actionable reference or renderer errors, without loading scene objects.</summary>
        /// <param name="report">Unity build report for the candidate player.</param>
        public void OnPreprocessBuild(BuildReport report)
        { var errors = Validate(); if (errors.Length > 0) throw new BuildFailedException(string.Join("\n", errors)); }
        /// <summary>Checks authored references without creating controls, registering callbacks or mutating assets.</summary>
        /// <returns>An actionable reason or conflict, or null when the candidate is supported.</returns>
        public static string[] Validate()
        {
            var errors = new List<string>(); var definitions = new Dictionary<string, ForgeSettingDescriptor>(StringComparer.Ordinal);
            var codecs = new HashSet<string>(StringComparer.Ordinal);
            foreach (string guid in AssetDatabase.FindAssets("t:UiSettingsRenderer", new[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid); var renderer = AssetDatabase.LoadAssetAtPath<UiSettingsRenderer>(path);
                if (path.Contains("/Resources/")) { if (!codecs.Add(renderer.Codec)) errors.Add(path + ": duplicate structured renderer codec."); }
            }
            foreach (string guid in AssetDatabase.FindAssets("t:ScriptableObject", new[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetDatabase.LoadMainAssetAtPath(path) is IForgeSettingReference reference)) continue;
                try
                {
                    var metadata = reference.Describe(); definitions[metadata.Id] = metadata;
                    if (metadata.Exposed && metadata.Default.Type == FORGE_SETTING_TYPE.STRUCTURED && !UiSettingsStructuredViews.Supports(metadata.Default.Codec) && !codecs.Contains(metadata.Default.Codec)) errors.Add(path + ": missing included UI renderer for " + metadata.Default.Codec);
                }
                catch (Exception error) { errors.Add(path + ": " + error.Message); }
            }
            foreach (string guid in AssetDatabase.FindAssets("t:ScreenAsset", new[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid); var screen = AssetDatabase.LoadAssetAtPath<ScreenAsset>(path);
                foreach (var binding in screen.Controls.Where(binding => binding != null && binding.Kind == UI_CONTROL_KIND.SETTING))
                {
                    var reference = binding.SettingReference as IForgeSettingReference; string id = reference?.Id ?? binding.SettingId;
                    if (binding.SettingReference != null && reference == null) errors.Add(path + ": " + binding.ElementName + " has an invalid setting reference.");
                    if (!ForgeSettingDescriptor.ValidId(id)) errors.Add(path + ": " + binding.ElementName + " needs a stable setting identity.");
                    if (binding.ToggleValue || binding.SliderValue || binding.DropdownValue || binding.GameAction) errors.Add(path + ": " + binding.ElementName + " must remove legacy direct value/action channels; Settings rows stage through the shared service.");
                    if (reference != null && !definitions.ContainsKey(id)) errors.Add(path + ": referenced setting is not a project-owned validated definition.");
                }
            }
            return errors.ToArray();
        }
    }
}
