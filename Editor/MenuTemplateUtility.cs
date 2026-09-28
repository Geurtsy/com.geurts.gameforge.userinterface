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
            foreach (string name in new[] { "MainMenu.uxml", "PauseMenu.uxml", "SettingsDemo.uxml", "Dialog.uxml", "RuntimeTheme.tss" })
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
            var continuing = NewAction(folder, "ContinueRequested");
            var restart = NewAction(folder, "RestartRequested");
            var returning = NewAction(folder, "ReturnRequested");
            var pauseOpened = NewAction(folder, "PauseOpened");
            var pauseClosed = NewAction(folder, "PauseClosed");
            var exampleAction = NewAction(folder, "ExampleActionRequested");
            var exampleToggle = ScriptableObject.CreateInstance<UiBoolValue>();
            exampleToggle.ConfigureDefault(true);
            AssetDatabase.CreateAsset(exampleToggle, folder + "/Actions/ExampleToggleValue.asset");
            var exampleSlider = ScriptableObject.CreateInstance<UiFloatValue>();
            exampleSlider.ConfigureDefault(0.65f);
            AssetDatabase.CreateAsset(exampleSlider, folder + "/Actions/ExampleSliderValue.asset");
            var main = NewScreen(folder, "MainMenu", "main", "Main menu", "Editable menu template. Start and Continue are game hooks: connect their Action assets before using them. Unconnected hooks keep this menu open.", "MainMenu.uxml", false,
                new UiButtonBinding { ElementName = "start", Caption = "Start (game hook)", Primary = true, Action = UI_BUTTON_ACTION.INVOKE_ACTION, GameAction = start },
                new UiButtonBinding { ElementName = "continue", Caption = "Continue (game hook)", Action = UI_BUTTON_ACTION.INVOKE_ACTION, GameAction = continuing },
                new UiButtonBinding { ElementName = "settings", Caption = "Settings demo", Action = UI_BUTTON_ACTION.OPEN_SETTINGS },
                new UiButtonBinding { ElementName = "appearance", Caption = "Appearance", Action = UI_BUTTON_ACTION.APPEARANCE },
                new UiButtonBinding { ElementName = "controls-example", Caption = "Controls example", Action = UI_BUTTON_ACTION.OPEN_POPUP, TargetScreen = "controls-example" },
                new UiButtonBinding { ElementName = "quit", Caption = "Quit", Action = UI_BUTTON_ACTION.OPEN_POPUP, TargetScreen = "confirm-quit" });
            var pause = NewScreen(folder, "PauseMenu", "pause", "Pause menu", "Your game owns simulation pause. Restart is an unconnected game hook until its Action asset is wired.", "PauseMenu.uxml", true,
                new UiButtonBinding { ElementName = "resume", Caption = "Resume", Primary = true, Action = UI_BUTTON_ACTION.RESUME },
                new UiButtonBinding { ElementName = "restart", Caption = "Restart (game hook)", Action = UI_BUTTON_ACTION.OPEN_POPUP, TargetScreen = "confirm-restart" },
                new UiButtonBinding { ElementName = "settings", Caption = "Settings demo", Action = UI_BUTTON_ACTION.OPEN_SETTINGS },
                new UiButtonBinding { ElementName = "appearance", Caption = "Appearance", Action = UI_BUTTON_ACTION.APPEARANCE },
                new UiButtonBinding { ElementName = "controls-example", Caption = "Controls example", Action = UI_BUTTON_ACTION.OPEN_POPUP, TargetScreen = "controls-example" },
                new UiButtonBinding { ElementName = "return", Caption = "Main menu", Action = UI_BUTTON_ACTION.OPEN_POPUP, TargetScreen = "confirm-return" },
                new UiButtonBinding { ElementName = "quit", Caption = "Quit", Action = UI_BUTTON_ACTION.OPEN_POPUP, TargetScreen = "confirm-quit" });
            var settings = ScriptableObject.CreateInstance<ScreenAsset>();
            settings.Configure("settings", AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(folder + "/Layouts/SettingsDemo.uxml"), null, SettingsDemoPanel.MasterVolumeName, true,
                new[] { new UiButtonBinding { ElementName = "back", Caption = "Back", Primary = true, Action = UI_BUTTON_ACTION.BACK } });
            settings.ConfigurePresentation("Settings demo", "Try local audio and display controls. Nothing here changes real settings or saves preferences.", 580);
            AssetDatabase.CreateAsset(settings, folder + "/Screens/SettingsDemo.asset");
            var controls = ScriptableObject.CreateInstance<ScreenAsset>();
            controls.ConfigureControls("controls-example", null, null, "example-toggle", true, new[]
            {
                new UiControlBinding { Kind = UI_CONTROL_KIND.HEADING, ElementName = "controls-heading", Caption = "Example values" },
                new UiControlBinding { Kind = UI_CONTROL_KIND.TOGGLE, ElementName = "example-toggle", Caption = "Enable example option", ToggleValue = exampleToggle },
                new UiControlBinding { Kind = UI_CONTROL_KIND.SLIDER, ElementName = "example-slider", Caption = "Example amount", SliderValue = exampleSlider, SliderMinimum = 0, SliderMaximum = 1, SliderShowInputField = true },
                new UiControlBinding { Kind = UI_CONTROL_KIND.HEADING, ElementName = "actions-heading", Caption = "Example actions" },
                new UiControlBinding { ElementName = "example-action", Caption = "Invoke example hook", Action = UI_BUTTON_ACTION.INVOKE_ACTION, GameAction = exampleAction },
                new UiControlBinding { ElementName = "back", Caption = "Back", Primary = true, Action = UI_BUTTON_ACTION.BACK }
            });
            controls.ConfigurePresentation("Reusable controls", "Add and reorder controls in this Screen asset. These value channels are session-only examples. The button is an unconnected hook; no real settings change.", 580);
            AssetDatabase.CreateAsset(controls, folder + "/Screens/ControlsExample.asset");
            var dialog = NewScreen(folder, "ConfirmReturn", "confirm-return", "Return to main menu?", "Returns to the menu and requests ReturnRequested. Connect that Action asset to your game's leave-session behavior; the template does not load scenes.", "Dialog.uxml", true,
                new UiButtonBinding { ElementName = "cancel", Caption = "Keep playing", Action = UI_BUTTON_ACTION.CLOSE },
                new UiButtonBinding { ElementName = "confirm", Caption = "Return to main menu", Primary = true, Action = UI_BUTTON_ACTION.RETURN_TO_MAIN, GameAction = returning });
            var restartDialog = NewScreen(folder, "ConfirmRestart", "confirm-restart", "Request a restart?", "Game hook only: connect RestartRequested to your game's restart behavior. Until connected, this request leaves the menu and game unchanged.", "Dialog.uxml", true,
                new UiButtonBinding { ElementName = "cancel", Caption = "Cancel", Action = UI_BUTTON_ACTION.CLOSE },
                new UiButtonBinding { ElementName = "confirm", Caption = "Request restart (game hook)", Primary = true, Action = UI_BUTTON_ACTION.INVOKE_ACTION, GameAction = restart });
            var quit = NewScreen(folder, "ConfirmQuit", "confirm-quit", "Quit application?", "Closes the running player. In the Unity Editor this request is ignored and Play Mode stays running.", "Dialog.uxml", true,
                new UiButtonBinding { ElementName = "cancel", Caption = "Cancel", Action = UI_BUTTON_ACTION.CLOSE },
                new UiButtonBinding { ElementName = "confirm", Caption = "Quit application", Primary = true, Action = UI_BUTTON_ACTION.QUIT_APPLICATION });
            var menu = ScriptableObject.CreateInstance<MenuAsset>();
            menu.Configure(theme, new[] { main, pause, settings, controls, dialog, restartDialog, quit }, "main");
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
