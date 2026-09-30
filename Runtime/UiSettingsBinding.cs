// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using Geurts.GameForge.God;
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
        private readonly Action<ForgeSettingValue> _hydrate;
        private readonly Button _reset;
        private readonly Action _resetAction;
        private bool _disposed;
        private readonly bool _supported;
        private readonly CancellationTokenSource _lifetime = new CancellationTokenSource();
        public VisualElement Root { get; }

        /// <summary>Creates an unattached row; manually authored layouts can insert this same row at any chosen position.</summary>
        /// <param name="service">Optional shared Settings service.</param>
        /// <param name="settingId">Stable identity of the setting to bind or edit.</param>
        public UiSettingsBinding(IForgeSettingsService service, string settingId)
        {
            _service = service ?? throw new ArgumentNullException(nameof(service)); _id = settingId;
            var state = Read() ?? throw new ArgumentException("Unknown setting: " + settingId); var definition = state.Definition;
            _supported = definition.Default.Type != FORGE_SETTING_TYPE.STRUCTURED;
            Root = new VisualElement { name = "setting-" + settingId }; Root.AddToClassList("geurts-settings-row");
            Root.Add(new Label(definition.Label) { tooltip = definition.Description });
            var description = new Label(definition.Description); description.style.whiteSpace = WhiteSpace.Normal; Root.Add(description);
            switch (definition.Default.Type)
            {
                case FORGE_SETTING_TYPE.BOOLEAN:
                    var toggle = new Toggle { name = "value" }; _input = toggle; _hydrate = value => toggle.SetValueWithoutNotify(value.AsBoolean()); Root.Add(toggle);
                    _bindings.Add(UiControls.BindToggle(Root, "value", value => Stage(ForgeSettingValue.Boolean(value)))); break;
                case FORGE_SETTING_TYPE.INTEGER:
                    if (definition.UiHint == "slider")
                    {
                        var slider = new SliderInt((int)definition.Minimum, (int)definition.Maximum) { name = "value", showInputField = true };
                        _input = slider; _hydrate = value => slider.SetValueWithoutNotify(value.AsInteger()); Root.Add(slider);
                        _bindings.Add(UiControls.BindValue(slider, value => Stage(ForgeSettingValue.Integer(value)))); break;
                    }
                    var integer = new IntegerField { name = "value", isDelayed = true }; _input = integer; _hydrate = value => integer.SetValueWithoutNotify(value.AsInteger()); Root.Add(integer);
                    _bindings.Add(UiControls.BindValue(integer, value => Stage(ForgeSettingValue.Integer(value)))); break;
                case FORGE_SETTING_TYPE.FLOAT:
                    if (definition.UiHint == "slider")
                    {
                        var slider = new Slider((float)definition.Minimum, (float)definition.Maximum) { name = "value", showInputField = true };
                        _input = slider; _hydrate = value => slider.SetValueWithoutNotify((float)value.AsNumber()); Root.Add(slider);
                        _bindings.Add(UiControls.BindValue(slider, value => Stage(ForgeSettingValue.Float(value)))); break;
                    }
                    var number = new DoubleField { name = "value", isDelayed = true }; _input = number; _hydrate = value => number.SetValueWithoutNotify(value.AsNumber()); Root.Add(number);
                    _bindings.Add(UiControls.BindValue(number, value => { try { Stage(ForgeSettingValue.Float(value)); } catch (ArgumentException error) { _status.text = error.Message; } })); break;
                case FORGE_SETTING_TYPE.CHOICE:
                    var choice = new DropdownField { name = "value", choices = definition.Choices.ToList() }; _input = choice;
                    _hydrate = value => { choice.SetValueWithoutNotify(definition.Choices.Contains(value.Text) ? value.Text : "Unavailable: " + value.Text); }; Root.Add(choice);
                    _bindings.Add(UiControls.BindDropdown(Root, "value", value => Stage(ForgeSettingValue.String(value, true)))); break;
                case FORGE_SETTING_TYPE.STRING:
                    var text = new TextField { name = "value", isDelayed = true, maxLength = definition.MaximumLength }; _input = text; _hydrate = value => text.SetValueWithoutNotify(value.Text); Root.Add(text);
                    _bindings.Add(UiControls.BindValue(text, value => Stage(ForgeSettingValue.String(value)))); break;
                default:
                    if (definition.Default.Codec == "InputBinding" && service is IForgeSettingsCapture capture && capture.CanCapture(_id))
                    {
                        var control = new VisualElement(); var label = new Label(); control.Add(label);
                        var button = new Button(async () =>
                        {
                            try { _status.text = "Press a control. Escape cancels; capture times out after 10 seconds."; string error = await capture.CaptureAsync(_id, _lifetime.Token); if (!_disposed) { Refresh(); if (error != null) _status.text = error; } }
                            catch (Exception error) { if (!_disposed) _status.text = error.Message; }
                        }) { text = "Change Binding" }; control.Add(button); _input = control; _supported = true;
                        _hydrate = value => { var parts = value.Text.Split('|'); label.text = parts.Length == 5 ? Encoding.UTF8.GetString(Convert.FromBase64String(parts[2])) : "Invalid binding"; };
                    }
                    else
                    {
                        var structured = UiSettingsStructuredViews.Create(definition, Stage);
                        if (structured != null) { _input = structured.Root; _hydrate = structured.Refresh; _bindings.Add(structured); _supported = true; }
                        else { _input = new Label("A renderer for " + definition.Default.Codec + " must be registered by the owner."); _hydrate = value => { }; }
                    }
                    Root.Add(_input); break;
            }
            if (!string.IsNullOrEmpty(definition.Units)) Root.Add(new Label(definition.Units));
            _status = new Label { name = "setting-status" }; _status.style.whiteSpace = WhiteSpace.Normal; Root.Add(_status);
            _resetAction = () => { string error = _service.Reset(_id); if (error != null) _status.text = error; };
            _reset = new Button(_resetAction) { text = "Reset to Default", name = "reset-default" }; Root.Add(_reset);
            _service.Changed += Refresh; Refresh();
        }
        private ForgeSettingState Read() => _service.Snapshot().FirstOrDefault(state => state.Definition.Id == _id);
        private void Stage(ForgeSettingValue value) { string error = _service.Stage(_id, value); Refresh(); if (error != null) _status.text = error; }
        private void Refresh()
        {
            if (_disposed) return; var state = Read();
            if (state == null) { _input.SetEnabled(false); _status.text = "Definition unavailable."; return; }
            try { _hydrate(state.DisplayValue); } catch (Exception error) { _input.SetEnabled(false); _status.text = "Cannot display the current value: " + error.Message; return; }
            _input.SetEnabled(state.Available && _supported && !_service.IsBusy); _reset.SetEnabled(!_service.IsBusy);
            Root.style.display = !state.Available && state.Definition.HideUnavailable ? DisplayStyle.None : DisplayStyle.Flex;
            string source = state.Pending != null ? (state.PendingDefault ? "Pending Default. " : "Pending override. ") : (state.FollowsDefault ? "Following Default. " : "Explicit override. ");
            string active = state.Definition.Default.Type == FORGE_SETTING_TYPE.STRUCTURED ? "" : "Active: " + (state.Effective?.Text ?? "Unknown") + ". ";
            _status.text = source + active + (state.Deferred ? "Waiting for " + state.Definition.Timing + ". " : "") + (!state.IsSaved ? "Not saved. " : "") + state.Message;
        }
        /// <summary>Removes only this view's bindings and leaves shared pending state intact.</summary>
        public void Dispose()
        { if (_disposed) return; _disposed = true; _lifetime.Cancel(); _service.Changed -= Refresh; _reset.clicked -= _resetAction; foreach (var binding in _bindings) binding.Dispose(); _bindings.Clear(); }
    }
}
