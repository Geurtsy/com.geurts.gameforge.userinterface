// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Linq;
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
        private readonly List<ForgeAuthoringSection> _sections = new List<ForgeAuthoringSection>();
        private readonly Dictionary<string, ForgeAuthoringValidation> _validation = new Dictionary<string, ForgeAuthoringValidation>();
        private readonly Dictionary<string, bool> _guidance = new Dictionary<string, bool>();
        private readonly Button[] _tabs = new Button[2];
        private readonly Image[] _tabIcons = new Image[2];
        private VisualElement _authoringView, _guidanceView, _draftControls, _results;
        private bool _lifetimeEnded;
        private IVisualElementScheduledItem _tabRefresh;
        [Tooltip("Serialized active tab used by User Interface Window. Retain existing authored identities when changing related settings.")] [SerializeField] private int _activeTab;
        private BrickRegistry _registry;
        private UiCreationDraftView _draftView;
        private VisualElement _draftArea;
        private VisualElement _creationForms;
        [SerializeField, Tooltip("File name for a new shared Theme asset.")]
        private string _themeName = "DATA_UserInterface_SharedTheme";
        [SerializeField, Tooltip("File name for a new Menu asset.")]
        private string _menuName = "DATA_UserInterface_Menu";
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
        private string _screenId = "custom_screen";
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

        /// <summary>Rebuilds the active authoring workflow and reconnects its owned validation and controls.</summary>
        private void CreateGUI()
        {
            if (_lifetimeEnded) return;
            ReleaseView();
            var root = rootVisualElement;
            _draftView?.RemoveFromHierarchy();
            _draftView?.CriticalControls.RemoveFromHierarchy();
            root.Clear();
            ForgeEditorTheme.ApplyToolkit(root);
            var scroll = new ScrollView();
            scroll.style.flexGrow = 1;
            root.Add(scroll);
            var header = new VisualElement();
            header.AddToClassList("forge-header");
            AddLabel(header, "UI Foundations", "forge-title");
            AddLabel(header, "Version " + UserInterfaceBrick.PackageVersion + " · UI Toolkit menus and dialogs", "forge-secondary");
            root.Insert(0, header);
            var status = new VisualElement(); status.AddToClassList("forge-card"); root.Insert(1, status);
            _status = AddLabel(status, "Not checked", null);
            status.Add(new Button(RefreshState) { text = "Refresh status" });
            var navigation = new VisualElement { name = "ui-workflow-tabs" }; navigation.style.flexDirection = FlexDirection.Row; navigation.style.flexWrap = Wrap.Wrap; root.Insert(2, navigation);
            for (int index = 0; index < 2; index++)
            {
                int selected = index;
                var button = new Button(() => { _activeTab = selected; RefreshTabs(); }) { name = "ui-workflow-tab-" + index };
                button.style.flexGrow = 1; button.style.minWidth = 120; button.style.whiteSpace = WhiteSpace.Normal;
                var icon = new Image(); icon.style.width = 20; icon.style.height = 20; button.Add(icon);
                _tabs[index] = button; _tabIcons[index] = icon; navigation.Add(button);
            }
            _draftControls = new VisualElement { name = "ui-pinned-draft-controls" }; root.Insert(3, _draftControls);
            _results = new VisualElement { name = "ui-pinned-results" }; root.Insert(4, _results);
            _authoringView = new VisualElement { name = "ui-authoring-view" }; scroll.Add(_authoringView);
            _guidanceView = new VisualElement { name = "ui-guidance-view" }; scroll.Add(_guidanceView);
            _draftArea = new VisualElement();
            _authoringView.Add(_draftArea);
            if (_draftView != null) { _draftArea.Add(_draftView); _draftControls.Add(_draftView.CriticalControls); }
            _creationForms = new VisualElement();
            _creationForms.SetEnabled(_draftView == null);
            _authoringView.Add(_creationForms);
            var setup = Card(_creationForms, "Set up a host");
            AddLabel(setup, "Prepare and edit the template drafts, click Create assets, then drag UI_UserInterface_MenuHost.prefab into your test scene. Mouse and keyboard use the Input System UI actions.", null);
            AddLabel(setup, "Edit a Screen's Ordered controls list to add buttons, toggles, sliders, dropdowns and headings. Set captions, defaults, choices and slider ranges, then optionally assign Action or Bool/Float/String Value assets. Use scene listeners' typed UnityEvents to connect existing game behavior. Advanced layouts use Unity UI Builder.", null);
            AddLabel(setup, "Select Theme to set shared color/font roles and exactly which options players may choose. Source asset edits during Play save automatically; player Appearance choices save separately. The game owns pause behavior.", null);
            var create = new Button(CreateTemplates) { text = "Prepare editable menu templates" };
            create.AddToClassList("forge-primary");
            create.SetEnabled(MenuTemplateUtility.CanPrepare(TemplatePath(), out _));
            setup.Add(create);
            AddLabel(setup, "Create templates in Edit Mode. Existing source assets remain editable during Play and show automatic save status in their Inspectors.", "forge-secondary");
            CreateAssetSection(_creationForms);
            CreateScreenSection(_creationForms);
            var adoption = Card(_creationForms, "Use ordered Settings in an existing menu");
            AddLabel(adoption, "Create a new Settings screen, then open your Menu asset and replace only its existing settings entry in Screens with the new asset. Keep one settings id in that list. Existing screens and UXML are retained; this action does not convert or overwrite them.", null);
            var createSettings = new Button(CreateOrderedSettings) { text = "Prepare ordered Settings screen" };
            bool canCreateSettings = SettingsTemplateUtility.CanPrepare(SettingsPath(), out _);
            createSettings.SetEnabled(canCreateSettings);
            adoption.Add(createSettings);
            AddLabel(adoption, EditorApplication.isPlayingOrWillChangePlaymode ? "Unavailable during Play. Stop Play to create a new Settings asset." :
                !AssetDatabase.IsValidFolder("Assets/_Project/UI") ? "Prepare editable menu templates, then Create assets to establish the project UI folder." :
                "The new Settings demo uses view-local values and Reset Demo. Nothing is saved as a player preference or applied to real game settings.", "forge-secondary");
            var sample = Card(_guidanceView, "Main menu and pause menu sample");
            AddLabel(sample, "The templates include Main, Pause, an ordered Settings demo, a reusable Controls example, return and Quit confirmations, plus shared Appearance. Controls example uses shared value channels and an unconnected button hook; it changes no real settings. Settings rows and defaults are editable in its Screen asset; demo values remain local to the open view. Legacy Settings UXML remains supported. Start, Continue and Restart require game callbacks; Quit exits built players and is ignored in the Editor. No Audio, Settings, Save/Load, Scene Loading or Diagnostics brick is required.", null);
            AddPackageAction(sample, "Open package and Samples", () => UnityEditor.PackageManager.UI.Window.Open(UserInterfaceBrick.PackageId));
            var settings = Card(_guidanceView, "Lifecycle and preferences");
            AddLabel(settings, "God is the only required Geurts brick. Use Game Forge God for Enable/Disable, maximum navigation depth and optional navigation logging. Diagnostics can capture logs through God when available.", null);
            AddPackageAction(settings, "Open Game Forge God", BrickManagerWindow.Open);
            RefreshState();
            RefreshTabs();
        }

        /// <summary>Builds the Menu and Theme authoring controls and their explicit draft actions.</summary>
        /// <param name="parent">The UI container receiving the new elements.</param>
        private void CreateAssetSection(VisualElement parent)
        {
            var section = Card(parent, "Create a Menu and Theme");
            AddLabel(section, "Name and prepare a shared Theme, then prepare a Menu using that saved Theme or an existing one. Edit each draft before creating files. Suggested names use DATA_UserInterface_Description. Existing custom API names and authored assets remain supported. Only the necessary project UI folders are created when missing.", null);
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
            _results.Add(_assetResult);
            AddLabel(section, "New Menus start empty. Add screens below, then set Initial Screen Id in the Menu Inspector to the first screen's id. Assign the Menu to your UI host. For a complete working example, use Prepare editable menu templates above.", "forge-secondary");
            RefreshAssetCreation();
        }

        /// <summary>Checks current Menu and Theme draft eligibility and updates the action controls.</summary>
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
            _menuAvailability.messageType = menuReady ? HelpBoxMessageType.Info : HelpBoxMessageType.Warning; Invalidate();
        }

        /// <summary>Opens a reviewed theme draft when the entered name passes admission.</summary>
        private void CreateNamedTheme()
        {
            if (!MenuThemeUtility.CanCreateTheme(_themeName, out _, out string reason)) { ShowAdmission(reason); return; }
            try { StartDraft(MenuThemeUtility.PrepareTheme(_themeName)); }
            catch (System.Exception error) { ShowAssetError(error); }
        }

        /// <summary>Opens a reviewed menu draft using the explicitly selected theme.</summary>
        private void CreateNamedMenu()
        {
            if (!MenuThemeUtility.CanCreateMenu(_menuName, _menuTheme, out _, out string reason)) { ShowAdmission(reason); return; }
            try { StartDraft(MenuThemeUtility.PrepareMenu(_menuName, _menuTheme)); }
            catch (System.Exception error) { ShowAssetError(error); }
        }

        /// <summary>Opens the single owned creation draft and rejects a competing draft.</summary>
        /// <param name="draft">The owning draft for the proposed assets.</param>
        private void StartDraft(UiCreationDraft draft)
        {
            if (_draftView != null) { draft.Dispose(); throw new System.InvalidOperationException("Create or cancel the current draft first."); }
            try { _draftView = new UiCreationDraftView(draft, CompleteDraft, CancelDraft); }
            catch { draft.Dispose(); throw; }
            _draftView.Changed += DraftChanged; _draftArea.Add(_draftView); _draftControls.Add(_draftView.CriticalControls); _activeTab = 0; Invalidate();
            RefreshTabs();
            _creationForms.SetEnabled(false);
            _status.text = "Draft ready: expand assets to edit them, then Create assets or Cancel draft. No files have been created.";
            rootVisualElement.Q<ScrollView>().scrollOffset = Vector2.zero;
        }

        /// <summary>Connects the created asset to the correct form and releases the completed draft.</summary>
        /// <param name="created">The asset returned by completed draft creation.</param>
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

        /// <summary>Discards the current draft and updates the form feedback.</summary>
        private void CancelDraft()
        {
            CloseDraft();
            _status.text = "Draft closed. Unsaved draft objects were discarded; any files already created by a failed attempt were retained.";
        }

        /// <summary>Detaches callbacks and disposes the draft editor and its temporary state.</summary>
        private void CloseDraft()
        {
            if (_draftView != null) { _draftView.Changed -= DraftChanged; _draftView.Dispose(); }
            _draftView = null;
            _creationForms?.SetEnabled(true); Invalidate();
        }
        /// <summary>Selects the created source and explains its next supported authoring step.</summary>
        /// <param name="asset">The owned UI source whose saved or validation state is being observed.</param>
        /// <param name="nextStep">The contextual follow-up shown after creation.</param>
        private void ShowCreatedAsset(UiAuthoringAsset asset, string nextStep)
        {
            Selection.activeObject = asset;
            EditorGUIUtility.PingObject(asset);
            _assetResult.text = "Complete: created " + AssetDatabase.GetAssetPath(asset) + ". " + nextStep;
            _assetResult.messageType = HelpBoxMessageType.Info;
            _assetResult.style.display = DisplayStyle.Flex;
        }

        /// <summary>Shows an actionable admission failure without starting a draft.</summary>
        /// <param name="reason">The explanatory reason shown beside the affected control.</param>
        private void ShowAdmission(string reason)
        {
            _assetResult.text = "Unavailable: " + reason; _assetResult.messageType = HelpBoxMessageType.Warning;
            _assetResult.style.display = DisplayStyle.Flex; Invalidate();
        }

        /// <summary>Reports an unexpected authoring failure in the existing result and logging routes.</summary>
        /// <param name="error">The exception raised by the explicit action.</param>
        private void ShowAssetError(System.Exception error)
        {
            _assetResult.text = "Failed: " + error.Message;
            _assetResult.messageType = HelpBoxMessageType.Error;
            _assetResult.style.display = DisplayStyle.Flex;
            ForgeLog.Exception(error, null, "UserInterface");
        }

        /// <summary>Builds the screen authoring form and its owner and identity controls.</summary>
        /// <param name="parent">The UI container receiving the new elements.</param>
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
            _results.Add(_screenResult);
            AddLabel(section, "To open the new screen, add a button on a caller screen with Open Screen or Open Popup and set Target Screen to its id. Creation does not add navigation buttons or change the initial/pause screen. Undo removes the new menu entry and keeps the screen asset.", "forge-secondary");
            RefreshScreenCreation();
        }

        /// <summary>Updates screen creation eligibility and the reason an action is unavailable.</summary>
        private void RefreshScreenCreation()
        {
            if (_createScreen == null || _screenAvailability == null) return;
            bool available = MenuScreenUtility.CanCreate(_screenMenu, _screenId, _screenTitle, out string reason);
            _createScreen.SetEnabled(available);
            _screenAvailability.text = available ? "Ready. Saves only the selected menu and the new screen, beside the menu in its existing Screens folder when available." : "Unavailable: " + reason;
            _screenAvailability.messageType = available ? HelpBoxMessageType.Info : HelpBoxMessageType.Warning; Invalidate();
        }

        /// <summary>Opens a new screen draft only when the selected menu and identity pass admission.</summary>
        private void CreateAdditionalScreen()
        {
            if (!MenuScreenUtility.CanCreate(_screenMenu, _screenId, _screenTitle, out string reason)) { ShowAdmission(reason); return; }
            try { StartDraft(MenuScreenUtility.Prepare(_screenMenu, _screenId, _screenTitle, _screenBack)); }
            catch (System.Exception error) { ShowAssetError(error); }
        }

        /// <summary>Prepares the reviewed menu template draft at an unused project destination.</summary>
        private void CreateTemplates()
        {
            string path = TemplatePath();
            if (!MenuTemplateUtility.CanPrepare(path, out string reason)) { ShowAdmission(reason); return; }
            try { StartDraft(MenuTemplateUtility.Prepare(path)); }
            catch (System.Exception error) { ShowAssetError(error); }
        }

        /// <summary>Prepares the ordered Settings screen draft at an unused project destination.</summary>
        private void CreateOrderedSettings()
        {
            string path = SettingsPath();
            if (!SettingsTemplateUtility.CanPrepare(path, out string reason)) { ShowAdmission(reason); return; }
            try { StartDraft(SettingsTemplateUtility.Prepare(path)); }
            catch (System.Exception error) { ShowAssetError(error); }
        }
        /// <summary>Chooses an unused folder beside the project&#x27;s User Interface assets.</summary>
        /// <returns>The menu template draft&#x27;s folder.</returns>
        private static string TemplatePath() => AssetDatabase.GenerateUniqueAssetPath("Assets/_Project/UI/MenuTemplates");
        /// <summary>Chooses an unused data asset destination for the ordered Settings screen.</summary>
        /// <returns>The proposed Settings screen path.</returns>
        private static string SettingsPath() => UiAssetNaming.Unique("Assets/_Project/UI", "DATA", "SettingsDemoOrderedScreen", ".asset");
        /// <summary>Adds an explicit package action only when the standalone window owns package controls.</summary>
        /// <param name="parent">The UI container receiving the new elements.</param>
        /// <param name="title">The displayed workflow or screen title.</param>
        /// <param name="action">The callback executed by this control or ownership token.</param>
        private void AddPackageAction(VisualElement parent, string title, Action action)
        {
            if ((hideFlags & HideFlags.HideAndDontSave) == HideFlags.HideAndDontSave) return;
            var button = new Button(action) { text = title }; button.AddToClassList("forge-package-management"); parent.Add(button);
        }
        /// <summary>Routes a workflow section to its current source and admission checks.</summary>
        /// <param name="title">The displayed workflow or screen title.</param>
        /// <returns>The read-only findings for the selected workflow section.</returns>
        private IEnumerable<ForgeAuthoringObjectResult> EvaluateSection(string title)
        {
            if (title == "Set up a host")
            {
                bool ready = MenuTemplateUtility.CanPrepare(TemplatePath(), out string reason);
                yield return Admission("Menu template destination", ready, reason);
                yield return new ForgeAuthoringObjectResult("Template host", FORGE_AUTHORING_STATE.NOT_CHECKED, detail: "Preparation checks paths only. Native layout admission runs on Create; callbacks and physical input require separate acceptance."); yield break;
            }
            if (title == "Use ordered Settings in an existing menu")
            {
                bool ready = SettingsTemplateUtility.CanPrepare(SettingsPath(), out string reason);
                yield return Admission("Ordered Settings screen destination", ready, reason);
                yield return new ForgeAuthoringObjectResult("Menu adoption", FORGE_AUTHORING_STATE.NOT_CHECKED, detail: "You explicitly select the saved screen in your Menu. This check does not replace menu references or apply game settings."); yield break;
            }
            if (title == "Create a Menu and Theme")
            {
                bool theme = MenuThemeUtility.CanCreateTheme(_themeName, out _, out string themeReason);
                yield return Admission("Theme destination", theme, themeReason);
                bool menu = MenuThemeUtility.CanCreateMenu(_menuName, _menuTheme, out _, out string menuReason);
                yield return Admission("Menu destination", menu, menuReason); yield break;
            }
            if (title == "Add screens to a menu")
            {
                bool ready = MenuScreenUtility.CanCreate(_screenMenu, _screenId, _screenTitle, out string reason);
                yield return Admission("Selected menu / screen destination", ready, reason); yield break;
            }
            yield return new ForgeAuthoringObjectResult(title, FORGE_AUTHORING_STATE.NOT_CHECKED, detail: "Guidance only. Native host, callback, input and player behavior require separate operation acceptance.");
        }
        /// <summary>Reports current authoring eligibility including busy or Play Mode restrictions.</summary>
        /// <param name="owner">The object or workflow whose state is being reported.</param>
        /// <param name="ready">Whether the underlying authoring admission accepted this action.</param>
        /// <param name="reason">The explanatory reason shown beside the affected control.</param>
        /// <returns>The result shown beside its owning workflow.</returns>
        private static ForgeAuthoringObjectResult Admission(string owner, bool ready, string reason)
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
                return new ForgeAuthoringObjectResult(owner, FORGE_AUTHORING_STATE.UNAVAILABLE, detail: reason ?? "Create in Edit Mode after compilation/import completes.");
            return new ForgeAuthoringObjectResult(owner, FORGE_AUTHORING_STATE.CHECKED, ready ? Array.Empty<ForgeAuthoringFinding>() : new[] { new ForgeAuthoringFinding("", "Creation", reason) });
        }
        /// <summary>Invalidates dependent workflow findings after the open draft changes.</summary>
        private void DraftChanged() { Invalidate(); }
        /// <summary>Queues one refresh for inactive tabs after validation changes.</summary>
        private void ScheduleTabs()
        {
            if (_lifetimeEnded || _tabRefresh != null) return;
            _tabRefresh = rootVisualElement.schedule.Execute(() => { _tabRefresh = null; if (!_lifetimeEnded) RefreshTabs(); });
        }
        /// <summary>Invalidates owned workflow findings and schedules navigation updates.</summary>
        private void Invalidate()
        {
            if (_lifetimeEnded) return;
            foreach (var cache in _validation.Values) cache.Invalidate();
            foreach (var section in _sections) section.Refresh();
            RefreshTabs();
        }
        /// <summary>Updates tab availability and severity from current section summaries.</summary>
        private void RefreshTabs()
        {
            if (_lifetimeEnded || _tabs[0] == null || _authoringView == null) return;
            for (int index = 0; index < 2; index++)
            {
                var results = _validation.Where(entry => _guidance[entry.Key] == (index == 1)).SelectMany(entry => entry.Value.Results).ToList();
                if (index == 0 && _draftView != null) results.AddRange(_draftView.Results);
                using (var summary = new ForgeAuthoringValidation(() => results))
                {
                    var status = summary.Summary(); _tabs[index].text = (index == 0 ? "Authoring" : "Guidance") + " — " + status.Text;
                    _tabIcons[index].image = ForgeAuthoringPresentation.Icon(status.Severity);
                }
            }
            _activeTab = Mathf.Clamp(_activeTab, 0, 1);
            _authoringView.style.display = _activeTab == 0 ? DisplayStyle.Flex : DisplayStyle.None;
            _guidanceView.style.display = _activeTab == 1 ? DisplayStyle.Flex : DisplayStyle.None;
        }
        /// <summary>Cancels scheduled refresh work and releases authoring sections and validation caches.</summary>
        private void ReleaseView()
        {
            _tabRefresh?.Pause(); _tabRefresh = null;
            foreach (var section in _sections) section.Dispose(); _sections.Clear();
            foreach (var cache in _validation.Values) cache.Dispose(); _validation.Clear(); _guidance.Clear();
        }
        /// <summary>Ends this window lifetime and releases the draft and view resources.</summary>
        private void ReleaseResources() { _lifetimeEnded = true; CloseDraft(); ReleaseView(); }
        /// <summary>Creates a collapsible workflow card with its own shared validation cache.</summary>
        /// <param name="parent">The UI container receiving the new elements.</param>
        /// <param name="title">The displayed workflow or screen title.</param>
        /// <returns>The card&#x27;s controls container.</returns>
        private VisualElement Card(VisualElement parent, string title)
        {
            var cache = new ForgeAuthoringValidation(() => EvaluateSection(title)); _validation[title] = cache;
            cache.Invalidated += ScheduleTabs;
            _guidance[title] = parent == _guidanceView;
            var section = new ForgeAuthoringSection(title, "", cache, false, "Geurts.UserInterface." + title); _sections.Add(section);
            parent.Add(section.Root); return section.Controls;
        }

        /// <summary>Adds a label with the given shared style to the selected container.</summary>
        /// <param name="parent">The UI container receiving the new elements.</param>
        /// <param name="text">The label copy shown in the workflow.</param>
        /// <param name="className">The shared style class assigned to the label.</param>
        /// <returns>The attached label.</returns>
        private static Label AddLabel(VisualElement parent, string text, string className)
        {
            var label = new Label(text);
            label.style.whiteSpace = WhiteSpace.Normal;
            label.style.marginBottom = 8;
            if (className != null) label.AddToClassList(className);
            parent.Add(label);
            return label;
        }

        /// <summary>Restores the selected menu and registers window lifetime and Editor context observers.</summary>
        private void OnEnable()
        {
            if (!_screenMenu && Selection.activeObject is MenuAsset selected) _screenMenu = selected;
            if (!_menuTheme && Selection.activeObject is UiTheme selectedTheme) _menuTheme = selectedTheme;
            _lifetimeEnded = false;
            AssemblyReloadEvents.beforeAssemblyReload += ReleaseResources; EditorApplication.quitting += ReleaseResources;
            EditorApplication.playModeStateChanged += PlayModeChanged;
            EditorApplication.projectChanged += RefreshScreenCreation;
            EditorApplication.projectChanged += RefreshAssetCreation;
            Undo.undoRedoPerformed += RefreshScreenCreation;
            Undo.undoRedoPerformed += RefreshAssetCreation;
        }
        /// <summary>Releases the draft and rebuilds the window for the new Play Mode state.</summary>
        /// <param name="state">The current Editor Play Mode transition.</param>
        private void PlayModeChanged(PlayModeStateChange state) { CloseDraft(); CreateGUI(); }

        /// <summary>Reconnects registry observations and updates available Editor actions.</summary>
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

        /// <summary>Releases the view and unsubscribes from Editor and registry events on close.</summary>
        private void OnDisable()
        {
            ReleaseResources();
            AssemblyReloadEvents.beforeAssemblyReload -= ReleaseResources; EditorApplication.quitting -= ReleaseResources;
            EditorApplication.playModeStateChanged -= PlayModeChanged;
            EditorApplication.projectChanged -= RefreshScreenCreation;
            EditorApplication.projectChanged -= RefreshAssetCreation;
            Undo.undoRedoPerformed -= RefreshScreenCreation;
            Undo.undoRedoPerformed -= RefreshAssetCreation;
            if (_registry != null) _registry.Changed -= RefreshState;
            _registry = null;
        }
    }
}
