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
        /// <summary>Creates a store-free appearance preview that follows authored theme changes.</summary>
        /// <param name="theme">The developer-authored theme to preview.</param>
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
            var choice = ResolveColorChoice(definition);
            return choice != null ? choice.Color : definition != null && UiTheme.Finite(definition.DefaultColor) ? definition.DefaultColor : UiTheme.DefaultColor(role);
        }

        /// <summary>Resolves a font asset; null retains the existing stylesheet and panel font cascade.</summary>
        /// <param name="role">Caller-supplied UI_FONT_ROLE input selecting the role for this operation.</param>
        /// <returns>The Font result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public Font GetFont(UI_FONT_ROLE role)
        {
            var definition = Theme.FindFont(role);
            var choice = ResolveFontChoice(definition);
            return choice != null ? choice.Font : definition?.DefaultFont;
        }

        /// <summary>Returns the selected approved id, or an empty string for the current developer default.</summary>
        /// <param name="role">Caller-supplied UI_COLOR_ROLE input selecting the role for this operation.</param>
        /// <returns>The string result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public string GetColorChoice(UI_COLOR_ROLE role) =>
            _selection.Colors.Count == 0 ? string.Empty : ResolveColorChoice(Theme.FindColor(role))?.Id ?? string.Empty;

        /// <summary>Returns the selected approved font id, or an empty string for the current developer default.</summary>
        /// <param name="role">Caller-supplied UI_FONT_ROLE input selecting the role for this operation.</param>
        /// <returns>The string result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public string GetFontChoice(UI_FONT_ROLE role) =>
            _selection.Fonts.Count == 0 ? string.Empty : ResolveFontChoice(Theme.FindFont(role))?.Id ?? string.Empty;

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

        /// <summary>Resolves a saved color against the current role and its current approval rules.</summary>
        /// <param name="definition">The unique authored role, when available.</param>
        /// <returns>The approved color choice or null to use the developer default.</returns>
        private UiColorChoice ResolveColorChoice(UiColorRole definition)
        {
            if (definition == null || !definition.PlayerSelectable) return null;
            foreach (var entry in _selection.Colors)
            {
                if (entry.Role != definition.Role) continue;
                var choice = FindChoice(definition, entry.ChoiceId);
                if (choice != null) return choice;
            }
            return null;
        }

        /// <summary>Resolves a saved font against the current role and its current asset approvals.</summary>
        /// <param name="definition">The unique authored role, when available.</param>
        /// <returns>The approved font choice or null to use the developer default.</returns>
        private UiFontChoice ResolveFontChoice(UiFontRole definition)
        {
            if (definition == null || !definition.PlayerSelectable) return null;
            foreach (var entry in _selection.Fonts)
            {
                if (entry.Role != definition.Role) continue;
                var choice = FindChoice(definition, entry.ChoiceId);
                if (choice != null) return choice;
            }
            return null;
        }

        /// <summary>Finds the unique approved color choice and rejects ambiguous identifiers or display labels.</summary>
        /// <param name="definition">The authored color role.</param>
        /// <param name="id">The saved choice identifier to validate.</param>
        /// <returns>The current choice or null when unapproved, missing or ambiguous.</returns>
        internal static UiColorChoice FindChoice(UiColorRole definition, string id)
        {
            if (definition == null || !definition.PlayerSelectable || !UiTheme.ValidId(id)) return null;
            var choices = definition.Choices;
            UiColorChoice result = null;
            for (int index = 0; index < choices.Count; index++)
            {
                var choice = choices[index];
                if (choice == null || choice.Id != id) continue;
                if (result != null || string.IsNullOrWhiteSpace(choice.Label) || choice.Label == "Default" || !UiTheme.Finite(choice.Color)) return null;
                result = choice;
            }
            if (result == null) return null;
            for (int index = 0; index < choices.Count; index++)
            {
                var choice = choices[index];
                if (choice != null && !ReferenceEquals(choice, result) && choice.Label == result.Label) return null;
            }
            return result;
        }

        /// <summary>Finds the unique approved imported font and rejects missing assets or ambiguous choices.</summary>
        /// <param name="definition">The authored font role.</param>
        /// <param name="id">The saved choice identifier to validate.</param>
        /// <returns>The current choice or null when unapproved, missing or ambiguous.</returns>
        internal static UiFontChoice FindChoice(UiFontRole definition, string id)
        {
            if (definition == null || !definition.PlayerSelectable || !UiTheme.ValidId(id)) return null;
            var choices = definition.Choices;
            UiFontChoice result = null;
            for (int index = 0; index < choices.Count; index++)
            {
                var choice = choices[index];
                if (choice == null || choice.Id != id) continue;
                if (result != null || string.IsNullOrWhiteSpace(choice.Label) || choice.Label == "Default" || !choice.Font) return null;
                result = choice;
            }
            if (result == null) return null;
            for (int index = 0; index < choices.Count; index++)
            {
                var choice = choices[index];
                if (choice != null && !ReferenceEquals(choice, result) && choice.Label == result.Label) return null;
            }
            return result;
        }

        /// <summary>Finds the single persisted choice record for the active theme.</summary>
        /// <param name="appearance">The stored appearance envelope, when present.</param>
        /// <returns>The matching theme record or null if missing or ambiguous.</returns>
        private UiThemeSelection FindSelection(UiAppearancePreferences appearance)
        {
            UiThemeSelection match = null;
            if (appearance?.Themes == null || !UiTheme.ValidId(Theme.ThemeId)) return null;
            foreach (var item in appearance.Themes)
                if (item != null && item.ThemeId == Theme.ThemeId) { if (match != null) return null; match = item; }
            return match;
        }

        /// <summary>Copies only unique saved choices that are still approved by the current theme.</summary>
        /// <param name="source">The previous or persisted choice record.</param>
        /// <returns>A new theme record containing the approved overrides.</returns>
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

        /// <summary>Saves candidate changes with the latest shared envelope before publishing them to attached views.</summary>
        /// <param name="candidate">The validated preferences to save.</param>
        /// <param name="message">The status shown after a successful save.</param>
        /// <returns>Whether the store and active selection were updated successfully.</returns>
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

        /// <summary>Publishes a rejected preference action and leaves the active selection unchanged.</summary>
        /// <param name="message">The reason shown to the player.</param>
        /// <returns>False for the rejected operation.</returns>
        private bool Reject(string message) { LastError = message; Status = message; Notify(); return false; }
        /// <summary>Reports a storage or preference failure in the view and Forge Diagnostics.</summary>
        /// <param name="message">The user-facing failure description.</param>
        /// <param name="error">The underlying failure.</param>
        private void SetFailure(string message, Exception error)
        {
            LastError = message;
            Status = message;
            ForgeLog.Warning(message + " " + error.Message, FORGE_AUDIENCE.DEVELOPER, Theme, "UserInterface");
        }

        /// <summary>Revalidates stored choices after a developer theme edit and refreshes visible attachments.</summary>
        private void OnThemeChanged()
        {
            if (_disposed) return;
            // Re-read current permissions; a removed option is never kept alive by a saved id.
            _selection = Sanitize(_selection);
            Refresh();
        }

        /// <summary>Reapplies appearance to the current attachment snapshot and then publishes a change notice.</summary>
        private void Refresh()
        {
            foreach (var attachment in _attachments.ToArray()) Apply(attachment.Root);
            Notify();
        }

        /// <summary>Notifies appearance observers independently so one failed callback leaves peers running.</summary>
        private void Notify()
        {
            var changed = Changed;
            if (changed == null) return;
            foreach (Action callback in changed.GetInvocationList())
                try { callback(); }
                catch (Exception error) { ForgeLog.Exception(error, Theme, "UserInterface"); }
        }

        /// <summary>Applies semantic role styles to one element and recursively styles its descendants.</summary>
        /// <param name="element">The current node in the authored or native control tree.</param>
        /// <param name="fontRole">The inherited font role for text in this branch.</param>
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

        /// <summary>Recognizes buttons and styled input surfaces that need control appearance.</summary>
        /// <param name="element">The element being styled.</param>
        /// <returns>Whether the element should use control colors and borders.</returns>
        private static bool IsControl(VisualElement element) => element is Button || element.ClassListContains("ggf-control") ||
            element.ClassListContains("unity-base-field__input") || element.ClassListContains("unity-base-popup-field__input");

        /// <summary>Finds the closest ancestor assigning a semantic text-color role.</summary>
        /// <param name="element">The text or control receiving the color.</param>
        /// <returns>The nearest marked role or the standard text role.</returns>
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

        /// <summary>Sets both Unity font properties consistently and restores the stylesheet cascade for a null font.</summary>
        /// <param name="element">The text element receiving the override.</param>
        /// <param name="font">The resolved imported font, when assigned.</param>
        private static void SetFont(VisualElement element, Font font)
        {
            // Unity resolves font definitions before the legacy Font property. Null removes
            // both overrides on Default/Reset, allowing the authored USS cascade to resume.
            element.style.unityFontDefinition = font
                ? new StyleFontDefinition(FontDefinition.FromFont(font))
                : new StyleFontDefinition(StyleKeyword.Null);
            element.style.unityFont = font ? new StyleFont(font) : new StyleFont(StyleKeyword.Null);
        }

        /// <summary>Applies the same semantic border color to all four sides of a styled element.</summary>
        /// <param name="element">The element whose border is owned by appearance.</param>
        /// <param name="color">The resolved color for that border.</param>
        private static void SetBorders(VisualElement element, Color color)
        { element.style.borderTopColor = color; element.style.borderRightColor = color; element.style.borderBottomColor = color; element.style.borderLeftColor = color; }

        /// <summary>Rejects appearance operations after the service has released its owned views.</summary>
        private void ThrowIfDisposed() { if (_disposed) throw new ObjectDisposedException(nameof(UiAppearanceService)); }

        /// <summary>Owns the input and scheduled appearance work for an attached visual tree.</summary>
        private sealed class Attachment : IDisposable
        {
            private readonly UiSpriteSkinBinding _sprites;
            private UiAppearanceService _owner;
            private readonly List<PopupAttachment> _popups = new List<PopupAttachment>();
            private IVisualElementScheduledItem _refreshItem;
            private IVisualElementScheduledItem _dropdownItem;
            internal VisualElement Root { get; }
            /// <summary>Registers focus, hover and native dropdown handlers for the attached tree.</summary>
            /// <param name="owner">The service that resolves theme roles.</param>
            /// <param name="root">The tree receiving appearance.</param>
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
            /// <summary>Schedules a semantic appearance refresh when focus enters the tree.</summary>
            /// <param name="evt">The UI Toolkit focus entry event.</param>
            private void FocusChanged(FocusInEvent evt) { ScheduleRefresh(); }
            /// <summary>Schedules a semantic appearance refresh when focus leaves the tree.</summary>
            /// <param name="evt">The UI Toolkit focus exit event.</param>
            private void FocusChanged(FocusOutEvent evt) { ScheduleRefresh(); }
            /// <summary>Enables hover styling for the affected controls in the attached tree.</summary>
            /// <param name="evt">The pointer entry event providing the affected element.</param>
            private void PointerEntered(PointerOverEvent evt) { SetHover(evt.target as VisualElement, true); }
            /// <summary>Clears hover styling for the affected controls in the attached tree.</summary>
            /// <param name="evt">The pointer exit event providing the affected element.</param>
            private void PointerLeft(PointerOutEvent evt) { SetHover(evt.target as VisualElement, false); }
            /// <summary>Updates hover classes on affected controls and reapplies appearance when any class changes.</summary>
            /// <param name="element">The element reached by the pointer event.</param>
            /// <param name="value">Whether the current path should have hover styling.</param>
            private void SetHover(VisualElement element, bool value)
            {
                if (_owner == null) return;
                bool changed = false;
                for (var current = element; current != null && current != Root.parent; current = current.parent)
                    if (IsControl(current) && current.ClassListContains("ggf-hover") != value)
                    { current.EnableInClassList("ggf-hover", value); changed = true; }
                if (changed) Refresh();
            }
            /// <summary>Schedules discovery of a native dropdown opened through pointer input.</summary>
            /// <param name="evt">The pointer press observed before native handlers.</param>
            private void CheckDropdowns(PointerDownEvent evt) { ScheduleDropdowns(); }
            /// <summary>Schedules discovery of a native dropdown opened through keyboard navigation.</summary>
            /// <param name="evt">The navigation submit event observed before native handlers.</param>
            private void CheckDropdowns(NavigationSubmitEvent evt) { ScheduleDropdowns(); }
            /// <summary>Coalesces focus changes into one scheduled refresh of this attached tree.</summary>
            private void ScheduleRefresh()
            {
                _refreshItem?.Pause();
                _refreshItem = Root.schedule.Execute(() => { _refreshItem = null; Refresh(); });
            }
            /// <summary>Defers dropdown discovery until the native scheduler has created and attached the popup.</summary>
            private void ScheduleDropdowns()
            {
                _dropdownItem?.Pause();
                // Native pointer activation opens its popup on the scheduler. Inspect on the following update.
                _dropdownItem = Root.schedule.Execute(() =>
                {
                    if (_owner != null) _dropdownItem = Root.schedule.Execute(ApplyDropdowns);
                });
            }
            /// <summary>Applies current appearance only while this attachment and its service are live.</summary>
            private void Refresh() { if (_owner != null && !_owner.IsDisposed) _owner.Apply(Root); }
            /// <summary>Attaches appearance to newly opened native menus whose controls belong to this tree.</summary>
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

            /// <summary>Owns the appearance token and close callback for a native dropdown.</summary>
            private sealed class PopupAttachment : IDisposable
            {
                private Attachment _parent;
                private GenericDropdownMenu _menu;
                private IDisposable _appearance;
                /// <summary>Binds a popup's appearance lifetime to its native menu close event.</summary>
                /// <param name="parent">The attachment whose control opened the popup.</param>
                /// <param name="menu">The native dropdown menu owning the popup.</param>
                /// <param name="appearance">The disposable theme attachment for the popup.</param>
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
