// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.IO;
using Geurts.GameForge.God;
using UnityEngine;
using UnityEngine.UIElements;

namespace Geurts.GameForge.UserInterface
{
    /// <summary>Resolves developer defaults plus approved player choices; saves before applying every preference mutation.</summary>
    public sealed class UiAppearanceService : IDisposable
    {
        private readonly BrickSettingsStore _store;
        private readonly List<Attachment> _attachments = new List<Attachment>();
        private UiThemeSelection _selection;
        private bool _disposed;
        public UiTheme Theme { get; }
        public string SettingsRoot => _store?.Root ?? "Preview — no preferences store";
        public string LastError { get; private set; }
        public string Status { get; private set; }
        public bool IsDisposed => _disposed;
        public event Action Changed;
        /// <summary>Uses authored appearance through the same renderer, without reading or writing player preferences.</summary>
        /// <param name="theme">Caller-supplied UiTheme input selecting the theme for this operation.</param>
        /// <returns>The UiAppearanceService result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static UiAppearanceService CreatePreview(UiTheme theme) => new UiAppearanceService(theme);
        private UiAppearanceService(UiTheme theme)
        {
            Theme = theme ? theme : throw new ArgumentNullException(nameof(theme));
            _selection = new UiThemeSelection { ThemeId = Theme.ThemeId }; Status = "Preview — authored appearance only.";
            Theme.Changed += OnThemeChanged;
        }

        /// <summary>Loads choices from the supplied player store, leaving theme assets and store contents untouched.</summary>
        /// <param name="theme">Developer-owned defaults and permissions.</param>
        /// <param name="store">Player-only God store; use CreatePlayerStore during Editor Play.</param>
        public UiAppearanceService(UiTheme theme, BrickSettingsStore store)
        {
            Theme = theme ? theme : throw new ArgumentNullException(nameof(theme));
            _store = store ?? throw new ArgumentNullException(nameof(store));
            ForgeLog.RegisterTopics("UserInterface");
            _selection = new UiThemeSelection { ThemeId = Theme.ThemeId };
            try
            {
                var preferences = _store.Load<UserInterfacePreferences>(UserInterfaceBrick.PackageId);
                _selection = Sanitize(FindSelection(preferences.Appearance));
                Status = "Appearance restored. Changes save immediately.";
            }
            catch (Exception error) { SetFailure("Appearance could not be read. Developer defaults are active.", error); }
            Theme.Changed += OnThemeChanged;
        }

        /// <summary>Creates God's store at the player location even during Editor Play. No directory is created until saving.</summary>
        /// <param name="defaults">Optional package defaults exported by God for a player build.</param>
        /// <returns>The BrickSettingsStore result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static BrickSettingsStore CreatePlayerStore(BrickSettingsBundle defaults = null) =>
            new BrickSettingsStore(Path.Combine(Application.persistentDataPath, "GeurtsGameForge"), defaults);

        /// <summary>Resolves a color only from the current approved choice or current developer default.</summary>
        /// <param name="role">Caller-supplied UI_COLOR_ROLE input selecting the role for this operation.</param>
        /// <returns>The Color result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public Color GetColor(UI_COLOR_ROLE role)
        {
            var definition = Theme.FindColor(role);
            string id = GetColorChoice(role);
            var choice = FindChoice(definition, id);
            return choice != null ? choice.Color : definition != null && UiTheme.Finite(definition.DefaultColor) ? definition.DefaultColor : UiTheme.DefaultColor(role);
        }

        /// <summary>Resolves a font asset; null retains the existing stylesheet and panel font cascade.</summary>
        /// <param name="role">Caller-supplied UI_FONT_ROLE input selecting the role for this operation.</param>
        /// <returns>The Font result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public Font GetFont(UI_FONT_ROLE role)
        {
            var definition = Theme.FindFont(role);
            var choice = FindChoice(definition, GetFontChoice(role));
            return choice != null ? choice.Font : definition?.DefaultFont;
        }

        /// <summary>Returns the selected approved id, or an empty string for the current developer default.</summary>
        /// <param name="role">Caller-supplied UI_COLOR_ROLE input selecting the role for this operation.</param>
        /// <returns>The string result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public string GetColorChoice(UI_COLOR_ROLE role)
        {
            foreach (var entry in _selection.Colors)
                if (entry.Role == role && FindChoice(Theme.FindColor(role), entry.ChoiceId) != null) return entry.ChoiceId;
            return string.Empty;
        }

