// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Geurts.GameForge.UserInterface
{
    /// <summary>Mouse and keyboard Appearance window with approved dropdowns and immediate persistence.</summary>
    public sealed class AppearanceView : IDisposable
    {
        private readonly UiAppearanceService _service;
        private readonly Action _close;
        private readonly ScrollView _choices;
        private readonly Label _status;
        private readonly Button _reset;
        private readonly Button _closeButton;
        private readonly IDisposable _appearance;
        private readonly List<Action> _removeCallbacks = new List<Action>();
        private readonly List<Action> _refreshFields = new List<Action>();
        private bool _disposed;
        public VisualElement Root { get; }

        /// <summary>Creates a view. Attach Root to the navigator and dispose this view when that screen is released.</summary>
        /// <param name="service">Shared theme and player preferences service.</param>
        /// <param name="close">Consumer-owned close action; no preference changes are deferred until closing.</param>
        public AppearanceView(UiAppearanceService service, Action close)
        {
            _service = service ?? throw new ArgumentNullException(nameof(service));
            _close = close ?? throw new ArgumentNullException(nameof(close));
            Root = new VisualElement { name = "appearance-window" };
            Root.AddToClassList("ggf-panel");
            Root.AddToClassList("ggf-appearance");
            Root.AddToClassList("ggf-border");
            var controlsStyle = Resources.Load<StyleSheet>("GeurtsUi/Controls");
            if (controlsStyle) Root.styleSheets.Add(controlsStyle);
            Root.style.width = 540;
            Root.style.maxWidth = Length.Percent(96);
            Root.style.maxHeight = Length.Percent(94);
            Root.style.flexShrink = 1;
            Root.style.alignSelf = Align.Center;
            Root.style.marginTop = Root.style.marginBottom = StyleKeyword.Auto;
            Root.style.paddingTop = Root.style.paddingRight = Root.style.paddingBottom = Root.style.paddingLeft = 20;
            var title = new Label("Appearance") { name = "appearance-heading" };
            title.AddToClassList("ggf-heading");
            title.style.fontSize = 26;
            title.style.marginBottom = 8;
            Root.Add(title);
            var description = new Label("Choose from the options approved for this interface. Changes save immediately.");
            description.AddToClassList("ggf-body");
            description.style.whiteSpace = WhiteSpace.Normal;
            description.style.marginBottom = 12;
            Root.Add(description);
            _choices = new ScrollView(ScrollViewMode.Vertical) { name = "appearance-choices" };
            _choices.style.flexGrow = 1;
            _choices.style.flexShrink = 1;
            _choices.style.minHeight = 0;
            Root.Add(_choices);
            _status = new Label { name = "appearance-status" };
            _status.AddToClassList("ggf-body");
            _status.style.whiteSpace = WhiteSpace.Normal;
            _status.style.marginTop = 12;
            _status.style.marginBottom = 12;
            Root.Add(_status);
            var actions = new VisualElement { name = "appearance-actions" };
            actions.AddToClassList("ggf-appearance-actions");
            actions.style.flexDirection = FlexDirection.Row;
            actions.style.flexWrap = Wrap.Wrap;
            _reset = new Button(Reset) { text = "Reset to defaults", name = "appearance-reset" };
            _closeButton = new Button(Close) { text = "Close", name = "appearance-close" };
            _reset.AddToClassList("ggf-button");
            _closeButton.AddToClassList("ggf-button");
            _closeButton.AddToClassList("ggf-accent");
            _closeButton.AddToClassList("ggf-on-accent");
            _reset.style.minHeight = _closeButton.style.minHeight = 34;
            actions.Add(_reset);
            actions.Add(_closeButton);
            Root.Add(actions);
            BuildChoices();
            _appearance = _service.Attach(Root);
            _service.Changed += Refresh;
            _service.Theme.Changed += ThemeChanged;
            Refresh();
        }

        /// <summary>Releases all callbacks and appearance ownership. Closing never writes a second deferred save.</summary>
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _service.Changed -= Refresh;
            if (_service.Theme) _service.Theme.Changed -= ThemeChanged;
            ClearFields();
            _reset.clicked -= Reset;
            _closeButton.clicked -= Close;
            _appearance.Dispose();
        }

        /// <summary>Resets this view's theme to current developer defaults through the owning preference service.</summary>
        private void Reset() { if (!_disposed) _service.Reset(); }
        /// <summary>Requests view closure while its bindings are active.</summary>
        private void Close() { if (!_disposed) _close(); }
        /// <summary>Rebuilds approved choices and updates the view after an authored theme change.</summary>
        private void ThemeChanged() { if (!_disposed) { BuildChoices(); Refresh(); } }
        /// <summary>Detaches existing field callbacks before rebuilding or releasing the controls.</summary>
        private void ClearFields()
        {
            foreach (var remove in _removeCallbacks) remove();
            _removeCallbacks.Clear();
            _refreshFields.Clear();
        }

        /// <summary>Builds one field per selectable role from the currently approved identifiers and labels.</summary>
        private void BuildChoices()
        {
            ClearFields();
            _choices.Clear();
            int count = 0;
            foreach (UI_COLOR_ROLE role in Enum.GetValues(typeof(UI_COLOR_ROLE)))
            {
                var definition = _service.Theme.FindColor(role);
                if (definition == null || !definition.PlayerSelectable) continue;
                var ids = new List<string> { string.Empty };
                var labels = new List<string> { "Default" };
                foreach (var choice in definition.Choices)
                    if (choice != null && UiAppearanceService.FindChoice(definition, choice.Id) != null)
                    { ids.Add(choice.Id); labels.Add(choice.Label); }
                AddDropdown("color-" + role.ToString().ToLowerInvariant(), Friendly(role.ToString()) + " color", ids, labels,
                    () => _service.GetColorChoice(role), id => _service.SetColorChoice(role, id));
                count++;
            }
            foreach (UI_FONT_ROLE role in Enum.GetValues(typeof(UI_FONT_ROLE)))
            {
                var definition = _service.Theme.FindFont(role);
                if (definition == null || !definition.PlayerSelectable) continue;
                var ids = new List<string> { string.Empty };
                var labels = new List<string> { "Default" };
                foreach (var choice in definition.Choices)
                    if (choice != null && UiAppearanceService.FindChoice(definition, choice.Id) != null)
                    { ids.Add(choice.Id); labels.Add(choice.Label); }
                AddDropdown("font-" + role.ToString().ToLowerInvariant(), Friendly(role.ToString()) + " font", ids, labels,
                    () => _service.GetFontChoice(role), id => _service.SetFontChoice(role, id));
                count++;
            }
            if (count == 0)
            {
                var empty = new Label("The developer has not enabled appearance choices for this theme.");
                empty.AddToClassList("ggf-muted");
                empty.style.whiteSpace = WhiteSpace.Normal;
                _choices.Add(empty);
            }
        }

        /// <summary>Binds a choice field to the service and registers both refresh and cleanup for this view.</summary>
        /// <param name="name">The unique field-name suffix.</param>
        /// <param name="label">The role label displayed to the player.</param>
        /// <param name="ids">The persisted choice identifiers in display order.</param>
        /// <param name="labels">The corresponding display labels.</param>
        /// <param name="read">Reads the current approved choice identifier.</param>
        /// <param name="write">Requests saving a selected choice.</param>
        private void AddDropdown(string name, string label, List<string> ids, List<string> labels, Func<string> read, Func<string, bool> write)
        {
            var field = new DropdownField(label, labels, 0) { name = "appearance-" + name };
            field.AddToClassList("ggf-body");
            field.style.minHeight = 34;
            field.style.marginBottom = 8;
            field.style.flexDirection = FlexDirection.Column;
            field.labelElement.style.minWidth = 0;
            field.labelElement.style.whiteSpace = WhiteSpace.Normal;
            field.labelElement.style.marginBottom = 4;
            EventCallback<ChangeEvent<string>> change = evt =>
            {
                int index = labels.IndexOf(evt.newValue);
                if (!_disposed && index >= 0) write(ids[index]);
            };
            field.RegisterValueChangedCallback(change);
            _removeCallbacks.Add(() => field.UnregisterValueChangedCallback(change));
            _refreshFields.Add(() =>
            {
                int index = ids.IndexOf(read());
                field.SetValueWithoutNotify(labels[index < 0 ? 0 : index]);
            });
            _choices.Add(field);
            if (ids.Count == 1)
            {
                field.SetEnabled(false);
                var reason = new Label("No alternative choices are approved for this role.");
                reason.AddToClassList("ggf-muted");
                reason.style.whiteSpace = WhiteSpace.Normal;
                reason.style.marginBottom = 8;
                _choices.Add(reason);
            }
        }

        /// <summary>Synchronizes the dropdowns, save status and semantic styling from the active service.</summary>
        private void Refresh()
        {
            if (_disposed || _service.IsDisposed) return;
            foreach (var update in _refreshFields) update();
            _status.text = _service.Status;
            _status.EnableInClassList("ggf-error", !string.IsNullOrEmpty(_service.LastError));
            _service.Apply(Root);
        }

        /// <summary>Formats an enum role name for an appearance field label.</summary>
        /// <param name="value">The nonempty enum name.</param>
        /// <returns>The role name with spaces and sentence casing.</returns>
        private static string Friendly(string value)
        {
            string text = value.Replace('_', ' ').ToLowerInvariant();
            return char.ToUpperInvariant(text[0]) + text.Substring(1);
        }
    }
}
