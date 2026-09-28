// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using Geurts.GameForge.God;
using Geurts.GameForge.God.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Geurts.GameForge.UserInterface.Editor
{
    /// <summary>Setup guidance and explicit create-only authoring; package settings and lifecycle remain owned by Game Forge God.</summary>
    public sealed class UserInterfaceWindow : EditorWindow
    {
        private Label _status;
        private BrickRegistry _registry;

        /// <summary>Opens UI Foundations guidance without changing scenes, settings or installed packages.</summary>
        [MenuItem("Tools/Geurts Game Forge/UI Foundations")]
        [BrickEditorMenu(UserInterfaceBrick.PackageId)]
        public static void Open()
        {
            var window = ForgeEditorTheme.OpenWindow<UserInterfaceWindow>(new Vector2(300, 300), "UI Foundations");
            window.Show();
        }

        private void CreateGUI()
        {
            var root = rootVisualElement;
            root.Clear();
            ForgeEditorTheme.ApplyToolkit(root);
            var scroll = new ScrollView();
            scroll.style.flexGrow = 1;
            root.Add(scroll);
            var header = new VisualElement();
            header.AddToClassList("forge-header");
            AddLabel(header, "UI Foundations", "forge-title");
            AddLabel(header, "Version " + UserInterfaceBrick.PackageVersion + " · UI Toolkit menus and dialogs", "forge-secondary");
            scroll.Add(header);
            var status = Card(scroll, "Current state");
            _status = AddLabel(status, "Not checked", null);
            status.Add(new Button(RefreshState) { text = "Refresh status" });
            var setup = Card(scroll, "Set up a host");
            AddLabel(setup, "Create editable templates, then drag MenuHost.prefab into your test scene. Mouse and keyboard use the Input System UI actions.", null);
            AddLabel(setup, "Edit a Screen's Ordered controls list to add buttons, toggles, sliders, dropdowns and headings. Set captions, defaults, choices and slider ranges, then optionally assign Action or Bool/Float/String Value assets. Use scene listeners' typed UnityEvents to connect existing game behavior. Advanced layouts use Unity UI Builder.", null);
            AddLabel(setup, "Select Theme to set shared color/font roles and exactly which options players may choose. Source asset edits during Play save automatically; player Appearance choices save separately. The game owns pause behavior.", null);
            var create = new Button(CreateTemplates) { text = "Create editable menu templates" };
            create.AddToClassList("forge-primary");
            create.SetEnabled(!EditorApplication.isPlayingOrWillChangePlaymode);
            setup.Add(create);
            AddLabel(setup, "Create templates in Edit Mode. Existing source assets remain editable during Play and show automatic save status in their Inspectors.", "forge-secondary");
            var adoption = Card(scroll, "Use ordered Settings in an existing menu");
            AddLabel(adoption, "Create a new Settings screen, then open your Menu asset and replace only its existing settings entry in Screens with the new asset. Keep one settings id in that list. Existing screens and UXML are retained; this action does not convert or overwrite them.", null);
            var createSettings = new Button(CreateOrderedSettings) { text = "Create ordered Settings screen" };
            bool canCreateSettings = !EditorApplication.isPlayingOrWillChangePlaymode && AssetDatabase.IsValidFolder("Assets/_Project/UI");
            createSettings.SetEnabled(canCreateSettings);
            adoption.Add(createSettings);
            AddLabel(adoption, EditorApplication.isPlayingOrWillChangePlaymode ? "Unavailable during Play. Stop Play to create a new Settings asset." :
                !AssetDatabase.IsValidFolder("Assets/_Project/UI") ? "Create editable menu templates first to establish the project UI folder." :
                "The new Settings demo uses view-local values and Reset Demo. Nothing is saved as a player preference or applied to real game settings.", "forge-secondary");
            var sample = Card(scroll, "Main menu and pause menu sample");
            AddLabel(sample, "The templates include Main, Pause, an ordered Settings demo, a reusable Controls example, return and Quit confirmations, plus shared Appearance. Controls example uses shared value channels and an unconnected button hook; it changes no real settings. Settings rows and defaults are editable in its Screen asset; demo values remain local to the open view. Legacy Settings UXML remains supported. Start, Continue and Restart require game callbacks; Quit exits built players and is ignored in the Editor. No Audio, Settings, Save/Load, Scene Loading or Diagnostics brick is required.", null);
            sample.Add(new Button(() => UnityEditor.PackageManager.UI.Window.Open(UserInterfaceBrick.PackageId)) { text = "Open package and Samples" });
            var settings = Card(scroll, "Lifecycle and preferences");
            AddLabel(settings, "God is the only required Geurts brick. Use Game Forge God for Enable/Disable, maximum navigation depth and optional navigation logging. Diagnostics can capture logs through God when available.", null);
            settings.Add(new Button(BrickManagerWindow.Open) { text = "Open Game Forge God" });
            RefreshState();
        }

        private void CreateTemplates()
        {
            try
            {
                string path = AssetDatabase.GenerateUniqueAssetPath("Assets/_Project/UI/MenuTemplates");
                var menu = MenuTemplateUtility.Create(path);
                Selection.activeObject = menu;
                EditorGUIUtility.PingObject(menu);
                CreateGUI();
                _status.text = "Created " + path + ". Drag MenuHost.prefab into a scene. The open scene was not changed.";
            }
            catch (System.Exception error)
            {
                _status.text = "Failed: " + error.Message;
                ForgeLog.Exception(error, null, "UserInterface");
            }
        }

        private void CreateOrderedSettings()
        {
            try
            {
                string path = AssetDatabase.GenerateUniqueAssetPath("Assets/_Project/UI/SettingsDemoOrdered.asset");
                var screen = SettingsTemplateUtility.Create(path);
                Selection.activeObject = screen;
                EditorGUIUtility.PingObject(screen);
                _status.text = "Created " + path + ". In your Menu asset, replace only the existing settings entry in Screens with this asset. The old screen and UXML remain unchanged.";
            }
            catch (System.Exception error)
            {
                _status.text = "Failed: " + error.Message;
                ForgeLog.Exception(error, null, "UserInterface");
            }
        }

        private static VisualElement Card(VisualElement parent, string title)
        {
            var card = new VisualElement();
            card.AddToClassList("forge-card");
            var label = AddLabel(card, title, null);
            label.style.unityFontStyleAndWeight = FontStyle.Bold;
            parent.Add(card);
            return card;
        }

        private static Label AddLabel(VisualElement parent, string text, string className)
        {
            var label = new Label(text);
            label.style.whiteSpace = WhiteSpace.Normal;
            label.style.marginBottom = 8;
            if (className != null) label.AddToClassList(className);
            parent.Add(label);
            return label;
        }

        private void OnEnable() { EditorApplication.playModeStateChanged += PlayModeChanged; }
        private void PlayModeChanged(PlayModeStateChange state) { CreateGUI(); }

        private void RefreshState()
        {
            if (_registry != BrickHost.Current)
            {
                if (_registry != null) _registry.Changed -= RefreshState;
                _registry = BrickHost.Current;
                if (_registry != null) _registry.Changed += RefreshState;
            }
            if (_status == null) return;
            var registration = _registry?.Find(UserInterfaceBrick.PackageId);
            if (registration == null) _status.text = "Unavailable: God has not registered UI Foundations. Open Game Forge God and check compilation and package status.";
            else _status.text = registration.Status + " — " + registration.Message + "\nAttached hosts: " + ((registration.Brick as UserInterfaceBrick)?.Service?.HostCount ?? 0);
        }

        private void OnDisable()
        {
            EditorApplication.playModeStateChanged -= PlayModeChanged;
            if (_registry != null) _registry.Changed -= RefreshState;
            _registry = null;
        }
    }
}