        /// <summary>Returns the selected approved font id, or an empty string for the current developer default.</summary>
        /// <param name="role">Caller-supplied UI_FONT_ROLE input selecting the role for this operation.</param>
        /// <returns>The string result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public string GetFontChoice(UI_FONT_ROLE role)
        {
            foreach (var entry in _selection.Fonts)
                if (entry.Role == role && FindChoice(Theme.FindFont(role), entry.ChoiceId) != null) return entry.ChoiceId;
            return string.Empty;
        }

        /// <summary>Immediately saves and applies one approved color; empty id removes the override. Failure keeps the previous active choice.</summary>
        /// <param name="role">Caller-supplied UI_COLOR_ROLE input selecting the role for this operation.</param>
        /// <param name="choiceId">Caller-supplied string input selecting the choice id for this operation.</param>
        /// <returns>True when the requested condition or operation succeeds; otherwise false according to the owning operation&apos;s status.</returns>
        public bool SetColorChoice(UI_COLOR_ROLE role, string choiceId)
        {
            ThrowIfDisposed();
            var definition = Theme.FindColor(role);
            if (definition == null || !definition.PlayerSelectable || (!string.IsNullOrEmpty(choiceId) && FindChoice(definition, choiceId) == null))
                return Reject("This color choice is not currently approved for " + role + ".");
            var candidate = Sanitize(_selection);
            candidate.Colors.RemoveAll(item => item.Role == role);
            if (!string.IsNullOrEmpty(choiceId)) candidate.Colors.Add(new UiColorSelection { Role = role, ChoiceId = choiceId });
            return Save(candidate, "Appearance saved.");
        }

        /// <summary>Immediately saves and applies one approved imported font; empty id removes the override.</summary>
        /// <param name="role">Caller-supplied UI_FONT_ROLE input selecting the role for this operation.</param>
        /// <param name="choiceId">Caller-supplied string input selecting the choice id for this operation.</param>
        /// <returns>True when the requested condition or operation succeeds; otherwise false according to the owning operation&apos;s status.</returns>
        public bool SetFontChoice(UI_FONT_ROLE role, string choiceId)
        {
            ThrowIfDisposed();
            var definition = Theme.FindFont(role);
            if (definition == null || !definition.PlayerSelectable || (!string.IsNullOrEmpty(choiceId) && FindChoice(definition, choiceId) == null))
                return Reject("This font choice is not currently approved for " + role + ".");
            var candidate = Sanitize(_selection);
            candidate.Fonts.RemoveAll(item => item.Role == role);
            if (!string.IsNullOrEmpty(choiceId)) candidate.Fonts.Add(new UiFontSelection { Role = role, ChoiceId = choiceId });
            return Save(candidate, "Appearance saved.");
        }

        /// <summary>Immediately saves removal of this theme's overrides; later developer default changes remain effective.</summary>
        /// <returns>True when the requested condition or operation succeeds; otherwise false according to the owning operation&apos;s status.</returns>
        public bool Reset()
        {
            ThrowIfDisposed();
            return Save(new UiThemeSelection { ThemeId = Theme.ThemeId }, "Developer defaults restored and saved.");
        }

        /// <summary>Tracks an open UI tree and updates it after theme or player changes. Dispose the returned token when the view closes.</summary>
        /// <param name="root">Explicit ownership root used to contain this operation&apos;s filesystem access.</param>
        /// <returns>The IDisposable result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public IDisposable Attach(VisualElement root)
        {
            ThrowIfDisposed();
            if (root == null) throw new ArgumentNullException(nameof(root));
            var attachment = new Attachment(this, root);
            _attachments.Add(attachment);
            Apply(root);
            return attachment;
        }

