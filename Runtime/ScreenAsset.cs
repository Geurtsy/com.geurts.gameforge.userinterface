// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.UIElements;

namespace Geurts.GameForge.UserInterface
{
    public enum UI_BUTTON_ACTION { OPEN_SCREEN, OPEN_POPUP, REPLACE_SCREEN, BACK, CLOSE, CLOSE_ALL, APPEARANCE, INVOKE_ACTION }
    public enum UI_MENU_ALIGNMENT { CENTER, LEFT, RIGHT }

    /// <summary>A no-code binding from a named UXML Button to navigation or a game-owned action.</summary>
    [Serializable]
    public sealed class UiButtonBinding
    {
        [Required, Tooltip("Exact Button name in the UXML layout.")]
        public string ElementName;
        [Tooltip("Optional caption override. Empty retains UI Builder text.")]
        public string Caption;
        [Tooltip("Use the shared Accent and On Accent colors for this primary action.")]
        public bool Primary;
        [Tooltip("Operation performed by mouse click or keyboard activation.")]
        public UI_BUTTON_ACTION Action;
        [ShowIf("NeedsTarget"), Tooltip("Registered target screen id.")]
        public string TargetScreen;
        [Tooltip("Optional game action invoked after navigation succeeds, or by Invoke Action.")]
        public UiAction GameAction;
        private bool NeedsTarget => Action == UI_BUTTON_ACTION.OPEN_SCREEN || Action == UI_BUTTON_ACTION.OPEN_POPUP || Action == UI_BUTTON_ACTION.REPLACE_SCREEN;
    }

    /// <summary>Persistent UXML layout and no-code button bindings. Arrange controls using Unity UI Builder.</summary>
    [CreateAssetMenu(fileName = "UI_Screen", menuName = "Geurts Game Forge/UI Foundations/Screen")]
    public sealed class ScreenAsset : UiAuthoringAsset
    {
        [SerializeField, BoxGroup("Identity"), Required, Tooltip("Unique screen id within a host. The appearance id is reserved.")]
        private string _id;
        [SerializeField, BoxGroup("Advanced layout"), Tooltip("Optional UXML. Empty uses the shared menu building blocks. A menu-actions element receives the ordered buttons below; existing named buttons can also be bound.")]
        private VisualTreeAsset _layout;
        [SerializeField, BoxGroup("Presentation"), Tooltip("Optional game-owned USS for this screen.")]
        private StyleSheet _style;
        [SerializeField, BoxGroup("Presentation"), Tooltip("Heading shown by the shared layout or a UXML label named menu-title.")]
        private string _title = "Menu";
        [SerializeField, BoxGroup("Presentation"), TextArea, Tooltip("Body copy shown by the shared layout or a UXML label named menu-description.")]
        private string _description;
        [SerializeField, BoxGroup("Layout"), Range(240, 1200), Tooltip("Maximum menu panel width in UI points; smaller displays remain scrollable.")]
        private float _width = 460;
        [SerializeField, BoxGroup("Layout"), Tooltip("Horizontal placement of the shared menu panel.")]
        private UI_MENU_ALIGNMENT _alignment = UI_MENU_ALIGNMENT.CENTER;
        [SerializeField, BoxGroup("Layout"), Tooltip("Arrange buttons in a wrapping horizontal row instead of a column.")]
        private bool _horizontalButtons;
        [SerializeField, BoxGroup("Navigation"), Tooltip("Name of the initial focus control. Empty selects the first focusable control.")]
        private string _initialFocus;
        [SerializeField, BoxGroup("Navigation"), Tooltip("Allow Back/Cancel to close this screen. Explicit Close always remains available.")]
        private bool _dismissible = true;
        [SerializeField, BoxGroup("Buttons"), ListDrawerSettings(ShowFoldout = true), Tooltip("Connect named UXML buttons to navigation or game action assets, without custom menu code.")]
        private UiButtonBinding[] _buttons = Array.Empty<UiButtonBinding>();
        public string Id => _id;
        public VisualTreeAsset Layout => _layout;
        public string Title => _title;

        /// <summary>Changes the shared authoring layout. Editor callers own Undo and persistence.</summary>
        public void ConfigurePresentation(string title, string description, float width = 460, UI_MENU_ALIGNMENT alignment = UI_MENU_ALIGNMENT.CENTER, bool horizontalButtons = false)
        { _title = title; _description = description; _width = width; _alignment = alignment; _horizontalButtons = horizontalButtons; }

        /// <summary>Configures a new asset. Editor callers own Undo and asset persistence.</summary>
        public void Configure(string id, VisualTreeAsset layout, StyleSheet style, string initialFocus, bool dismissible, UiButtonBinding[] buttons)
        {
            _id = id; _layout = layout; _style = style; _initialFocus = initialFocus; _dismissible = dismissible;
            _buttons = buttons ?? Array.Empty<UiButtonBinding>();
        }

