// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using Geurts.GameForge.God;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.UIElements;

namespace Geurts.GameForge.UserInterface
{
    /// <summary>Serialized button operations. Existing numeric values remain stable across package updates.</summary>
    public enum UI_BUTTON_ACTION
    {
        OPEN_SCREEN = 0, OPEN_POPUP = 1, REPLACE_SCREEN = 2, BACK = 3,
        CLOSE = 4, CLOSE_ALL = 5, APPEARANCE = 6, INVOKE_ACTION = 7,
        QUIT_APPLICATION = 8, OPEN_SETTINGS = 9, RESUME = 10, RETURN_TO_MAIN = 11,
        RESET_LOCAL_CONTROLS = 12
    }
    public enum UI_MENU_ALIGNMENT { CENTER, LEFT, RIGHT }

    /// <summary>Compatibility name for existing button authoring APIs. New screens can use UiControlBinding for every kind.</summary>
    [Serializable]
    public sealed class UiButtonBinding : UiControlBinding { }

    /// <summary>Persistent ordered menu controls and optional UXML layout. Game callbacks and setting persistence are explicitly wired.</summary>
    [CreateAssetMenu(fileName = "DATA_UserInterface_Screen", menuName = "Geurts Game Forge/UI Foundations/Screen")]
    public sealed class ScreenAsset : UiAuthoringAsset
    {
        [SerializeField, ForgeSection("Identity"), BoxGroup("Identity/Values", false), Required, Tooltip("Unique screen id within a host. The appearance id is reserved.")]
        private string _id;
        [SerializeField, ForgeSection("Advanced layout"), BoxGroup("Advanced layout/Values", false), Tooltip("Optional UXML. Empty uses shared building blocks. menu-actions receives the ordered controls; existing named controls can also be bound.")]
        private VisualTreeAsset _layout;
        [SerializeField, ForgeSection("Presentation"), BoxGroup("Presentation/Values", false), Tooltip("Optional game-owned USS for this screen.")]
        private StyleSheet _style;
        [SerializeField, ForgeSection("Presentation"), BoxGroup("Presentation/Values", false), Tooltip("Heading shown by the shared layout or a UXML label named menu-title.")]
        private string _title = "Menu";
        [SerializeField, ForgeSection("Presentation"), BoxGroup("Presentation/Values", false), TextArea, Tooltip("Body copy shown by the shared layout or a UXML label named menu-description.")]
        private string _description;
        [SerializeField, ForgeSection("Layout"), BoxGroup("Layout/Values", false), Range(240, 1200), Tooltip("Maximum menu panel width in UI points; smaller displays remain scrollable.")]
        private float _width = 460;
        [SerializeField, ForgeSection("Layout"), BoxGroup("Layout/Values", false), Tooltip("Horizontal placement of the shared menu panel.")]
        private UI_MENU_ALIGNMENT _alignment = UI_MENU_ALIGNMENT.CENTER;
        [SerializeField, ForgeSection("Layout"), BoxGroup("Layout/Values", false), LabelText("Horizontal controls"), Tooltip("Arrange controls in a wrapping horizontal row instead of a column. Section headings occupy a full row.")]
        private bool _horizontalButtons;
        [SerializeField, ForgeSection("Navigation"), BoxGroup("Navigation/Values", false), Tooltip("Name of the initial focus control. Empty selects the first focusable control.")]
        private string _initialFocus;
        [SerializeField, ForgeSection("Navigation"), BoxGroup("Navigation/Values", false), Tooltip("Allow Back/Cancel to close this screen. Explicit Close always remains available.")]
        private bool _dismissible = true;
        // Retain the serialized field and inherited button field names so existing inline assets remain compatible.
        [SerializeField, ForgeSection("Controls"), BoxGroup("Controls/Values", false), LabelText("Ordered controls"), ListDrawerSettings(ShowFoldout = true), Tooltip("Reorder buttons, toggles, sliders, dropdowns and headings. Bind matching UXML names or generate missing controls in menu-actions.")]
        private UiControlBinding[] _buttons = Array.Empty<UiControlBinding>();
        public string Id => _id;
        public VisualTreeAsset Layout => _layout;
        public string Title => _title;
        /// <summary>Returns a copy of the ordered array; its binding objects remain authored configuration.</summary>
        public UiControlBinding[] Controls => _buttons == null ? Array.Empty<UiControlBinding>() : (UiControlBinding[])_buttons.Clone();

