// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using Geurts.GameForge.God;
using Geurts.GameForge.God.Editor;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Geurts.GameForge.UserInterface.Editor
{
    /// <summary>Setup guidance and explicit create-only authoring; package settings and lifecycle remain owned by Game Forge God.</summary>
    public sealed class UserInterfaceWindow : EditorWindow
    {
        private Label _status;
        private BrickRegistry _registry;
        private UiCreationDraftView _draftView;
        private VisualElement _draftArea;
        private VisualElement _creationForms;
        [SerializeField, Tooltip("File name for a new shared Theme asset.")]
        private string _themeName = "My Theme";
        [SerializeField, Tooltip("File name for a new Menu asset.")]
        private string _menuName = "My Menu";
        [SerializeField, Tooltip("Saved Theme to reference from the new Menu.")]
        private UiTheme _menuTheme;
        private Button _createTheme;
        private Button _createMenu;
        private HelpBox _themeAvailability;
        private HelpBox _menuAvailability;
        private HelpBox _assetResult;
        [SerializeField, Tooltip("Menu that receives additional screens. Creation saves this menu and the new screen only.")]
        private MenuAsset _screenMenu;
        [SerializeField, Tooltip("Heading for the next screen.")]
        private string _screenTitle = "New screen";
        [SerializeField, Tooltip("Unique navigation id within the selected menu.")]
        private string _screenId = "new-screen";
        [SerializeField, Tooltip("Include an editable Back button in the new screen's ordered controls.")]
        private bool _screenBack = true;
        private Button _createScreen;
        private HelpBox _screenAvailability;
        private HelpBox _screenResult;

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
            _draftView?.RemoveFromHierarchy();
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
            _draftArea = new VisualElement();
            scroll.Add(_draftArea);
            if (_draftView != null) _draftArea.Add(_draftView);
            _creationForms = new VisualElement();
            _creationForms.SetEnabled(_draftView == null);
            scroll.Add(_creationForms);
            var setup = Card(_creationForms, "Set up a host");
            AddLabel(setup, "Prepare and edit the template drafts, click Create assets, then drag MenuHost.prefab into your test scene. Mouse and keyboard use the Input System UI actions.", null);
            AddLabel(setup, "Edit a Screen's Ordered controls list to add buttons, toggles, sliders, dropdowns and headings. Set captions, defaults, choices and slider ranges, then optionally assign Action or Bool/Float/String Value assets. Use scene listeners' typed UnityEvents to connect existing game behavior. Advanced layouts use Unity UI Builder.", null);
            AddLabel(setup, "Select Theme to set shared color/font roles and exactly which options players may choose. Source asset edits during Play save automatically; player Appearance choices save separately. The game owns pause behavior.", null);
            var create = new Button(CreateTemplates) { text = "Prepare editable menu templates" };
            create.AddToClassList("forge-primary");
            create.SetEnabled(!EditorApplication.isPlayingOrWillChangePlaymode);
            setup.Add(create);
            AddLabel(setup, "Create templates in Edit Mode. Existing source assets remain editable during Play and show automatic save status in their Inspectors.", "forge-secondary");
            CreateAssetSection(_creationForms);
            CreateScreenSection(_creationForms);
            var adoption = Card(_creationForms, "Use ordered Settings in an existing menu");
            AddLabel(adoption, "Create a new Settings screen, then open your Menu asset and replace only its existing settings entry in Screens with the new asset. Keep one settings id in that list. Existing screens and UXML are retained; this action does not convert or overwrite them.", null);
            var createSettings = new Button(CreateOrderedSettings) { text = "Prepare ordered Settings screen" };
            bool canCreateSettings = !EditorApplication.isPlayingOrWillChangePlaymode && AssetDatabase.IsValidFolder("Assets/_Project/UI");
            createSettings.SetEnabled(canCreateSettings);
            adoption.Add(createSettings);
            AddLabel(adoption, EditorApplication.isPlayingOrWillChangePlaymode ? "Unavailable during Play. Stop Play to create a new Settings asset." :
                !AssetDatabase.IsValidFolder("Assets/_Project/UI") ? "Prepare editable menu templates, then Create assets to establish the project UI folder." :
                "The new Settings demo uses view-local values and Reset Demo. Nothing is saved as a player preference or applied to real game settings.", "forge-secondary");
            var sample = Card(scroll, "Main menu and pause menu sample");
            AddLabel(sample, "The templates include Main, Pause, an ordered Settings demo, a reusable Controls example, return and Quit confirmations, plus shared Appearance. Controls example uses shared value channels and an unconnected button hook; it changes no real settings. Settings rows and defaults are editable in its Screen asset; demo values remain local to the open view. Legacy Settings UXML remains supported. Start, Continue and Restart require game callbacks; Quit exits built players and is ignored in the Editor. No Audio, Settings, Save/Load, Scene Loading or Diagnostics brick is required.", null);
            sample.Add(new Button(() => UnityEditor.PackageManager.UI.Window.Open(UserInterfaceBrick.PackageId)) { text = "Open package and Samples" });
            var settings = Card(scroll, "Lifecycle and preferences");
            AddLabel(settings, "God is the only required Geurts brick. Use Game Forge God for Enable/Disable, maximum navigation depth and optional navigation logging. Diagnostics can capture logs through God when available.", null);
            settings.Add(new Button(BrickManagerWindow.Open) { text = "Open Game Forge God" });
            RefreshState();
        }

        private void CreateAssetSection(VisualElement parent)
        {
            var section = Card(parent, "Create a Menu and Theme");
            AddLabel(section, "Name and prepare a shared Theme, then prepare a Menu using that saved Theme or an existing one. Edit each draft before creating files. Names become filenames; spaces are supported. Only the necessary project UI folders are created when missing.", null);
            var themeName = new TextField("Theme name") { name = "theme-name", value = _themeName };
            themeName.RegisterValueChangedCallback(evt => { _themeName = evt.newValue; RefreshAssetCreation(); });
            section.Add(themeName);
            _themeAvailability = new HelpBox(string.Empty, HelpBoxMessageType.Info) { name = "theme-availability" };
            section.Add(_themeAvailability);
            _createTheme = new Button(CreateNamedTheme) { text = "Prepare Theme", name = "create-theme" };
            _createTheme.AddToClassList("forge-primary");
            section.Add(_createTheme);
            var menuName = new TextField("Menu name") { name = "menu-name", value = _menuName };
            menuName.RegisterValueChangedCallback(evt => { _menuName = evt.newValue; RefreshAssetCreation(); });
            section.Add(menuName);
            var theme = new ObjectField("Menu theme") { name = "menu-theme", objectType = typeof(UiTheme), allowSceneObjects = false, value = _menuTheme };
            theme.RegisterValueChangedCallback(evt => { _menuTheme = evt.newValue as UiTheme; RefreshAssetCreation(); });
            section.Add(theme);
            _menuAvailability = new HelpBox(string.Empty, HelpBoxMessageType.Info) { name = "menu-availability" };
            section.Add(_menuAvailability);
            _createMenu = new Button(CreateNamedMenu) { text = "Prepare Menu", name = "create-menu" };
            _createMenu.AddToClassList("forge-primary");
            section.Add(_createMenu);
            _assetResult = new HelpBox(string.Empty, HelpBoxMessageType.Info) { name = "asset-result" };
            _assetResult.style.display = DisplayStyle.None;
            section.Add(_assetResult);
            AddLabel(section, "New Menus start empty. Add screens below, then set Initial Screen Id in the Menu Inspector to the first screen's id. Assign the Menu to your UI host. For a complete working example, use Prepare editable menu templates above.", "forge-secondary");
            RefreshAssetCreation();
        }

        private void RefreshAssetCreation()
        {
            if (_createTheme == null || _createMenu == null) return;
            bool themeReady = MenuThemeUtility.CanCreateTheme(_themeName, out string themePath, out string themeReason);
            _createTheme.SetEnabled(themeReady);
            _themeAvailability.text = themeReady ? "Create in: " + themePath : "Unavailable: " + themeReason;
            _themeAvailability.messageType = themeReady ? HelpBoxMessageType.Info : HelpBoxMessageType.Warning;
            bool menuReady = MenuThemeUtility.CanCreateMenu(_menuName, _menuTheme, out string menuPath, out string menuReason);
            _createMenu.SetEnabled(menuReady);
            _menuAvailability.text = menuReady ? "Create in: " + menuPath : "Unavailable: " + menuReason;
            _menuAvailability.messageType = menuReady ? HelpBoxMessageType.Info : HelpBoxMessageType.Warning;
        }

        private void CreateNamedTheme()
        {
            try { StartDraft(MenuThemeUtility.PrepareTheme(_themeName)); }
            catch (System.Exception error) { ShowAssetError(error); }
        }

        private void CreateNamedMenu()
        {
            try { StartDraft(MenuThemeUtility.PrepareMenu(_menuName, _menuTheme)); }
            catch (System.Exception error) { ShowAssetError(error); }
        }

        private void StartDraft(UiCreationDraft draft)
        {
            if (_draftView != null) { draft.Dispose(); throw new System.InvalidOperationException("Create or cancel the current draft first."); }
            try { _draftView = new UiCreationDraftView(draft, CompleteDraft, CancelDraft); }
            catch { draft.Dispose(); throw; }
            _draftArea.Add(_draftView);
            _creationForms.SetEnabled(false);
            _status.text = "Draft ready: expand assets to edit them, then Create assets or Cancel draft. No files have been created.";
            rootVisualElement.Q<ScrollView>().scrollOffset = Vector2.zero;
        }

        private void CompleteDraft(ScriptableObject created)
        {
            if (created is UiTheme theme)
            {
                _menuTheme = theme;
                rootVisualElement.Q<ObjectField>("menu-theme").SetValueWithoutNotify(theme);
            }
            if (created is MenuAsset menu)
            {
                _screenMenu = menu;
                rootVisualElement.Q<ObjectField>("screen-menu").SetValueWithoutNotify(menu);
            }
            CloseDraft();
            ShowCreatedAsset((UiAuthoringAsset)created, "Saved your draft configuration. Menu and Theme selections are ready for the next authoring step.");
            _status.text = "Complete: created " + AssetDatabase.GetAssetPath(created) + ".";
            RefreshAssetCreation();
            RefreshScreenCreation();
        }

        private void CancelDraft()
        {
            CloseDraft();
            _status.text = "Draft closed. Unsaved draft objects were discarded; any files already created by a failed attempt were retained.";
        }

        private void CloseDraft()
        {
            _draftView?.Dispose();
            _draftView = null;
            _creationForms?.SetEnabled(true);
        }
        private void ShowCreatedAsset(UiAuthoringAsset asset, string nextStep)
        {
            Selection.activeObject = asset;
            EditorGUIUtility.PingObject(asset);
            _assetResult.text = "Complete: created " + AssetDatabase.GetAssetPath(asset) + ". " + nextStep;
            _assetResult.messageType = HelpBoxMessageType.Info;
            _assetResult.style.display = DisplayStyle.Flex;
        }

        private void ShowAssetError(System.Exception error)
        {
            _assetResult.text = "Failed: " + error.Message;
            _assetResult.messageType = HelpBoxMessageType.Error;
            _assetResult.style.display = DisplayStyle.Flex;
            ForgeLog.Exception(error, null, "UserInterface");
        }

        private void CreateScreenSection(VisualElement parent)
        {
            var section = Card(parent, "Add screens to a menu");
            AddLabel(section, "Choose an existing Menu asset, name your screen, then prepare an editable draft. The Menu is updated only when you create the screen. It uses Ordered controls and the menu's shared theme. Existing screens keep their order and content.", null);
            var menu = new ObjectField("Selected menu") { name = "screen-menu", objectType = typeof(MenuAsset), allowSceneObjects = false, value = _screenMenu };
            menu.RegisterValueChangedCallback(evt => { _screenMenu = evt.newValue as MenuAsset; RefreshScreenCreation(); });
            section.Add(menu);
            var title = new TextField("Screen name") { name = "screen-title", value = _screenTitle };
            title.RegisterValueChangedCallback(evt => { _screenTitle = evt.newValue; RefreshScreenCreation(); });
            section.Add(title);
            var id = new TextField("Screen id") { name = "screen-id", value = _screenId, tooltip = "Unique, case-sensitive navigation target. Use letters, numbers, hyphens or underscores." };
            id.RegisterValueChangedCallback(evt => { _screenId = evt.newValue; RefreshScreenCreation(); });
            section.Add(id);
            var back = new Toggle("Include Back button") { name = "screen-back", value = _screenBack };
            back.RegisterValueChangedCallback(evt => _screenBack = evt.newValue);
            section.Add(back);
            _screenAvailability = new HelpBox(string.Empty, HelpBoxMessageType.Info) { name = "screen-availability" };
            section.Add(_screenAvailability);
            _createScreen = new Button(CreateAdditionalScreen) { text = "Prepare screen", name = "create-screen" };
            _createScreen.AddToClassList("forge-primary");
            section.Add(_createScreen);
            _screenResult = new HelpBox(string.Empty, HelpBoxMessageType.Info) { name = "screen-result" };
            _screenResult.style.display = DisplayStyle.None;
            section.Add(_screenResult);
            AddLabel(section, "To open the new screen, add a button on a caller screen with Open Screen or Open Popup and set Target Screen to its id. Creation does not add navigation buttons or change the initial/pause screen. Undo removes the new menu entry and keeps the screen asset.", "forge-secondary");
            RefreshScreenCreation();
        }

        private void RefreshScreenCreation()
        {
            if (_createScreen == null || _screenAvailability == null) return;
            bool available = MenuScreenUtility.CanCreate(_screenMenu, _screenId, _screenTitle, out string reason);
            _createScreen.SetEnabled(available);
            _screenAvailability.text = available ? "Ready. Saves only the selected menu and the new screen, beside the menu in its existing Screens folder when available." : "Unavailable: " + reason;
            _screenAvailability.messageType = available ? HelpBoxMessageType.Info : HelpBoxMessageType.Warning;
        }

        private void CreateAdditionalScreen()
        {
            try { StartDraft(MenuScreenUtility.Prepare(_screenMenu, _screenId, _screenTitle, _screenBack)); }
            catch (System.Exception error) { ShowAssetError(error); }
        }

        private void CreateTemplates()
        {
            try { StartDraft(MenuTemplateUtility.Prepare(AssetDatabase.GenerateUniqueAssetPath("Assets/_Project/UI/MenuTemplates"))); }
            catch (System.Exception error) { ShowAssetError(error); }
        }

        private void CreateOrderedSettings()
        {
            try { StartDraft(SettingsTemplateUtility.Prepare(AssetDatabase.GenerateUniqueAssetPath("Assets/_Project/UI/SettingsDemoOrdered.asset"))); }
            catch (System.Exception error) { ShowAssetError(error); }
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

        private void OnEnable()
        {
            if (!_screenMenu && Selection.activeObject is MenuAsset selected) _screenMenu = selected;
            if (!_menuTheme && Selection.activeObject is UiTheme selectedTheme) _menuTheme = selectedTheme;
            EditorApplication.playModeStateChanged += PlayModeChanged;
            EditorApplication.projectChanged += RefreshScreenCreation;
            EditorApplication.projectChanged += RefreshAssetCreation;
            Undo.undoRedoPerformed += RefreshScreenCreation;
        }
        private void PlayModeChanged(PlayModeStateChange state) { CloseDraft(); CreateGUI(); }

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
            CloseDraft();
            EditorApplication.playModeStateChanged -= PlayModeChanged;
            EditorApplication.projectChanged -= RefreshScreenCreation;
            EditorApplication.projectChanged -= RefreshAssetCreation;
            Undo.undoRedoPerformed -= RefreshScreenCreation;
            if (_registry != null) _registry.Changed -= RefreshState;
            _registry = null;
        }
    }
}
