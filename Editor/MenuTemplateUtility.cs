// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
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
            using (var draft = Prepare(folder)) return (MenuAsset)draft.CreateAssets();
        }

        /// <summary>Builds editable Menu, Theme, Screen, Action, value and Panel Settings drafts entirely in memory.</summary>
        /// <param name="folder">Proposed unused project UI folder for the template set.</param>
        /// <returns>Owned drafts; no folders, layout copies or prefab are created until CreateAssets.</returns>
        public static UiCreationDraft Prepare(string folder)
        {
            ValidateFolder(folder);
            var draft = new UiCreationDraft();
            try
            {
                foreach (string name in new[] { "MainMenu.uxml", "PauseMenu.uxml", "Dialog.uxml", "RuntimeTheme.tss" })
                    draft.CopyOnCreate(AssetDatabase.LoadMainAssetAtPath(Templates + name), folder + "/Layouts/" + (name.EndsWith(".tss", StringComparison.Ordinal) ? "TSS" : "UXML") + "_UserInterface_" + name);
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
                draft.Add(theme, folder + "/DATA_UserInterface_SharedTheme.asset");
                var start = NewAction(draft, folder, "StartRequested");
                var continuing = NewAction(draft, folder, "ContinueRequested");
                var restart = NewAction(draft, folder, "RestartRequested");
                var returning = NewAction(draft, folder, "ReturnRequested");
                var pauseOpened = NewAction(draft, folder, "PauseOpened");
                var pauseClosed = NewAction(draft, folder, "PauseClosed");
                var exampleAction = NewAction(draft, folder, "ExampleActionRequested");
                var exampleToggle = ScriptableObject.CreateInstance<UiBoolValue>();
                exampleToggle.ConfigureDefault(true);
                draft.Add(exampleToggle, folder + "/Actions/DATA_UserInterface_ExampleToggleValue.asset");
                var exampleSlider = ScriptableObject.CreateInstance<UiFloatValue>();
                exampleSlider.ConfigureDefault(0.65f);
                draft.Add(exampleSlider, folder + "/Actions/DATA_UserInterface_ExampleSliderValue.asset");
                var main = NewScreen(draft, folder, "MainMenu", "main", "Main menu", "Editable menu template. Start and Continue are game hooks: connect their Action assets before using them. Unconnected hooks keep this menu open.", "MainMenu.uxml", false,
                    new UiButtonBinding { ElementName = "start", Caption = "Start (game hook)", Primary = true, Action = UI_BUTTON_ACTION.INVOKE_ACTION, GameAction = start },
                    new UiButtonBinding { ElementName = "continue", Caption = "Continue (game hook)", Action = UI_BUTTON_ACTION.INVOKE_ACTION, GameAction = continuing },
                    new UiButtonBinding { ElementName = "settings", Caption = "Settings demo", Action = UI_BUTTON_ACTION.OPEN_SETTINGS },
                    new UiButtonBinding { ElementName = "appearance", Caption = "Appearance", Action = UI_BUTTON_ACTION.APPEARANCE },
                    new UiButtonBinding { ElementName = "controls-example", Caption = "Controls example", Action = UI_BUTTON_ACTION.OPEN_POPUP, TargetScreen = "controls-example" },
                    new UiButtonBinding { ElementName = "quit", Caption = "Quit", Action = UI_BUTTON_ACTION.OPEN_POPUP, TargetScreen = "confirm-quit" });
                var pause = NewScreen(draft, folder, "PauseMenu", "pause", "Pause menu", "Your game owns simulation pause. Restart is an unconnected game hook until its Action asset is wired.", "PauseMenu.uxml", true,
                    new UiButtonBinding { ElementName = "resume", Caption = "Resume", Primary = true, Action = UI_BUTTON_ACTION.RESUME },
                    new UiButtonBinding { ElementName = "restart", Caption = "Restart (game hook)", Action = UI_BUTTON_ACTION.OPEN_POPUP, TargetScreen = "confirm-restart" },
                    new UiButtonBinding { ElementName = "settings", Caption = "Settings demo", Action = UI_BUTTON_ACTION.OPEN_SETTINGS },
                    new UiButtonBinding { ElementName = "appearance", Caption = "Appearance", Action = UI_BUTTON_ACTION.APPEARANCE },
                    new UiButtonBinding { ElementName = "controls-example", Caption = "Controls example", Action = UI_BUTTON_ACTION.OPEN_POPUP, TargetScreen = "controls-example" },
                    new UiButtonBinding { ElementName = "return", Caption = "Main menu", Action = UI_BUTTON_ACTION.OPEN_POPUP, TargetScreen = "confirm-return" },
                    new UiButtonBinding { ElementName = "quit", Caption = "Quit", Action = UI_BUTTON_ACTION.OPEN_POPUP, TargetScreen = "confirm-quit" });
                var settings = draft.Add(SettingsTemplateUtility.NewScreen(), folder + "/Screens/DATA_UserInterface_SettingsDemoScreen.asset");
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
                draft.Add(controls, folder + "/Screens/DATA_UserInterface_ControlsExampleScreen.asset");
                var dialog = NewScreen(draft, folder, "ConfirmReturn", "confirm-return", "Return to main menu?", "Returns to the menu and requests ReturnRequested. Connect that Action asset to your game's leave-session behavior; the template does not load scenes.", "Dialog.uxml", true,
                    new UiButtonBinding { ElementName = "cancel", Caption = "Keep playing", Action = UI_BUTTON_ACTION.CLOSE },
                    new UiButtonBinding { ElementName = "confirm", Caption = "Return to main menu", Primary = true, Action = UI_BUTTON_ACTION.RETURN_TO_MAIN, GameAction = returning });
                var restartDialog = NewScreen(draft, folder, "ConfirmRestart", "confirm-restart", "Request a restart?", "Game hook only: connect RestartRequested to your game's restart behavior. Until connected, this request leaves the menu and game unchanged.", "Dialog.uxml", true,
                    new UiButtonBinding { ElementName = "cancel", Caption = "Cancel", Action = UI_BUTTON_ACTION.CLOSE },
                    new UiButtonBinding { ElementName = "confirm", Caption = "Request restart (game hook)", Primary = true, Action = UI_BUTTON_ACTION.INVOKE_ACTION, GameAction = restart });
                var quit = NewScreen(draft, folder, "ConfirmQuit", "confirm-quit", "Quit application?", "Closes the running player. In the Unity Editor this request is ignored and Play Mode stays running.", "Dialog.uxml", true,
                    new UiButtonBinding { ElementName = "cancel", Caption = "Cancel", Action = UI_BUTTON_ACTION.CLOSE },
                    new UiButtonBinding { ElementName = "confirm", Caption = "Quit application", Primary = true, Action = UI_BUTTON_ACTION.QUIT_APPLICATION });
                var menu = ScriptableObject.CreateInstance<MenuAsset>();
                menu.Configure(theme, new[] { main, pause, settings, controls, dialog, restartDialog, quit }, "main");
                menu.ConfigurePauseActions(pauseOpened, pauseClosed);
                draft.Add(menu, folder + "/DATA_UserInterface_Menu.asset");
                var panel = ScriptableObject.CreateInstance<PanelSettings>();
                panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(Templates + "RuntimeTheme.tss");
                panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
                panel.referenceResolution = new Vector2Int(1280, 720);
                panel.match = 0.5f;
                draft.Add(panel, folder + "/PANEL_UserInterface_MenuPanelSettings.asset");
                draft.Primary = menu;
                draft.Configure(() => { ValidateFolder(folder); return null; }, afterCreate: () => CreateHost(folder, menu, panel));
                return draft;
                }
            catch { draft.Dispose(); throw; }
        }
        /// <summary>Adds a new action asset to the template draft.</summary>
        /// <param name="draft">The owning draft for the proposed assets.</param>
        /// <param name="folder">The project-relative destination folder.</param>
        /// <param name="name">The name used to find or create the specific fixture item.</param>
        /// <returns>The draft action used by the template controls.</returns>
        private static UiAction NewAction(UiCreationDraft draft, string folder, string name)
        {
            var action = ScriptableObject.CreateInstance<UiAction>(); draft.Add(action, folder + "/Actions/DATA_UserInterface_" + name + ".asset"); return action;
        }
        /// <summary>Creates and configures a draft screen with its authored layout and button bindings.</summary>
        /// <param name="draft">The owning draft for the proposed assets.</param>
        /// <param name="folder">The project-relative destination folder.</param>
        /// <param name="file">The descriptive filename segment for the screen asset.</param>
        /// <param name="id">The stable identity of the screen, setting or selected authored control.</param>
        /// <param name="title">The displayed workflow or screen title.</param>
        /// <param name="description">The text describing the authored screen or generated asset.</param>
        /// <param name="layout">The template layout path used to configure the authored screen.</param>
        /// <param name="dismissible">Whether the user can dismiss this screen when it is a popup.</param>
        /// <param name="buttons">The authored button bindings for this screen.</param>
        /// <returns>The draft screen registered for creation.</returns>
        private static ScreenAsset NewScreen(UiCreationDraft draft, string folder, string file, string id, string title, string description, string layout, bool dismissible, params UiButtonBinding[] buttons)
        {
            var screen = ScriptableObject.CreateInstance<ScreenAsset>();
            screen.Configure(id, AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Templates + layout), null, buttons[0].ElementName, dismissible, buttons);
            screen.ConfigurePresentation(title, description);
            draft.Add(screen, folder + "/Screens/DATA_UserInterface_" + file + "Screen.asset"); return screen;
        }
        /// <summary>Checks whether the requested template destination can be prepared.</summary>
        /// <param name="folder">The project-relative destination folder.</param>
        /// <param name="reason">Receives the actionable admission error, or null when accepted.</param>
        /// <returns>True if validation accepts the destination.</returns>
        internal static bool CanPrepare(string folder, out string reason)
        {
            try { ValidateFolder(folder); reason = null; return true; }
            catch (Exception error) { reason = error.Message; return false; }
        }
        /// <summary>Rejects busy Editor states and invalid template destinations before authoring.</summary>
        /// <param name="folder">The project-relative destination folder.</param>
        private static void ValidateFolder(string folder)
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) throw new InvalidOperationException("Wait for Unity to finish compiling or importing, then prepare templates.");
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Create a template in Edit Mode; its source assets can then be edited during Play.");
            if (string.IsNullOrWhiteSpace(folder) || !folder.StartsWith("Assets/_Project/UI/", StringComparison.Ordinal) || folder.Contains("..") || folder.Contains("\\") || folder.EndsWith("/"))
                throw new ArgumentException("Choose a new folder below Assets/_Project/UI.", nameof(folder));
            string full = Path.GetFullPath(Path.Combine(Application.dataPath, "..", folder));
            string assets = Path.GetFullPath(Application.dataPath) + Path.DirectorySeparatorChar;
            if (!full.StartsWith(assets, StringComparison.OrdinalIgnoreCase) || Directory.Exists(full) || File.Exists(full))
                throw new IOException("Template destination must be new and inside the project.");
            for (var current = new DirectoryInfo(full); current != null; current = current.Parent)
                if (current.Exists && (current.Attributes & FileAttributes.ReparsePoint) != 0) throw new IOException("Linked template destinations are unsupported.");
        }

        /// <summary>Creates the template&#x27;s host prefab with the selected menu and panel settings.</summary>
        /// <param name="folder">The project-relative destination folder.</param>
        /// <param name="menu">The authoring menu that owns the screen or host.</param>
        /// <param name="panel">The Panel Settings asset assigned to the host.</param>
        private static void CreateHost(string folder, MenuAsset menu, PanelSettings panel)
        {
            var root = new GameObject("UI_UserInterface_MenuHost");
            try
            {
                root.SetActive(false);
                root.AddComponent<PanelRenderer>().panelSettings = panel;
                root.AddComponent<UserInterfaceHost>().Configure(menu);
                root.SetActive(true);
                PrefabUtility.SaveAsPrefabAsset(root, folder + "/UI_UserInterface_MenuHost.prefab", out bool saved);
                if (!saved) throw new IOException("Could not create the menu host prefab.");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }
    }
}