        /// <summary>Changes the shared authoring layout. Editor callers own Undo and persistence.</summary>
        /// <param name="title">Caller-supplied string input selecting the title for this operation.</param>
        /// <param name="description">Caller-supplied string input selecting the description for this operation.</param>
        /// <param name="width">Caller-supplied float input selecting the width for this operation.</param>
        /// <param name="alignment">Caller-supplied UI_MENU_ALIGNMENT input selecting the alignment for this operation.</param>
        /// <param name="horizontalButtons">Caller-supplied bool input selecting the horizontal buttons for this operation.</param>
        public void ConfigurePresentation(string title, string description, float width = 460, UI_MENU_ALIGNMENT alignment = UI_MENU_ALIGNMENT.CENTER, bool horizontalButtons = false)
        { _title = title; _description = description; _width = width; _alignment = alignment; _horizontalButtons = horizontalButtons; }

        /// <summary>Configures a new asset. Editor callers own Undo and asset persistence.</summary>
        /// <param name="id">Stable identity selecting the requested owner, definition or authored route; existing saved identities are retained.</param>
        /// <param name="layout">Caller-supplied VisualTreeAsset input selecting the layout for this operation.</param>
        /// <param name="style">Caller-supplied StyleSheet input selecting the style for this operation.</param>
        /// <param name="initialFocus">Caller-supplied string input selecting the initial focus for this operation.</param>
        /// <param name="dismissible">Caller-supplied bool input selecting the dismissible for this operation.</param>
        /// <param name="buttons">Caller-supplied UiButtonBinding[] input selecting the buttons for this operation.</param>
        public void Configure(string id, VisualTreeAsset layout, StyleSheet style, string initialFocus, bool dismissible, UiButtonBinding[] buttons)
            => ConfigureControls(id, layout, style, initialFocus, dismissible, buttons);

        /// <summary>Configures ordered native controls and headings. Editor callers own Undo and source-asset persistence.</summary>
        /// <param name="id">Registered screen identity.</param>
        /// <param name="layout">Optional UXML with named controls or a menu-actions generation container.</param>
        /// <param name="style">Optional screen stylesheet.</param>
        /// <param name="initialFocus">Optional name of an interactive control.</param>
        /// <param name="dismissible">Whether Back can dismiss the view.</param>
        /// <param name="controls">Ordered controls; the supplied array is copied.</param>
        public void ConfigureControls(string id, VisualTreeAsset layout, StyleSheet style, string initialFocus, bool dismissible, UiControlBinding[] controls)
        {
            _id = id; _layout = layout; _style = style; _initialFocus = initialFocus; _dismissible = dismissible;
            // Always normalize to a base array; callers may supply a covariant legacy UiButtonBinding array.
            _buttons = new UiControlBinding[controls?.Length ?? 0];
            if (controls != null) Array.Copy(controls, _buttons, controls.Length);
        }

        /// <summary>Creates a definition with no-code bindings and per-view cleanup.</summary>
        /// <param name="navigator">Caller-supplied ScreenNavigator input selecting the navigator for this operation.</param>
        /// <param name="appearance">Caller-supplied UiAppearanceService input selecting the appearance for this operation.</param>
        /// <returns>The ScreenDefinition result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public ScreenDefinition ToDefinition(ScreenNavigator navigator = null, UiAppearanceService appearance = null)
            => ToDefinition(navigator, appearance, Application.Quit);