        /// <summary>Applies semantic colors and fonts to this root and its current descendants. Call after adding consumer controls.</summary>
        /// <param name="root">Explicit ownership root used to contain this operation&apos;s filesystem access.</param>
        public void Apply(VisualElement root)
        {
            ThrowIfDisposed();
            if (root == null) throw new ArgumentNullException(nameof(root));
            root.style.color = GetColor(UI_COLOR_ROLE.TEXT);
            ApplyTree(root, UI_FONT_ROLE.BODY);
            foreach (var attachment in _attachments)
                if (attachment.Root == root) attachment.ApplySprites();
        }

        /// <summary>Releases all tree subscriptions and the developer theme notification. It never saves or changes asset data.</summary>
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            if (Theme) Theme.Changed -= OnThemeChanged;
            foreach (var attachment in _attachments.ToArray()) attachment.Dispose();
            Changed = null;
        }

        internal static UiColorChoice FindChoice(UiColorRole definition, string id)
        {
            if (definition == null || !definition.PlayerSelectable || !UiTheme.ValidId(id)) return null;
            UiColorChoice result = null;
            foreach (var choice in definition.Choices)
                if (choice != null && choice.Id == id)
                { if (result != null || string.IsNullOrWhiteSpace(choice.Label) || choice.Label == "Default" || !UiTheme.Finite(choice.Color)) return null; result = choice; }
            if (result != null)
                foreach (var choice in definition.Choices)
                    if (choice != null && !ReferenceEquals(choice, result) && choice.Label == result.Label) return null;
            return result;
        }

        internal static UiFontChoice FindChoice(UiFontRole definition, string id)
        {
            if (definition == null || !definition.PlayerSelectable || !UiTheme.ValidId(id)) return null;
            UiFontChoice result = null;
            foreach (var choice in definition.Choices)
                if (choice != null && choice.Id == id)
                { if (result != null || string.IsNullOrWhiteSpace(choice.Label) || choice.Label == "Default" || !choice.Font) return null; result = choice; }
            if (result != null)
                foreach (var choice in definition.Choices)
                    if (choice != null && !ReferenceEquals(choice, result) && choice.Label == result.Label) return null;
            return result;
        }

        private UiThemeSelection FindSelection(UiAppearancePreferences appearance)
        {
            UiThemeSelection match = null;
            if (appearance?.Themes == null || !UiTheme.ValidId(Theme.ThemeId)) return null;
            foreach (var item in appearance.Themes)
                if (item != null && item.ThemeId == Theme.ThemeId) { if (match != null) return null; match = item; }
            return match;
        }

        private UiThemeSelection Sanitize(UiThemeSelection source)
        {
            var result = new UiThemeSelection { ThemeId = Theme.ThemeId };
            if (source == null || source.ThemeId != Theme.ThemeId || !UiTheme.ValidId(Theme.ThemeId)) return result;
            if (source.Colors != null)
                foreach (var item in source.Colors)
                    if (item != null && Enum.IsDefined(typeof(UI_COLOR_ROLE), item.Role) && FindChoice(Theme.FindColor(item.Role), item.ChoiceId) != null &&
                        source.Colors.FindAll(other => other != null && other.Role == item.Role).Count == 1)
                        result.Colors.Add(new UiColorSelection { Role = item.Role, ChoiceId = item.ChoiceId });
            if (source.Fonts != null)
                foreach (var item in source.Fonts)
                    if (item != null && Enum.IsDefined(typeof(UI_FONT_ROLE), item.Role) && FindChoice(Theme.FindFont(item.Role), item.ChoiceId) != null &&
                        source.Fonts.FindAll(other => other != null && other.Role == item.Role).Count == 1)
                        result.Fonts.Add(new UiFontSelection { Role = item.Role, ChoiceId = item.ChoiceId });
            return result;
        }

        private bool Save(UiThemeSelection candidate, string message)
        {
            if (_store == null) return Reject("Preview appearance does not save player preferences. Edit the selected theme explicitly to change its defaults.");
            if (!UiTheme.ValidId(Theme.ThemeId)) return Reject("Appearance cannot be saved until the developer assigns a valid Theme Id.");
            try
            {
                // Re-read the shared envelope so changes to navigation options and other themes are preserved.
                var envelope = _store.Load<UserInterfacePreferences>(UserInterfaceBrick.PackageId);
                if (envelope.Appearance == null) envelope.Appearance = new UiAppearancePreferences();
                if (envelope.Appearance.Themes == null) envelope.Appearance.Themes = new List<UiThemeSelection>();
                envelope.Appearance.Themes.RemoveAll(item => item != null && item.ThemeId == Theme.ThemeId);
                if (candidate.Colors.Count != 0 || candidate.Fonts.Count != 0) envelope.Appearance.Themes.Add(candidate);
                _store.Save(UserInterfaceBrick.PackageId, envelope);
                _selection = candidate;
                LastError = null;
                Status = message;
                Refresh();
                return true;
            }
            catch (Exception error)
            {
                SetFailure("Appearance save failed. Previous active choices are retained; check storage access and try again.", error);
                Notify();
                return false;
            }
        }

