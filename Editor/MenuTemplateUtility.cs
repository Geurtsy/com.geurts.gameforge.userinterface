// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Geurts.GameForge.UserInterface.Editor
{
    /// <summary>Explicit create-only template authoring. Does not modify an open scene or Build Profile.</summary>
    public static class MenuTemplateUtility
    {
        private const string Templates = "Packages/com.geurts.gameforge.userinterface/Runtime/Templates/";

        /// <summary>Creates a complete editable menu asset set and host prefab in a new project-owned folder.</summary>
        /// <param name="folder">Unused project path below Assets/_Project/UI, without a trailing slash.</param>
        /// <returns>The new Menu asset. Existing content is never overwritten.</returns>
        public static MenuAsset Create(string folder)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Create a template in Edit Mode; its source assets can then be edited during Play.");
            if (string.IsNullOrWhiteSpace(folder) || !folder.StartsWith("Assets/_Project/UI/", StringComparison.Ordinal) || folder.Contains("..") || folder.Contains("\\") || folder.EndsWith("/"))
                throw new ArgumentException("Choose a new folder below Assets/_Project/UI.", nameof(folder));
            string full = Path.GetFullPath(Path.Combine(Application.dataPath, "..", folder));
            string assets = Path.GetFullPath(Application.dataPath) + Path.DirectorySeparatorChar;
            if (!full.StartsWith(assets, StringComparison.OrdinalIgnoreCase) || Directory.Exists(full) || File.Exists(full))
                throw new IOException("Template destination must be new and inside the project.");
            for (var current = new DirectoryInfo(full); current != null; current = current.Parent)
                if (current.Exists && (current.Attributes & FileAttributes.ReparsePoint) != 0) throw new IOException("Linked template destinations are unsupported.");
            EnsureFolder(folder);
            EnsureFolder(folder + "/Layouts"); EnsureFolder(folder + "/Screens"); EnsureFolder(folder + "/Actions");
            foreach (string name in new[] { "MainMenu.uxml", "PauseMenu.uxml", "Dialog.uxml", "RuntimeTheme.tss" })
                if (!AssetDatabase.CopyAsset(Templates + name, folder + "/Layouts/" + name)) throw new IOException("Could not copy template " + name);
            var theme = ScriptableObject.CreateInstance<UiTheme>();
            var colors = theme.Colors.ToArray();
            int accent = Array.FindIndex(colors, role => role.Role == UI_COLOR_ROLE.ACCENT);
            colors[accent] = new UiColorRole(UI_COLOR_ROLE.ACCENT, new Color32(95, 169, 245, 255), true,
                new UiColorChoice("blue", "Ocean blue", new Color32(95, 169, 245, 255)),
                new UiColorChoice("green", "Sage green", new Color32(111, 206, 155, 255)),
                new UiColorChoice("amber", "Warm amber", new Color32(236, 181, 96, 255)));
            var fonts = theme.Fonts.ToArray();
            Font classic = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            for (int index = 0; index < fonts.Length; index++)
                fonts[index] = new UiFontRole(fonts[index].Role, null, true, new UiFontChoice("classic", "Classic", classic));
            theme.Configure(Guid.NewGuid().ToString("N"), colors, fonts);
            AssetDatabase.CreateAsset(theme, folder + "/Theme.asset");
            var start = NewAction(folder, "StartRequested");
            var returning = NewAction(folder, "ReturnRequested");
            var pauseOpened = NewAction(folder, "PauseOpened");
            var pauseClosed = NewAction(folder, "PauseClosed");
            var main = NewScreen(folder, "MainMenu", "main", "Main menu", "A starting point for your game. Customize these source assets in the Inspector.", "MainMenu.uxml", false,
                new UiButtonBinding { ElementName = "start", Caption = "Start", Primary = true, Action = UI_BUTTON_ACTION.CLOSE_ALL, GameAction = start },
                new UiButtonBinding { ElementName = "appearance", Caption = "Appearance", Action = UI_BUTTON_ACTION.APPEARANCE });
            var pause = NewScreen(folder, "PauseMenu", "pause", "Pause menu", "Your game decides whether simulation pauses. Press Escape to return.", "PauseMenu.uxml", true,
                new UiButtonBinding { ElementName = "resume", Caption = "Resume", Primary = true, Action = UI_BUTTON_ACTION.CLOSE },
                new UiButtonBinding { ElementName = "appearance", Caption = "Appearance", Action = UI_BUTTON_ACTION.APPEARANCE },
                new UiButtonBinding { ElementName = "return", Caption = "Main menu", Action = UI_BUTTON_ACTION.OPEN_POPUP, TargetScreen = "confirm-return" });
            var dialog = NewScreen(folder, "ConfirmReturn", "confirm-return", "Return to main menu?", "This template requests the game-owned action when you confirm.", "Dialog.uxml", true,
                new UiButtonBinding { ElementName = "cancel", Caption = "Keep playing", Action = UI_BUTTON_ACTION.CLOSE },
                new UiButtonBinding { ElementName = "confirm", Caption = "Return to main menu", Primary = true, Action = UI_BUTTON_ACTION.REPLACE_SCREEN, TargetScreen = "main", GameAction = returning });
            var menu = ScriptableObject.CreateInstance<MenuAsset>();
            menu.Configure(theme, new[] { main, pause, dialog }, "main");
            menu.ConfigurePauseActions(pauseOpened, pauseClosed);
            AssetDatabase.CreateAsset(menu, folder + "/Menu.asset");
            var panel = ScriptableObject.CreateInstance<PanelSettings>();
            panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(folder + "/Layouts/RuntimeTheme.tss");
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1280, 720);
            panel.match = 0.5f;
            AssetDatabase.CreateAsset(panel, folder + "/PanelSettings.asset");
            var root = new GameObject("UI Foundations Menus");
            try
            {
                root.SetActive(false);
                root.AddComponent<UIDocument>().panelSettings = panel;
                root.AddComponent<UserInterfaceHost>().Configure(menu);
                root.SetActive(true);
                PrefabUtility.SaveAsPrefabAsset(root, folder + "/MenuHost.prefab", out bool saved);
                if (!saved) throw new IOException("Could not create the menu host prefab.");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
            foreach (var path in AssetDatabase.FindAssets("", new[] { folder }).Select(AssetDatabase.GUIDToAssetPath))
            {
                var asset = AssetDatabase.LoadMainAssetAtPath(path);
                if (asset) AssetDatabase.SaveAssetIfDirty(asset);
            }
            return menu;
        }

        private static UiAction NewAction(string folder, string name)
        {
            var action = ScriptableObject.CreateInstance<UiAction>(); AssetDatabase.CreateAsset(action, folder + "/Actions/" + name + ".asset"); return action;
        }
        private static ScreenAsset NewScreen(string folder, string file, string id, string title, string description, string layout, bool dismissible, params UiButtonBinding[] buttons)
        {
            var screen = ScriptableObject.CreateInstance<ScreenAsset>();
            screen.Configure(id, AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(folder + "/Layouts/" + layout), null, buttons[0].ElementName, dismissible, buttons);
            screen.ConfigurePresentation(title, description);
            AssetDatabase.CreateAsset(screen, folder + "/Screens/" + file + ".asset"); return screen;
        }
        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int split = path.LastIndexOf('/');
            string parent = path.Substring(0, split); EnsureFolder(parent);
            if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(parent, path.Substring(split + 1)))) throw new IOException("Could not create " + path);
        }
    }
}