        /// <summary>Creates a definition with no-code bindings and per-view cleanup.</summary>
        public ScreenDefinition ToDefinition(ScreenNavigator navigator = null, UiAppearanceService appearance = null)
        {
            var lifetimes = new Dictionary<VisualElement, List<IDisposable>>();
            return new ScreenDefinition(_id, () =>
            {
                var view = _layout ? (VisualElement)_layout.CloneTree() : CreateDefaultLayout();
                view.style.flexGrow = 1;
                var baseStyle = Resources.Load<StyleSheet>("GeurtsUi/Controls");
                if (baseStyle) view.styleSheets.Add(baseStyle);
                if (_style) view.styleSheets.Add(_style);
                var title = view.Q<Label>("menu-title");
                if (title != null) title.text = _title;
                var description = view.Q<Label>("menu-description");
                if (description != null) description.text = _description;
                var panel = view.Q("menu-panel");
                if (panel != null)
                {
                    panel.style.maxWidth = Mathf.Clamp(_width, 240, 1200);
                    panel.style.alignSelf = _alignment == UI_MENU_ALIGNMENT.LEFT ? Align.FlexStart : _alignment == UI_MENU_ALIGNMENT.RIGHT ? Align.FlexEnd : Align.Center;
                }
                var actions = view.Q("menu-actions");
                if (actions != null) { actions.style.flexDirection = _horizontalButtons ? FlexDirection.Row : FlexDirection.Column; actions.style.flexWrap = _horizontalButtons ? Wrap.Wrap : Wrap.NoWrap; }
                var owned = new List<IDisposable>();
                try
                {
                    var names = new HashSet<string>(StringComparer.Ordinal);
                    foreach (var binding in _buttons ?? Array.Empty<UiButtonBinding>())
                    {
                        if (binding == null || string.IsNullOrWhiteSpace(binding.ElementName)) throw new InvalidOperationException("Each button binding needs an element name.");
                        if (!names.Add(binding.ElementName)) throw new InvalidOperationException("Duplicate button binding: " + binding.ElementName);
                        if (navigator == null) throw new InvalidOperationException("A navigator is required for configured button actions.");
                        var button = view.Q<Button>(binding.ElementName);
                        if (button == null && actions != null)
                        {
                            button = new Button { name = binding.ElementName, text = binding.Caption ?? binding.ElementName };
                            button.AddToClassList("ggf-button");
                            actions.Add(button);
                        }
                        if (button == null) throw new InvalidOperationException("Button not found in " + _id + ": " + binding.ElementName);
                        if (!string.IsNullOrEmpty(binding.Caption)) button.text = binding.Caption;
                        button.EnableInClassList("ggf-accent", binding.Primary);
                        button.EnableInClassList("ggf-on-accent", binding.Primary);
                        owned.Add(UiControls.BindButton(view, binding.ElementName, () => Execute(binding, navigator)));
                    }
                    if (appearance != null) owned.Add(appearance.Attach(view));
                    lifetimes.Add(view, owned);
                    return view;
                }
                catch { foreach (var token in owned) token.Dispose(); throw; }
            }, _initialFocus, _dismissible, view =>
            {
                if (!lifetimes.TryGetValue(view, out var owned)) return;
                lifetimes.Remove(view);
                foreach (var token in owned) token.Dispose();
            });
        }

        private static void Execute(UiButtonBinding binding, ScreenNavigator navigator)
        {
            bool success = true;
            switch (binding.Action)
            {
                case UI_BUTTON_ACTION.OPEN_SCREEN: success = navigator.Open(binding.TargetScreen); break;
                case UI_BUTTON_ACTION.OPEN_POPUP: success = navigator.OpenPopup(binding.TargetScreen); break;
                case UI_BUTTON_ACTION.REPLACE_SCREEN: success = navigator.Replace(binding.TargetScreen); break;
                case UI_BUTTON_ACTION.BACK: success = navigator.Back(); break;
                case UI_BUTTON_ACTION.CLOSE: success = navigator.Close(); break;
                case UI_BUTTON_ACTION.CLOSE_ALL: navigator.Clear(); break;
                case UI_BUTTON_ACTION.APPEARANCE: success = navigator.OpenPopup("appearance"); break;
                case UI_BUTTON_ACTION.INVOKE_ACTION: break;
                default: throw new ArgumentOutOfRangeException();
            }
            if (success && binding.GameAction) binding.GameAction.Invoke();
        }

        private static VisualElement CreateDefaultLayout()
        {
            var root = new ScrollView { name = "menu-scroll" };
            root.AddToClassList("ggf-menu"); root.AddToClassList("ggf-surface");
            var panel = new VisualElement { name = "menu-panel" };
            panel.AddToClassList("ggf-menu-panel"); panel.AddToClassList("ggf-panel");
            var title = new Label { name = "menu-title" }; title.AddToClassList("ggf-heading"); panel.Add(title);
            var description = new Label { name = "menu-description" }; description.AddToClassList("ggf-body"); panel.Add(description);
            panel.Add(new VisualElement { name = "menu-actions" }); root.Add(panel);
            return root;
        }
    }
}