        private bool Reject(string message) { LastError = message; Status = message; Notify(); return false; }
        private void SetFailure(string message, Exception error)
        {
            LastError = message;
            Status = message;
            ForgeLog.Warning(message + " " + error.Message, FORGE_AUDIENCE.DEVELOPER, Theme, "UserInterface");
        }

        private void OnThemeChanged()
        {
            if (_disposed) return;
            // Re-read current permissions; a removed option is never kept alive by a saved id.
            _selection = Sanitize(_selection);
            Refresh();
        }

        private void Refresh()
        {
            foreach (var attachment in _attachments.ToArray()) Apply(attachment.Root);
            Notify();
        }

        private void Notify()
        {
            var changed = Changed;
            if (changed == null) return;
            foreach (Action callback in changed.GetInvocationList())
                try { callback(); }
                catch (Exception error) { ForgeLog.Exception(error, Theme, "UserInterface"); }
        }

        private void ApplyTree(VisualElement element, UI_FONT_ROLE fontRole)
        {
            if (element.ClassListContains("ggf-heading")) fontRole = UI_FONT_ROLE.HEADING;
            else if (element is Button || element.ClassListContains("ggf-button")) fontRole = UI_FONT_ROLE.BUTTON;
            else if (element.ClassListContains("ggf-body")) fontRole = UI_FONT_ROLE.BODY;
            bool control = IsControl(element);
            var focused = element.panel?.focusController?.focusedElement as VisualElement;
            bool focus = focused != null && (focused == element || element.parent == focused);
            if (element.ClassListContains("ggf-surface")) element.style.backgroundColor = GetColor(UI_COLOR_ROLE.SURFACE);
            // The native dropdown's inner ScrollView paints its own background over the outer frame.
            // Leave item backgrounds unset so Unity retains its native hover/keyboard selection styling.
            if (element.ClassListContains("ggf-panel") || element.ClassListContains(GenericDropdownMenu.containerOuterUssClassName) ||
                element.ClassListContains(GenericDropdownMenu.containerInnerUssClassName)) element.style.backgroundColor = GetColor(UI_COLOR_ROLE.PANEL);
            if (element.ClassListContains(GenericDropdownMenu.containerOuterUssClassName)) SetBorders(element, GetColor(UI_COLOR_ROLE.BORDER));
            if (control)
            {
                element.style.backgroundColor = GetColor(element.ClassListContains("ggf-hover") ? UI_COLOR_ROLE.PANEL : UI_COLOR_ROLE.CONTROL);
                SetBorders(element, GetColor(focus ? UI_COLOR_ROLE.FOCUS : UI_COLOR_ROLE.BORDER));
            }
            if (element.ClassListContains("ggf-accent")) element.style.backgroundColor = GetColor(UI_COLOR_ROLE.ACCENT);
            if (element.ClassListContains("ggf-on-accent")) element.style.color = GetColor(UI_COLOR_ROLE.ON_ACCENT);
            else if (element.ClassListContains("ggf-muted")) element.style.color = GetColor(UI_COLOR_ROLE.MUTED);
            else if (element.ClassListContains("ggf-warning")) element.style.color = GetColor(UI_COLOR_ROLE.WARNING);
            else if (element.ClassListContains("ggf-error")) element.style.color = GetColor(UI_COLOR_ROLE.ERROR);
            else if (element is TextElement || control) element.style.color = GetColor(InheritedTextRole(element));
            if (element.ClassListContains("ggf-border")) SetBorders(element, GetColor(UI_COLOR_ROLE.BORDER));
            if (element.ClassListContains("ggf-focus")) SetBorders(element, GetColor(UI_COLOR_ROLE.FOCUS));
            // Apply at text leaves so native control styles cannot mask a role's font and Body
            // does not become the inherited default for unrelated Heading and Button roles.
            if (element is TextElement) SetFont(element, GetFont(fontRole));
            if (element.ClassListContains(DropdownField.arrowUssClassName) || element.ClassListContains(GenericDropdownMenu.checkmarkUssClassName))
                element.style.unityBackgroundImageTintColor = GetColor(UI_COLOR_ROLE.TEXT);
            if (element.ClassListContains(GenericDropdownMenu.separatorUssClassName)) element.style.backgroundColor = GetColor(UI_COLOR_ROLE.BORDER);
            if (element.ClassListContains("unity-toggle__checkmark")) element.style.unityBackgroundImageTintColor = GetColor(UI_COLOR_ROLE.ACCENT);
            if (element.ClassListContains("unity-base-slider__dragger") || element.ClassListContains("unity-base-slider__dragger-border")) element.style.backgroundColor = GetColor(UI_COLOR_ROLE.ACCENT);
            if (element.ClassListContains("unity-base-slider__tracker")) element.style.backgroundColor = GetColor(UI_COLOR_ROLE.BORDER);
            for (int i = 0; i < element.hierarchy.childCount; i++) ApplyTree(element.hierarchy[i], fontRole);
        }

