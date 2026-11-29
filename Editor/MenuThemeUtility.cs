// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Geurts.GameForge.UserInterface.Editor
{
    /// <summary>Explicit, create-only authoring of named menus and shared themes in their project UI folders.</summary>
    public static class MenuThemeUtility
    {
        public const string MenuFolder = "Assets/_Project/UI";
        public const string ThemeFolder = MenuFolder + "/Themes";

        /// <summary>Previews the exact unused Theme destination without creating folders or assets.</summary>
        /// <param name="name">File name without an extension; spaces are supported.</param>
        /// <param name="path">The destination when the request is valid.</param>
        /// <param name="reason">An actionable explanation when unavailable.</param>
        /// <returns>Whether a Theme can currently be created.</returns>
        public static bool CanCreateTheme(string name, out string path, out string reason)
            => CanCreateAt(name, ThemeFolder, out path, out reason);

        /// <summary>Previews a new Menu using a saved Theme. Neither the Theme nor other assets are changed.</summary>
        /// <param name="name">File name without an extension; spaces are supported.</param>
        /// <param name="theme">An existing saved Theme to reference.</param>
        /// <param name="path">The destination when the request is valid.</param>
        /// <param name="reason">An actionable explanation when unavailable.</param>
        /// <returns>Whether a Menu can currently be created.</returns>
        public static bool CanCreateMenu(string name, UiTheme theme, out string path, out string reason)
        {
            if (!CanCreateAt(name, MenuFolder, out path, out reason)) return false;
            if (!theme || !EditorUtility.IsPersistent(theme) || !AssetDatabase.Contains(theme))
                reason = "Choose a saved Theme asset, or create one above first.";
            return reason == null;
        }

        /// <summary>Creates a named Theme with default semantic roles and a fresh player-preference identity.</summary>
        /// <param name="name">File name without an extension; existing names are rejected.</param>
        /// <returns>The saved Theme, ready for its existing authoring Inspector.</returns>
        public static UiTheme CreateTheme(string name)
        {
            using (var draft = PrepareTheme(name)) return (UiTheme)draft.CreateAssets();
        }

        /// <summary>Creates a named Menu linked to the selected Theme, with no screens or initial/pause targets.</summary>
        /// <param name="name">File name without an extension; existing names are rejected.</param>
        /// <param name="theme">Saved Theme to reference without changing or saving its contents.</param>
        /// <returns>The saved Menu, ready to receive screens.</returns>
        public static MenuAsset CreateMenu(string name, UiTheme theme)
        {
            using (var draft = PrepareMenu(name, theme)) return (MenuAsset)draft.CreateAssets();
        }

        /// <summary>Prepares an editable Theme in memory. Dispose cancels; CreateAssets saves the edited draft.</summary>
        /// <param name="name">Proposed filename without extension.</param>
        /// <returns>The owned draft; no project files or folders are created.</returns>
        public static UiCreationDraft PrepareTheme(string name)
        {
            if (!CanCreateTheme(name, out string path, out string reason)) throw new InvalidOperationException(reason);
            var draft = new UiCreationDraft();
            draft.Primary = draft.Add(ScriptableObject.CreateInstance<UiTheme>(), path);
            return draft;
        }

        /// <summary>Prepares an editable empty Menu without changing its saved Theme or writing files.</summary>
        /// <param name="name">Proposed filename without extension.</param>
        /// <param name="theme">Saved Theme to reference.</param>
        /// <returns>The owned draft; edit its Primary asset before CreateAssets.</returns>
        public static UiCreationDraft PrepareMenu(string name, UiTheme theme)
        {
            if (!CanCreateMenu(name, theme, out string path, out string reason)) throw new InvalidOperationException(reason);
            var draft = new UiCreationDraft();
            var menu = draft.Add(ScriptableObject.CreateInstance<MenuAsset>(), path);
            menu.Configure(theme, Array.Empty<ScreenAsset>(), string.Empty, string.Empty);
            draft.Primary = menu;
            return draft;
        }

        /// <summary>Checks Editor state, naming and destination admission for a new data asset.</summary>
        /// <param name="name">The name used to find or create the specific fixture item.</param>
        /// <param name="folder">The project-relative destination folder.</param>
        /// <param name="path">Receives the proposed project-relative asset path.</param>
        /// <param name="reason">Receives the actionable admission error, or null when accepted.</param>
        /// <returns>True if the proposed asset can be drafted.</returns>
        internal static bool CanCreateAt(string name, string folder, out string path, out string reason)
        {
            path = null;
            reason = null;
            if (EditorApplication.isPlayingOrWillChangePlaymode) reason = "Stop Play Mode to create assets. Existing source assets remain editable during Play.";
            else if (EditorApplication.isCompiling || EditorApplication.isUpdating) reason = "Wait for Unity to finish compiling or importing, then try again.";
            else if (string.IsNullOrWhiteSpace(name)) reason = "Enter a name without a file extension.";
            else if (name != name.Trim() || name.Length > 80) reason = "Use 1–80 characters with no leading or trailing spaces.";
            else if (name.IndexOfAny(new[] { '<', '>', ':', '\"', '/', '\\', '|', '?', '*', '.' }) >= 0)
                reason = "Use a file name without dots, slashes or other filename punctuation.";
            else
            {
                foreach (char character in name)
                    if (char.IsControl(character)) { reason = "Control characters are not allowed in names."; break; }
                string upper = name.ToUpperInvariant();
                if (upper == "CON" || upper == "PRN" || upper == "AUX" || upper == "NUL" ||
                    (upper.Length == 4 && (upper.StartsWith("COM", StringComparison.Ordinal) || upper.StartsWith("LPT", StringComparison.Ordinal)) && upper[3] >= '1' && upper[3] <= '9'))
                    reason = "This name is reserved by the operating system. Choose another name.";
                if (reason == null)
                {
                    path = folder + "/" + name + ".asset";
                    try { CheckDestination(path); }
                    catch (Exception error) { reason = error.Message; }
                }
            }
            return reason == null;
        }

        /// <summary>Rejects occupied paths and destinations outside the project asset area.</summary>
        /// <param name="path">The relevant project-relative asset path.</param>
        internal static void CheckDestination(string path)
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", path));
            if (fullPath.Length + 5 > 259) throw new IOException("Choose a shorter UI destination; the full asset and metadata paths must fit within 259 characters.");
            for (var current = new DirectoryInfo(Path.GetDirectoryName(fullPath)); current != null; current = current.Parent)
            {
                if (File.Exists(current.FullName)) throw new IOException("A file blocks the UI folder: " + current.Name + ".");
                if (current.Exists && (current.Attributes & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("Linked UI folders are unsupported. Use regular project-owned folders.");
                if (!current.Exists && File.Exists(current.FullName + ".meta"))
                    throw new IOException("An existing folder metadata file needs resolving before creation: " + current.Name + ".");
            }
            if (File.Exists(fullPath) || Directory.Exists(fullPath) || File.Exists(fullPath + ".meta") ||
                !string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(path)))
                throw new IOException("That file already exists. Choose a different name; existing assets are never replaced.");
        }

        /// <summary>Creates only missing asset folders needed by the admitted destination.</summary>
        /// <param name="folder">The project-relative destination folder.</param>
        internal static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            if (folder == "Assets") throw new IOException("Unity's Assets folder is unavailable. Wait for importing to complete.");
            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            if (Directory.Exists(folder)) throw new IOException("The folder exists on disk but Unity has not imported it: " + folder + ". Refresh the project first.");
            string guid = AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
            if (string.IsNullOrEmpty(guid) || AssetDatabase.GUIDToAssetPath(guid) != folder)
                throw new IOException("Unity could not create the exact UI folder: " + folder + ".");
        }
    }
}
