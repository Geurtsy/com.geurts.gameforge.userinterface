// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Geurts.GameForge.UserInterface.Editor
{
    /// <summary>Creates an editable Settings demo without converting existing menus or choosing game settings behavior.</summary>
    public static class SettingsTemplateUtility
    {
        /// <summary>Creates a new Settings Screen asset whose ordered controls own only per-view demo values.</summary>
        /// <param name="assetPath">Unused .asset path in an existing project-owned folder below Assets/_Project/UI.</param>
        /// <returns>The new screen. Existing menus, screens and UXML files remain unchanged.</returns>
        public static ScreenAsset Create(string assetPath)
        {
            using (var draft = Prepare(assetPath)) return (ScreenAsset)draft.CreateAssets();
        }

        /// <summary>Prepares an editable ordered Settings Screen without writing a file. Dispose cancels.</summary>
        /// <param name="assetPath">Proposed unused path in an existing project UI folder.</param>
        /// <returns>The owned draft for editing and explicit CreateAssets.</returns>
        public static UiCreationDraft Prepare(string assetPath)
        {
            string parent = ValidatePath(assetPath);
            var draft = new UiCreationDraft();
            draft.Primary = draft.Add(NewScreen(), assetPath);
            draft.Configure(() => AssetDatabase.IsValidFolder(parent) ? null : "The destination folder is missing. Restore it before creation.");
            return draft;
        }

        /// <summary>Checks whether the ordered Settings template can be prepared at the requested location.</summary>
        /// <param name="assetPath">The requested project-relative asset file path.</param>
        /// <param name="reason">Receives the actionable admission error, or null when accepted.</param>
        /// <returns>True if the request passes authoring admission.</returns>
        internal static bool CanPrepare(string assetPath, out string reason)
        {
            try { ValidatePath(assetPath); reason = null; return true; }
            catch (Exception error) { reason = error.Message; return false; }
        }

        /// <summary>Checks Editor state, folder ownership and destination occupancy for a Settings template.</summary>
        /// <param name="assetPath">The requested project-relative asset file path.</param>
        /// <returns>The validated project-relative asset path.</returns>
        private static string ValidatePath(string assetPath)
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
                throw new InvalidOperationException("Wait for Unity to finish compiling or importing, then prepare the Settings screen.");
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Create an ordered Settings screen in Edit Mode; its source can then be edited during Play.");
            if (string.IsNullOrWhiteSpace(assetPath) || !assetPath.StartsWith("Assets/_Project/UI/", StringComparison.Ordinal) ||
                assetPath.Contains("..") || assetPath.Contains("\\") || !assetPath.EndsWith(".asset", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Choose a new .asset path below Assets/_Project/UI.", nameof(assetPath));
            string parent = assetPath.Substring(0, assetPath.LastIndexOf('/'));
            if (!AssetDatabase.IsValidFolder(parent))
                throw new IOException("Choose an existing UI folder, or create editable menu templates first.");
            string full = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            string boundary = Path.GetFullPath(Path.Combine(Application.dataPath, "_Project", "UI")) + Path.DirectorySeparatorChar;
            if (!full.StartsWith(boundary, StringComparison.OrdinalIgnoreCase) || File.Exists(full) || Directory.Exists(full) || File.Exists(full + ".meta"))
                throw new IOException("Settings destination must be a new asset inside Assets/_Project/UI. Existing assets are never replaced.");
            for (var current = new DirectoryInfo(Path.GetDirectoryName(full)); current != null; current = current.Parent)
                if (current.Exists && (current.Attributes & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("Linked Settings destinations are unsupported.");

            MenuThemeUtility.CheckDestination(assetPath);
            return parent;
        }

        /// <summary>Builds the ordered Settings demo screen as an unsaved instance.</summary>
        /// <returns>The configured Settings screen draft.</returns>
        internal static ScreenAsset NewScreen()
        {
            var screen = ScriptableObject.CreateInstance<ScreenAsset>();
            screen.ConfigureControls("settings", null, null, "demo-master-volume", true, new[]
            {
                new UiControlBinding { Kind = UI_CONTROL_KIND.HEADING, ElementName = "audio-heading", Caption = "Audio" },
                new UiControlBinding { Kind = UI_CONTROL_KIND.SLIDER, ElementName = "demo-master-volume", Caption = "Master volume", SliderMinimum = 0, SliderMaximum = 100, SliderDefault = 80, SliderShowInputField = true },
                new UiControlBinding { Kind = UI_CONTROL_KIND.SLIDER, ElementName = "demo-music-volume", Caption = "Music volume", SliderMinimum = 0, SliderMaximum = 100, SliderDefault = 60, SliderShowInputField = true },
                new UiControlBinding { Kind = UI_CONTROL_KIND.HEADING, ElementName = "display-heading", Caption = "Display" },
                new UiControlBinding { Kind = UI_CONTROL_KIND.TOGGLE, ElementName = "demo-fullscreen", Caption = "Fullscreen", ToggleDefault = true },
                new UiControlBinding { Kind = UI_CONTROL_KIND.DROPDOWN, ElementName = "demo-quality", Caption = "Quality", DropdownChoices = new[] { "Low", "Medium", "High" }, DropdownDefault = "High" },
                new UiControlBinding { ElementName = "demo-reset", Caption = "Reset Demo", Action = UI_BUTTON_ACTION.RESET_LOCAL_CONTROLS },
                new UiControlBinding { ElementName = "back", Caption = "Back", Primary = true, Action = UI_BUTTON_ACTION.BACK }
            });
            screen.ConfigurePresentation("Settings demo", "Demo only: audio and display values belong to this open view. No real settings or saved preferences change.", 580);
            return screen;
        }
    }
}