        private static bool IsControl(VisualElement element) => element is Button || element.ClassListContains("ggf-control") ||
            element.ClassListContains("unity-base-field__input") || element.ClassListContains("unity-base-popup-field__input");

        private static UI_COLOR_ROLE InheritedTextRole(VisualElement element)
        {
            for (var current = element.parent; current != null; current = current.parent)
            {
                if (current.ClassListContains("ggf-on-accent")) return UI_COLOR_ROLE.ON_ACCENT;
                if (current.ClassListContains("ggf-muted")) return UI_COLOR_ROLE.MUTED;
                if (current.ClassListContains("ggf-warning")) return UI_COLOR_ROLE.WARNING;
                if (current.ClassListContains("ggf-error")) return UI_COLOR_ROLE.ERROR;
            }
            return UI_COLOR_ROLE.TEXT;
        }

        private static void SetFont(VisualElement element, Font font)
        {
            // Unity resolves font definitions before the legacy Font property. Null removes
            // both overrides on Default/Reset, allowing the authored USS cascade to resume.
            element.style.unityFontDefinition = font
                ? new StyleFontDefinition(FontDefinition.FromFont(font))
                : new StyleFontDefinition(StyleKeyword.Null);
            element.style.unityFont = font ? new StyleFont(font) : new StyleFont(StyleKeyword.Null);
        }

        private static void SetBorders(VisualElement element, Color color)
        { element.style.borderTopColor = color; element.style.borderRightColor = color; element.style.borderBottomColor = color; element.style.borderLeftColor = color; }

        private void ThrowIfDisposed() { if (_disposed) throw new ObjectDisposedException(nameof(UiAppearanceService)); }