        /// <summary>Creates a definition with an instance-owned exit request callback for platform integration or safe tests.</summary>
        /// <param name="navigator">Navigator used by the authored buttons.</param>
        /// <param name="appearance">Optional shared appearance service.</param>
        /// <param name="quitApplication">Called after the optional Quit hook. The default overload uses Application.Quit, which Unity ignores in the Editor.</param>
        /// <returns>A definition that owns and releases each view's button callbacks.</returns>
        public ScreenDefinition ToDefinition(ScreenNavigator navigator, UiAppearanceService appearance, Action quitApplication)
        {
            if (quitApplication == null) throw new ArgumentNullException(nameof(quitApplication));
            var lifetimes = new Dictionary<VisualElement, ViewBindings>();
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
                var owned = new ViewBindings();
                try
                {
                    var names = new HashSet<string>(StringComparer.Ordinal);
                    foreach (var binding in _buttons ?? Array.Empty<UiControlBinding>())
                    {
                        if (binding == null || string.IsNullOrWhiteSpace(binding.ElementName)) throw new InvalidOperationException("Each control binding needs an element name.");
                        if (!names.Add(binding.ElementName)) throw new InvalidOperationException("Duplicate control binding: " + binding.ElementName);
                        BindControl(view, actions, binding, navigator, quitApplication, owned);
                    }
                    if (appearance != null) owned.Add(appearance.Attach(view));
                    lifetimes.Add(view, owned);
                    return view;
                }
                catch { owned.Dispose(); throw; }
            }, _initialFocus, _dismissible, view =>
            {
                if (!lifetimes.TryGetValue(view, out var owned)) return;
                lifetimes.Remove(view);
                owned.Dispose();
            });
        }

        /// <summary>Binds an authored control or creates its supported native equivalent and records its owned cleanup.</summary>
        /// <param name="view">The current menu root.</param>
        /// <param name="actions">The optional parent for controls generated from bindings.</param>
        /// <param name="binding">The authored control configuration.</param>
        /// <param name="navigator">The navigator handling button actions.</param>
        /// <param name="quitApplication">The caller's quit operation.</param>
        /// <param name="owned">The subscriptions and view-local resets for this view.</param>
        private void BindControl(VisualElement view, VisualElement actions, UiControlBinding binding,
            ScreenNavigator navigator, Action quitApplication, ViewBindings owned)
        {
            VisualElement element = null;
            FindNamed(view, binding.ElementName, ref element);
            bool generated = element == null;
            if (generated && actions == null) throw new InvalidOperationException("Control not found in " + _id + ": " + binding.ElementName + ". Add it to UXML or provide menu-actions.");
            string caption = string.IsNullOrEmpty(binding.Caption) ? binding.ElementName : binding.Caption;
            switch (binding.Kind)
            {
                case UI_CONTROL_KIND.SETTING:
                {
                    var slot = generated ? new VisualElement { name = binding.ElementName } : element;
                    if (generated) actions.Add(slot);
                    var reference = binding.SettingReference as Geurts.GameForge.God.IForgeSettingReference;
                    if (binding.SettingReference != null && reference == null) throw new InvalidOperationException("Setting Reference must implement IForgeSettingReference.");
                    string id = reference?.Id ?? binding.SettingId;
                    if (!Geurts.GameForge.God.ForgeSettingDescriptor.ValidId(id)) throw new InvalidOperationException("Assign an owner-qualified setting identity for " + binding.ElementName);
                    owned.Add(new UiSettingsSlot(slot, id));
                    break;
                }
                case UI_CONTROL_KIND.BUTTON:
                {
                    if (navigator == null) throw new InvalidOperationException("A navigator is required for configured button actions.");
                    var button = generated ? new Button { name = binding.ElementName, text = caption } : RequireType<Button>(element, binding);
                    button.AddToClassList("ggf-button");
                    if (!string.IsNullOrEmpty(binding.Caption)) button.text = binding.Caption;
                    button.EnableInClassList("ggf-accent", binding.Primary);
                    button.EnableInClassList("ggf-on-accent", binding.Primary);
                    if (generated) actions.Add(button);
                    owned.Add(UiControls.BindButton(view, binding.ElementName, () =>
                    { if (!owned.IsDisposed) Execute(binding, navigator, quitApplication, owned); }));
                    break;
                }
                case UI_CONTROL_KIND.TOGGLE:
                {
                    var toggle = generated ? new Toggle(caption) { name = binding.ElementName } : RequireType<Toggle>(element, binding);
                    if (!string.IsNullOrEmpty(binding.Caption)) toggle.label = binding.Caption;
                    toggle.AddToClassList("ggf-menu-field");
                    var channel = binding.ToggleValue;
                    bool initial = binding.ToggleDefault;
                    toggle.SetValueWithoutNotify(channel ? channel.Value : initial);
                    if (generated) actions.Add(toggle);
                    if (channel)
                    {
                        void Sync(bool value) { if (!owned.IsDisposed && navigator?.IsDisposed != true) toggle.SetValueWithoutNotify(value); }
                        channel.ValueChanged += Sync;
                        owned.Add(new CallbackRelease(() => channel.ValueChanged -= Sync));
                        owned.Add(UiControls.BindToggle(view, binding.ElementName, value =>
                        { if (!owned.IsDisposed && navigator?.IsDisposed != true && channel) channel.SubmitValue(value); }));
                    }
                    else owned.AddLocalReset(() => toggle.SetValueWithoutNotify(initial));
                    break;
                }
                case UI_CONTROL_KIND.SLIDER:
                {
                    float minimum = binding.SliderMinimum, maximum = binding.SliderMaximum, initial = binding.SliderDefault;
                    if (!UiControlBinding.HasValidSliderLimits(minimum, maximum))
                        throw new InvalidOperationException("Slider " + binding.ElementName + " requires finite limits with minimum smaller than maximum.");
                    var channel = binding.SliderValue;
                    if (!channel && !UiControlBinding.HasValidSliderDefault(initial, minimum, maximum))
                        throw new InvalidOperationException("Slider " + binding.ElementName + " requires a finite default within its limits.");
                    var slider = generated ? new Slider(caption, minimum, maximum) { name = binding.ElementName } : RequireType<Slider>(element, binding);
                    if (!string.IsNullOrEmpty(binding.Caption)) slider.label = binding.Caption;
                    slider.lowValue = minimum; slider.highValue = maximum;
                    slider.showInputField = binding.SliderShowInputField;
                    slider.AddToClassList("ggf-menu-field");
                    slider.SetValueWithoutNotify(Mathf.Clamp(channel ? channel.Value : initial, minimum, maximum));
                    if (generated) actions.Add(slider);
                    if (channel)
                    {
                        void Sync(float value)
                        { if (!owned.IsDisposed && navigator?.IsDisposed != true) slider.SetValueWithoutNotify(Mathf.Clamp(value, minimum, maximum)); }
                        channel.ValueChanged += Sync;
                        owned.Add(new CallbackRelease(() => channel.ValueChanged -= Sync));
                        owned.Add(UiControls.BindSlider(view, binding.ElementName, value =>
                        { if (!owned.IsDisposed && navigator?.IsDisposed != true && channel) channel.SubmitValue(Mathf.Clamp(value, minimum, maximum)); }));
                    }
                    else owned.AddLocalReset(() => slider.SetValueWithoutNotify(initial));
                    break;
                }
                case UI_CONTROL_KIND.DROPDOWN:
                {
                    if (!UiControlBinding.HasValidDropdownChoices(binding.DropdownChoices))
                        throw new InvalidOperationException("Dropdown " + binding.ElementName + " requires nonempty, unique choices.");
                    var choices = new List<string>(binding.DropdownChoices);
                    var channel = binding.DropdownValue;
                    string initial = binding.DropdownDefault;
                    if (!channel && !UiControlBinding.HasValidDropdownDefault(initial, binding.DropdownChoices))
                        throw new InvalidOperationException("Dropdown " + binding.ElementName + " requires a default included in its choices.");
                    var dropdown = generated ? new DropdownField { name = binding.ElementName, label = caption } : RequireType<DropdownField>(element, binding);
                    if (!string.IsNullOrEmpty(binding.Caption)) dropdown.label = binding.Caption;
                    dropdown.choices = new List<string>(choices);
                    dropdown.AddToClassList("ggf-menu-field");
                    if (channel)
                    {
                        // Keep the unknown raw value so explicitly choosing the visible fallback still changes the value.
                        var previousFormatter = dropdown.formatSelectedValueCallback;
                        Func<string, string> formatSelection = value =>
                        {
                            string display = choices.Contains(value) ? value : choices[0];
                            return previousFormatter != null ? previousFormatter(display) : display;
                        };
                        dropdown.formatSelectedValueCallback = formatSelection;
                        owned.Add(new CallbackRelease(() =>
                        {
                            if (ReferenceEquals(dropdown.formatSelectedValueCallback, formatSelection))
                                dropdown.formatSelectedValueCallback = previousFormatter;
                        }));
                    }
                    dropdown.SetValueWithoutNotify(channel ? channel.Value : initial);
                    if (generated) actions.Add(dropdown);
                    if (channel)
                    {
                        void Sync(string value)
                        { if (!owned.IsDisposed && navigator?.IsDisposed != true) dropdown.SetValueWithoutNotify(value); }
                        channel.ValueChanged += Sync;
                        owned.Add(new CallbackRelease(() => channel.ValueChanged -= Sync));
                        owned.Add(UiControls.BindDropdown(view, binding.ElementName, value =>
                        {
                            if (owned.IsDisposed || navigator?.IsDisposed == true || !channel) return;
                            if (choices.Contains(value)) channel.SubmitValue(value);
                            else dropdown.SetValueWithoutNotify(channel.Value);
                        }));
                    }
                    else owned.AddLocalReset(() => dropdown.SetValueWithoutNotify(initial));
                    break;
                }
                case UI_CONTROL_KIND.HEADING:
                {
                    var heading = generated ? new Label(caption) { name = binding.ElementName } : RequireType<Label>(element, binding);
                    if (!string.IsNullOrEmpty(binding.Caption)) heading.text = binding.Caption;
                    heading.focusable = false; heading.tabIndex = -1;
                    heading.AddToClassList("ggf-heading"); heading.AddToClassList("ggf-section-heading");
                    if (_horizontalButtons) { heading.style.width = Length.Percent(100); heading.style.flexShrink = 0; }
                    if (generated) actions.Add(heading);
                    break;
                }
                default: throw new InvalidOperationException("Unknown control kind for " + binding.ElementName + ".");
            }
        }

        /// <summary>Requires a native layout control to match its authored binding.</summary>
        /// <param name="element">The element found in the native layout.</param>
        /// <param name="binding">The control configuration identifying the expected element.</param>
        /// <typeparam name="T">The expected UI Toolkit element type.</typeparam>
        /// <returns>The element cast to its required type.</returns>
        private static T RequireType<T>(VisualElement element, UiControlBinding binding) where T : VisualElement
            => element as T ?? throw new InvalidOperationException("Control " + binding.ElementName + " must be a " + typeof(T).Name + ", but the UXML contains " + element.GetType().Name + ".");

        /// <summary>Checks an explicitly created native layout tree without reading channels, subscribing callbacks or constructing runtime navigation. Creating the tree remains an explicit operation.</summary>
        /// <param name="view">Caller-supplied VisualElement input selecting the view for this operation.</param>
        /// <returns>The IReadOnlyList&lt;string&gt; result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public IReadOnlyList<string> ValidateLayoutTree(VisualElement view)
        {
            if (view == null) throw new ArgumentNullException(nameof(view));
            var errors = new List<string>(); var actions = view.Q("menu-actions");
            foreach (var binding in Controls)
            {
                if (binding == null || string.IsNullOrWhiteSpace(binding.ElementName)) continue; // Source rules own these failures.
                VisualElement element = null;
                try { FindNamed(view, binding.ElementName, ref element); }
                catch (InvalidOperationException error) { errors.Add(error.Message); continue; }
                if (element == null)
                {
                    if (actions == null) errors.Add("Control not found in " + _id + ": " + binding.ElementName + ". Add it to UXML or provide menu-actions.");
                    continue;
                }
                Type expected = binding.Kind == UI_CONTROL_KIND.BUTTON ? typeof(Button) : binding.Kind == UI_CONTROL_KIND.TOGGLE ? typeof(Toggle) : binding.Kind == UI_CONTROL_KIND.SLIDER ? typeof(Slider) :
                    binding.Kind == UI_CONTROL_KIND.DROPDOWN ? typeof(DropdownField) : binding.Kind == UI_CONTROL_KIND.HEADING ? typeof(Label) : null;
                if (expected != null && !expected.IsInstanceOfType(element)) errors.Add("Control " + binding.ElementName + " must be a " + expected.Name + ", but the UXML contains " + element.GetType().Name + ".");
            }
            return errors;
        }

        /// <summary>Finds a unique named element across the native layout hierarchy.</summary>
        /// <param name="root">The current search subtree.</param>
        /// <param name="name">The exact authored element name.</param>
        /// <param name="result">The retained match used to detect duplicate names.</param>
        private static void FindNamed(VisualElement root, string name, ref VisualElement result)
        {
            if (root.name == name)
            {
                if (result != null) throw new InvalidOperationException("Multiple UXML elements have the control name: " + name);
                result = root;
            }
            for (int i = 0; i < root.hierarchy.childCount; i++) FindNamed(root.hierarchy[i], name, ref result);
        }

        /// <summary>Owns subscriptions and view-local reset callbacks for one created menu tree.</summary>
        private sealed class ViewBindings : IDisposable
        {
            private readonly List<IDisposable> _tokens = new List<IDisposable>();
            private readonly List<Action> _localResets = new List<Action>();
            internal bool IsDisposed { get; private set; }
            /// <summary>Retains a subscription until this view is released.</summary>
            /// <param name="token">The callback or setting binding to dispose.</param>
            internal void Add(IDisposable token) { _tokens.Add(token); }
            /// <summary>Registers a reset for a control whose state belongs only to this view.</summary>
            /// <param name="reset">The callback that restores the captured default.</param>
            internal void AddLocalReset(Action reset) { _localResets.Add(reset); }
            /// <summary>Restores the defaults of controls that keep their state inside the live view.</summary>
            internal void ResetLocalControls()
            {
                if (IsDisposed) return;
                foreach (var reset in _localResets) reset();
            }
            /// <summary>Releases this view's subscriptions once and disables captured callbacks before cleanup.</summary>
            public void Dispose()
            {
                if (IsDisposed) return;
                IsDisposed = true;
                foreach (var token in _tokens) token.Dispose();
                _tokens.Clear();
                _localResets.Clear();
            }
        }

        /// <summary>Wraps one callback detachment in a disposable view-owned token.</summary>
        private sealed class CallbackRelease : IDisposable
        {
            private Action _release;
            /// <summary>Retains an unsubscription until the view releases this token.</summary>
            /// <param name="release">The callback detachment to perform once.</param>
            internal CallbackRelease(Action release) { _release = release; }
            /// <summary>Unsubscribes once, including when a Unity channel object has already been destroyed.</summary>
            public void Dispose() { var release = _release; _release = null; release?.Invoke(); }
        }

        /// <summary>Dispatches an authored menu action and invokes its game callback after a successful transition.</summary>
        /// <param name="binding">The authored button action.</param>
        /// <param name="navigator">The navigator owning this view.</param>
        /// <param name="quitApplication">The caller's quit operation.</param>
        /// <param name="owned">The current view's local bindings.</param>
        private static void Execute(UiControlBinding binding, ScreenNavigator navigator, Action quitApplication, ViewBindings owned)
        {
            if (navigator.IsDisposed) return;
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
                case UI_BUTTON_ACTION.OPEN_SETTINGS: success = navigator.OpenPopup("settings"); break;
                case UI_BUTTON_ACTION.RESUME: success = ResumeNavigation(navigator, "pause"); break;
                case UI_BUTTON_ACTION.RETURN_TO_MAIN: success = navigator.Replace("main"); break;
                // This operation restores only captured view-local state, without field or game callbacks.
                case UI_BUTTON_ACTION.RESET_LOCAL_CONTROLS: owned.ResetLocalControls(); return;
                case UI_BUTTON_ACTION.QUIT_APPLICATION:
                    if (binding.GameAction) binding.GameAction.Invoke();
                    if (!navigator.IsDisposed) quitApplication();
                    return;
                default: throw new ArgumentOutOfRangeException();
            }
            if (success && !navigator.IsDisposed && binding.GameAction) binding.GameAction.Invoke();
        }

        // Close only through the nearest pause view; underlying screen history belongs to its caller.
        /// <summary>Closes entries through the nearest pause view while preserving the history beneath it.</summary>
        /// <param name="navigator">The active navigator.</param>
        /// <param name="pauseId">The registered pause view identity.</param>
        /// <returns>Whether a pause entry was reached and closed.</returns>
        internal static bool ResumeNavigation(ScreenNavigator navigator, string pauseId)
        {
            if (navigator == null || navigator.IsDisposed || string.IsNullOrWhiteSpace(pauseId) || !navigator.Contains(pauseId)) return false;
            int remaining = navigator.ScreenCount + navigator.PopupCount;
            while (remaining-- > 0 && !navigator.IsDisposed)
            {
                bool closesPause = navigator.CurrentId == pauseId;
                if (!navigator.Close()) return false;
                if (closesPause) return true;
            }
            return false;
        }

        /// <summary>Builds the scrollable native fallback layout and its generated-control container.</summary>
        /// <returns>A fresh standalone menu tree.</returns>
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
