// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using Geurts.GameForge.God;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Geurts.GameForge.UserInterface
{
    /// <summary>One shared binding for generated and manually placed Settings controls. Every edit stages only.</summary>
    public sealed class UiSettingsBinding : IDisposable
    {
        private readonly IForgeSettingsService _service;
        private readonly string _id;
        private readonly Label _status;
        private readonly VisualElement _input;
        private readonly List<IDisposable> _bindings = new List<IDisposable>();
        private readonly Action<ForgeSettingState> _hydrate;
        private readonly Button _reset;
        private readonly Action _resetAction;
        private bool _disposed;
        private readonly bool _supported;
        private readonly bool _observeChanges;
        private readonly CancellationTokenSource _lifetime = new CancellationTokenSource();
        public VisualElement Root { get; }
        internal string SettingId => _id;

        /// <summary>Creates an unattached row; manually authored layouts can insert this same row at any chosen position.</summary>
        /// <param name="service">Optional shared Settings service.</param>
        /// <param name="settingId">Stable identity of the setting to bind or edit.</param>
        public UiSettingsBinding(IForgeSettingsService service, string settingId)
            : this(service, settingId, true, null) { }

        /// <summary>Creates a row from a supplied snapshot, with optional standalone notifications.</summary>
        /// <param name="service">Settings service used for explicit row actions.</param>
        /// <param name="state">Current state of the row's setting from the owning view's snapshot.</param>
        /// <param name="observeChanges">Whether this row receives change notifications directly.</param>
        internal UiSettingsBinding(IForgeSettingsService service, ForgeSettingState state, bool observeChanges = false)
            : this(service, state.Definition.Id, observeChanges, state) { }

        /// <summary>Builds a row from a supplied state or by looking up its standalone setting identity.</summary>
        /// <param name="service">Settings service used for reads and explicit row actions.</param>
        /// <param name="settingId">Stable definition identity.</param>
        /// <param name="observeChanges">Whether the row subscribes directly to Settings changes.</param>
        /// <param name="initialState">Current state supplied by a screen, or null for a standalone row.</param>
        private UiSettingsBinding(IForgeSettingsService service, string settingId, bool observeChanges, ForgeSettingState initialState)
        {
            _service = service ?? throw new ArgumentNullException(nameof(service));
            _id = settingId;
            _observeChanges = observeChanges;
            var state = initialState ?? Read() ?? throw new ArgumentException("Unknown setting: " + settingId);
            var definition = state.Definition;
            _supported = definition.Default.Type != FORGE_SETTING_TYPE.STRUCTURED;
            Root = new VisualElement { name = "setting-" + settingId }; Root.AddToClassList("geurts-settings-row");
            Root.Add(new Label(definition.Label) { tooltip = definition.Description });
            var description = new Label(definition.Description); description.style.whiteSpace = WhiteSpace.Normal; Root.Add(description);
            switch (definition.Default.Type)
            {
                case FORGE_SETTING_TYPE.BOOLEAN:
                    var toggle = new Toggle { name = "value" }; _input = toggle; _hydrate = stateNow => toggle.SetValueWithoutNotify(stateNow.DisplayValue.AsBoolean()); Root.Add(toggle);
                    _bindings.Add(UiControls.BindToggle(Root, "value", value => Stage(ForgeSettingValue.Boolean(value)))); break;
                case FORGE_SETTING_TYPE.INTEGER:
                    if (definition.UiHint == "slider")
                    {
                        var slider = new SliderInt((int)definition.Minimum, (int)definition.Maximum) { name = "value", showInputField = true };
                        _input = slider; _hydrate = stateNow => slider.SetValueWithoutNotify(stateNow.DisplayValue.AsInteger()); Root.Add(slider);
                        _bindings.Add(UiControls.BindValue(slider, value => Stage(ForgeSettingValue.Integer(value)))); break;
                    }
                    var integer = new IntegerField { name = "value", isDelayed = true }; _input = integer; _hydrate = stateNow => integer.SetValueWithoutNotify(stateNow.DisplayValue.AsInteger()); Root.Add(integer);
                    _bindings.Add(UiControls.BindValue(integer, value => Stage(ForgeSettingValue.Integer(value)))); break;
                case FORGE_SETTING_TYPE.FLOAT:
                    if (definition.UiHint == "slider")
                    {
                        var slider = new Slider((float)definition.Minimum, (float)definition.Maximum) { name = "value", showInputField = true };
                        _input = slider; _hydrate = stateNow => slider.SetValueWithoutNotify((float)stateNow.DisplayValue.AsNumber()); Root.Add(slider);
                        _bindings.Add(UiControls.BindValue(slider, value => Stage(ForgeSettingValue.Float(value)))); break;
                    }
                    var number = new DoubleField { name = "value", isDelayed = true }; _input = number; _hydrate = stateNow => number.SetValueWithoutNotify(stateNow.DisplayValue.AsNumber()); Root.Add(number);
                    _bindings.Add(UiControls.BindValue(number, value => { try { Stage(ForgeSettingValue.Float(value)); } catch (ArgumentException error) { _status.text = error.Message; } })); break;
                case FORGE_SETTING_TYPE.CHOICE:
                    var choice = new DropdownField { name = "value", choices = definition.Choices.ToList() }; _input = choice;
                    _hydrate = stateNow =>
                    {
                        string value = stateNow.DisplayValue.Text;
                        choice.SetValueWithoutNotify(definition.Choices.Contains(value) ? value : "Unavailable: " + value);
                    }; Root.Add(choice);
                    _bindings.Add(UiControls.BindDropdown(Root, "value", value => Stage(ForgeSettingValue.String(value, true)))); break;
                case FORGE_SETTING_TYPE.STRING:
                    var text = new TextField { name = "value", isDelayed = true, maxLength = definition.MaximumLength }; _input = text; _hydrate = stateNow => text.SetValueWithoutNotify(stateNow.DisplayValue.Text); Root.Add(text);
                    _bindings.Add(UiControls.BindValue(text, value => Stage(ForgeSettingValue.String(value)))); break;
                default:
                    if (definition.Default.Codec == "InputBindingList" && service is IForgeSettingsCapture additionalCapture && additionalCapture.CanCapture(_id))
                    {
                        var control = new VisualElement(); var current = new Label(); var rows = new VisualElement(); control.Add(current); control.Add(rows);
                        control.Add(new Button(() => Capture(additionalCapture)) { text = "Add Binding", name = "add_binding" });
                        _input = control; _supported = true;
                        _hydrate = stateNow =>
                        {
                            current.text = "Current: " + AdditionalLabel(stateNow.Effective ?? stateNow.Committed ?? definition.Default);
                            rows.Clear();
                            var fields = stateNow.DisplayValue.Text.Split('|'); if (fields.Length != 2) throw new ArgumentException("Invalid alternate binding list.");
                            var entries = fields[1].Length == 0 ? Array.Empty<string>() : fields[1].Split(';');
                            if (entries.Length == 0) rows.Add(new Label("No additional bindings."));
                            foreach (string entry in entries)
                            {
                                var row = new VisualElement(); row.style.flexDirection = FlexDirection.Row;
                                row.Add(new Label(ControlLabel(Encoding.UTF8.GetString(Convert.FromBase64String(entry.Split(',')[1])))));
                                row.Add(new Button(() =>
                                {
                                    // Read the shared draft at click time; another view may already have changed this list.
                                    var latest = Read().DisplayValue.Text.Split('|');
                                    Stage(ForgeSettingValue.Structured("InputBindingList", latest[0] + "|" + string.Join(";", latest[1].Split(';').Where(item => item.Length > 0 && item.Split(',')[0] != entry.Split(',')[0]))));
                                }) { text = "Remove Binding", name = "remove_binding" });
                                rows.Add(row);
                            }
                            UiSettingsPresentation.Decorate(rows);
                        };
                    }
                    else if (definition.Default.Codec == "InputBinding" && service is IForgeSettingsCapture capture && capture.CanCapture(_id))
                    {
                        var control = new VisualElement(); var label = new Label(); control.Add(label);
                        var button = new Button(() => Capture(capture)) { text = "Change Binding", name = "change_binding" }; control.Add(button);
                        control.Add(new Button(() =>
                        {
                            var fields = Read().DisplayValue.Text.Split('|'); fields[2] = "";
                            Stage(ForgeSettingValue.Structured("InputBinding", string.Join("|", fields)));
                        }) { text = "Remove Binding", name = "remove_binding" });
                        _input = control; _supported = true;
                        _hydrate = stateNow =>
                        {
                            var active = stateNow.Effective ?? stateNow.Committed ?? definition.Default;
                            label.text = "Current: " + BindingLabel(active) + "\nSelected: " + BindingLabel(stateNow.DisplayValue);
                        };
                    }
                    else
                    {
                        var structured = UiSettingsStructuredViews.Create(definition, Stage);
                        if (structured != null) { _input = structured.Root; _hydrate = stateNow => structured.Refresh(stateNow.DisplayValue); _bindings.Add(structured); _supported = true; }
                        else { _input = new Label("A renderer for " + definition.Default.Codec + " must be registered by the owner."); _hydrate = value => { }; }
                    }
                    Root.Add(_input); break;
            }
            if (!string.IsNullOrEmpty(definition.Units)) Root.Add(new Label(definition.Units));
            _status = new Label { name = "setting-status" }; _status.style.whiteSpace = WhiteSpace.Normal; Root.Add(_status);
            _resetAction = () => { string error = _service.Reset(_id); if (error != null) _status.text = error; };
            _reset = new Button(_resetAction) { text = "Reset to Default", name = "reset-default" }; Root.Add(_reset);
            if (_observeChanges) _service.Changed += Refresh;
            Refresh(state);
        }
        /// <summary>Captures through the shared service; cancellation and teardown leave accepted bindings untouched.</summary>
        private async void Capture(IForgeSettingsCapture capture)
        {
            try
            {
                _status.text = "Press a control. Escape cancels capture.";
                string error = await capture.CaptureAsync(_id, _lifetime.Token);
                if (!_disposed) { Refresh(); if (error != null) _status.text = error; }
            }
            catch (Exception error) { if (!_disposed) _status.text = error.Message; }
        }
        /// <summary>Formats a concrete control path using the installed Input System's player-facing names.</summary>
        private static string ControlLabel(string path) => string.IsNullOrEmpty(path) ? "Unbound" : InputControlPath.ToHumanReadableString(path, InputControlPath.HumanReadableStringOptions.OmitDevice);
        /// <summary>Reads the published per-binding persistence payload for presentation only.</summary>
        private static string BindingLabel(ForgeSettingValue value)
        { var fields = value.Text.Split('|'); return fields.Length == 5 ? ControlLabel(Encoding.UTF8.GetString(Convert.FromBase64String(fields[2]))) : "Invalid binding"; }
        /// <summary>Formats the complete accepted alternate list without interpreting it as executable data.</summary>
        private static string AdditionalLabel(ForgeSettingValue value)
        {
            var fields = value.Text.Split('|'); if (fields.Length != 2) return "Invalid bindings";
            return fields[1].Length == 0 ? "None" : string.Join(", ", fields[1].Split(';').Select(item => ControlLabel(Encoding.UTF8.GetString(Convert.FromBase64String(item.Split(',')[1])))));
        }
        /// <summary>Reads the current Settings state associated with this view binding.</summary>
        /// <returns>The matching state or null when its owner is unavailable.</returns>
        private ForgeSettingState Read() => _service.Snapshot().FirstOrDefault(state => state.Definition.Id == _id);
        /// <summary>Stages a control edit with the Settings owner and presents any rejection.</summary>
        /// <param name="value">The proposed typed setting value.</param>
        private void Stage(ForgeSettingValue value) { string error = _service.Stage(_id, value); Refresh(); if (error != null) _status.text = error; }
        /// <summary>Synchronizes the control, availability and save status from the current Settings snapshot.</summary>
        private void Refresh()
        {
            if (!_disposed) Refresh(Read());
        }

        /// <summary>Hydrates this row from the state already read by its owner.</summary>
        /// <param name="state">Current immutable state, or null when its definition is unavailable.</param>
        internal void Refresh(ForgeSettingState state)
        {
            if (_disposed) return;
            if (state == null) { _input.SetEnabled(false); _status.text = "Definition unavailable."; return; }
            try { _hydrate(state); } catch (Exception error) { _input.SetEnabled(false); _status.text = "Cannot display the current value: " + error.Message; return; }
            _input.SetEnabled(state.Available && _supported && !_service.IsBusy); _reset.SetEnabled(!_service.IsBusy);
            Root.style.display = !state.Available && state.Definition.HideUnavailable ? DisplayStyle.None : DisplayStyle.Flex;
            string source = state.Pending != null ? (state.PendingDefault ? "Pending Default. " : "Pending override. ") : (state.FollowsDefault ? "Following Default. " : "Explicit override. ");
            string active = state.Definition.Default.Type == FORGE_SETTING_TYPE.STRUCTURED ? "" : "Active: " + (state.Effective?.Text ?? "Unknown") + ". ";
            _status.text = source + active + (state.Deferred ? "Waiting for " + state.Definition.Timing + ". " : "") + (!state.IsSaved ? "Not saved. " : "") + state.Message;
        }
        /// <summary>Removes only this view's bindings and leaves shared pending state intact.</summary>
        public void Dispose()
        { if (_disposed) return; _disposed = true; _lifetime.Cancel(); if (_observeChanges) _service.Changed -= Refresh; _reset.clicked -= _resetAction; foreach (var binding in _bindings) binding.Dispose(); _bindings.Clear(); }
    }
}