        private sealed class Attachment : IDisposable
        {
            private readonly UiSpriteSkinBinding _sprites;
            private UiAppearanceService _owner;
            private readonly List<PopupAttachment> _popups = new List<PopupAttachment>();
            private IVisualElementScheduledItem _refreshItem;
            private IVisualElementScheduledItem _dropdownItem;
            internal VisualElement Root { get; }
            internal Attachment(UiAppearanceService owner, VisualElement root)
            {
                _owner = owner; Root = root;
                _sprites = new UiSpriteSkinBinding(root, () => owner.Theme.SpriteSkin);
                Root.RegisterCallback<FocusInEvent>(FocusChanged);
                Root.RegisterCallback<FocusOutEvent>(FocusChanged);
                Root.RegisterCallback<PointerOverEvent>(PointerEntered);
                Root.RegisterCallback<PointerOutEvent>(PointerLeft);
                Root.RegisterCallback<PointerDownEvent>(CheckDropdowns, TrickleDown.TrickleDown);
                Root.RegisterCallback<NavigationSubmitEvent>(CheckDropdowns, TrickleDown.TrickleDown);
            }
            /// <summary>Refreshes this attachment's optional sprite artwork after semantic colours and fonts.</summary>
            internal void ApplySprites() { _sprites.Apply(); }
            private void FocusChanged(FocusInEvent evt) { ScheduleRefresh(); }
            private void FocusChanged(FocusOutEvent evt) { ScheduleRefresh(); }
            private void PointerEntered(PointerOverEvent evt) { SetHover(evt.target as VisualElement, true); }
            private void PointerLeft(PointerOutEvent evt) { SetHover(evt.target as VisualElement, false); }
            private void SetHover(VisualElement element, bool value)
            {
                if (_owner == null) return;
                bool changed = false;
                for (var current = element; current != null && current != Root.parent; current = current.parent)
                    if (IsControl(current) && current.ClassListContains("ggf-hover") != value)
                    { current.EnableInClassList("ggf-hover", value); changed = true; }
                if (changed) Refresh();
            }
            private void CheckDropdowns(PointerDownEvent evt) { ScheduleDropdowns(); }
            private void CheckDropdowns(NavigationSubmitEvent evt) { ScheduleDropdowns(); }
            private void ScheduleRefresh()
            {
                _refreshItem?.Pause();
                _refreshItem = Root.schedule.Execute(() => { _refreshItem = null; Refresh(); });
            }
            private void ScheduleDropdowns()
            {
                _dropdownItem?.Pause();
                // Native pointer activation opens its popup on the scheduler. Inspect on the following update.
                _dropdownItem = Root.schedule.Execute(() =>
                {
                    if (_owner != null) _dropdownItem = Root.schedule.Execute(ApplyDropdowns);
                });
            }
            private void Refresh() { if (_owner != null && !_owner.IsDisposed) _owner.Apply(Root); }
            private void ApplyDropdowns()
            {
                _dropdownItem = null;
                if (_owner == null || Root.panel == null) return;
                Root.panel.visualTree.Query<VisualElement>(className: "unity-base-dropdown").ForEach(candidate =>
                {
                    var menu = candidate.Q<ScrollView>()?.contentContainer.userData as GenericDropdownMenu;
                    if (menu == null || menu.targetElement == null || !Root.Contains(menu.targetElement)) return;
                    foreach (var existing in _owner._attachments) if (existing.Root == candidate) return;
                    var popup = new PopupAttachment(this, menu, _owner.Attach(candidate));
                    _popups.Add(popup);
                });
            }
            /// <summary>Removes only this tree's appearance callbacks and pending scheduled work.</summary>
            public void Dispose()
            {
                if (_owner == null) return;
                _sprites.Dispose();
                _owner._attachments.Remove(this); _owner = null;
                _refreshItem?.Pause(); _refreshItem = null;
                _dropdownItem?.Pause(); _dropdownItem = null;
                Root.UnregisterCallback<FocusInEvent>(FocusChanged);
                Root.UnregisterCallback<FocusOutEvent>(FocusChanged);
                Root.UnregisterCallback<PointerOverEvent>(PointerEntered);
                Root.UnregisterCallback<PointerOutEvent>(PointerLeft);
                Root.UnregisterCallback<PointerDownEvent>(CheckDropdowns, TrickleDown.TrickleDown);
                Root.UnregisterCallback<NavigationSubmitEvent>(CheckDropdowns, TrickleDown.TrickleDown);
                foreach (var popup in _popups.ToArray()) popup.Dispose();
                _popups.Clear();
            }

            private sealed class PopupAttachment : IDisposable
            {
                private Attachment _parent;
                private GenericDropdownMenu _menu;
                private IDisposable _appearance;
                internal PopupAttachment(Attachment parent, GenericDropdownMenu menu, IDisposable appearance)
                { _parent = parent; _menu = menu; _appearance = appearance; menu.onClose += Dispose; }
                /// <summary>Removes the native menu subscription and its appearance attachment once.</summary>
                public void Dispose()
                {
                    if (_menu == null) return;
                    _menu.onClose -= Dispose;
                    _menu = null;
                    _appearance.Dispose(); _appearance = null;
                    _parent._popups.Remove(this); _parent = null;
                    // The native menu owns its popup and closes it when its source control detaches.
                }
            }
        }
    }
}
