// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Geurts.GameForge.UserInterface.Editor
{
    /// <summary>Creates project-owned ordered screens and adds them to one explicitly selected menu.</summary>
    public static class MenuScreenUtility
    {
        /// <summary>Checks the same prerequisites used by creation, without writing assets.</summary>
        /// <param name="menu">The existing menu that will receive the screen.</param>
        /// <param name="screenId">A unique, case-sensitive navigation id.</param>
        /// <param name="title">The visible screen heading.</param>
        /// <param name="reason">An actionable explanation when creation is unavailable.</param>
        /// <returns>True when creation is currently available.</returns>
        public static bool CanCreate(MenuAsset menu, string screenId, string title, out string reason)
        {
            reason = null;
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                reason = "Stop Play Mode to create a screen. Existing screen assets remain editable during Play.";
            else if (EditorApplication.isCompiling || EditorApplication.isUpdating)
                reason = "Wait for Unity to finish compiling or importing, then try again.";
            else if (!menu)
                reason = "Select the Menu asset that should contain the new screen.";
            else if (!UiAuthoringPersistence.CanSave(menu, out _, out reason)) return false;
            else if (!AssetDatabase.IsOpenForEdit(menu, out string editReason, StatusQueryOptions.UseCachedIfPossible))
                reason = "Check out the selected Menu asset or make it writable. " + editReason;
            else if (string.IsNullOrWhiteSpace(title))
                reason = "Enter a screen name for its visible heading.";
            else if (string.IsNullOrEmpty(screenId))
                reason = "Enter a unique screen id for navigation.";
            else if (screenId.Length > 80)
                reason = "Keep the screen id at 80 characters or fewer.";
            else if (screenId == "appearance")
                reason = "The appearance id is reserved. Choose another screen id.";
            else
            {
                foreach (char character in screenId)
                    if (!((character >= 'a' && character <= 'z') || (character >= 'A' && character <= 'Z') ||
                        (character >= '0' && character <= '9') || character == '-' || character == '_'))
                    { reason = "Use only letters, numbers, hyphens or underscores in the screen id."; break; }
                if (reason == null)
                    foreach (ScreenAsset screen in menu.Screens)
                        if (screen && string.Equals(screen.Id, screenId, StringComparison.Ordinal))
                        { reason = "This menu already has the screen id '" + screenId + "'. Choose a unique id."; break; }
                if (reason == null)
                    try { GetDestination(menu, screenId); }
                    catch (Exception error) { reason = error.Message; }
            }
            return reason == null;
        }

        /// <summary>Creates and saves a screen, appends it to the selected menu and saves only those two assets.
        /// Undo removes menu membership while retaining the created screen for reuse.</summary>
        /// <param name="menu">Writable project-owned Menu asset; other menus and existing screens are unchanged.</param>
        /// <param name="screenId">Unique navigation id using letters, numbers, hyphens or underscores.</param>
        /// <param name="title">Visible screen heading.</param>
        /// <param name="includeBackButton">Starts the ordered list with a Back button when true.</param>
        /// <returns>The new Screen asset, ready to edit with the existing Ordered controls Inspector.</returns>
        public static ScreenAsset CreateAndAdd(MenuAsset menu, string screenId, string title, bool includeBackButton = true)
        {
            if (!CanCreate(menu, screenId, title, out string reason)) throw new InvalidOperationException(reason);
            string path = GetDestination(menu, screenId);
            var screen = ScriptableObject.CreateInstance<ScreenAsset>();
            try
            {
                screen.ConfigureControls(screenId, null, null, includeBackButton ? "back" : null, true,
                    includeBackButton ? new[] { new UiControlBinding { ElementName = "back", Caption = "Back", Primary = true, Action = UI_BUTTON_ACTION.BACK } } : Array.Empty<UiControlBinding>());
                screen.ConfigurePresentation(title.Trim(), string.Empty);
                AssetDatabase.CreateAsset(screen, path);
                if (!EditorUtility.IsPersistent(screen)) throw new IOException("Unity could not create the screen asset.");
                AssetDatabase.SaveAssetIfDirty(screen);
                if (EditorUtility.IsDirty(screen)) throw new IOException("Unity could not save the new screen. The menu was not changed.");

                Undo.IncrementCurrentGroup();
                int group = Undo.GetCurrentGroup();
                Undo.SetCurrentGroupName("Add UI screen to menu");
                Undo.RegisterCompleteObjectUndo(menu, "Add UI screen to menu");
                using (var serialized = new SerializedObject(menu))
                {
                    var screens = serialized.FindProperty("_screens");
                    int index = screens.arraySize;
                    screens.InsertArrayElementAtIndex(index);
                    screens.GetArrayElementAtIndex(index).objectReferenceValue = screen;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }
                EditorUtility.SetDirty(menu);
                Undo.CollapseUndoOperations(group);
                Undo.IncrementCurrentGroup();
                if (!UiAuthoringPersistence.Save(menu))
                    throw new IOException("Created " + path + ", but the menu could not be saved. " + UiAuthoringPersistence.GetStatus(menu).Message + " The added reference remains available for retry or Undo.");
                return screen;
            }
            catch
            {
                if (!EditorUtility.IsPersistent(screen)) UnityEngine.Object.DestroyImmediate(screen);
                throw;
            }
        }

        private static string GetDestination(MenuAsset menu, string screenId)
        {
            string folder = Path.GetDirectoryName(AssetDatabase.GetAssetPath(menu)).Replace('\\', '/');
            if (AssetDatabase.IsValidFolder(folder + "/Screens")) folder += "/Screens";
            // Use an existing folder beside the menu; never provision folders or replace an existing file.
            string path = AssetDatabase.GenerateUniqueAssetPath(folder + "/Screen_" + screenId + ".asset");
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", path));
            for (var current = new DirectoryInfo(Path.GetDirectoryName(fullPath)); current != null; current = current.Parent)
                if (current.Exists && (current.Attributes & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("Linked screen destinations are unsupported. Use a regular project-owned folder.");
            if (File.Exists(fullPath) || Directory.Exists(fullPath) || File.Exists(fullPath + ".meta"))
                throw new IOException("The screen destination already exists. Choose another screen id.");
            return path;
        }
    }
}
