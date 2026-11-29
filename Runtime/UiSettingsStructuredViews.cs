// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using Geurts.GameForge.God;
using UnityEngine;
using UnityEngine.UIElements;

namespace Geurts.GameForge.UserInterface
{
    /// <summary>Owned structured editor instance. Refresh must be silent; user interaction calls only the supplied Stage delegate.</summary>
    public interface IUiSettingsStructuredView : IDisposable
    {
        VisualElement Root { get; }
        /// <summary>Silently hydrates the current staged or committed value.</summary>
        /// <param name="value">Typed candidate value.</param>
        void Refresh(ForgeSettingValue value);
    }
    /// <summary>Explicit code-owned renderer extensions, with no CLR type lookup from setting data.</summary>
    public static class UiSettingsStructuredViews
    {
        private static readonly Dictionary<string, Func<ForgeSettingDescriptor, Action<ForgeSettingValue>, IUiSettingsStructuredView>> _factories = new Dictionary<string, Func<ForgeSettingDescriptor, Action<ForgeSettingValue>, IUiSettingsStructuredView>>(StringComparer.Ordinal);
        /// <summary>Registers one renderer per codec; disposal removes only this exact registration.</summary>
        /// <param name="codec">Stable codec identity; never a CLR type name.</param>
        /// <param name="factory">Factory for the explicitly registered view.</param>
        /// <returns>An owned token that removes only this registration when disposed.</returns>
        public static IDisposable Register(string codec, Func<ForgeSettingDescriptor, Action<ForgeSettingValue>, IUiSettingsStructuredView> factory)
        {
            if (string.IsNullOrWhiteSpace(codec) || factory == null) throw new ArgumentException("A codec and renderer factory are required.");
            if (_factories.ContainsKey(codec)) throw new InvalidOperationException("Renderer already registered: " + codec);
            _factories.Add(codec, factory); return new Registration(() => { if (_factories.TryGetValue(codec, out var current) && current == factory) _factories.Remove(codec); });
        }
        /// <summary>Creates only a registered editor, or the built-in display editor for its explicit codec.</summary>
        /// <param name="definition">Immutable metadata governing the value.</param>
        /// <param name="stage">Callback that stages a proposal without applying its effect.</param>
        /// <returns>The create result described above.</returns>
        public static IUiSettingsStructuredView Create(ForgeSettingDescriptor definition, Action<ForgeSettingValue> stage)
        {
            if (_factories.TryGetValue(definition.Default.Codec, out var factory)) return factory(definition, stage);
            if (definition.Default.Codec == "DisplayConfiguration") return new DisplayView(stage);
            if (definition.Default.Codec == "DisplaySize" || definition.Default.Codec == "RefreshRate") return new PairView(definition.Default.Codec, stage);
            return null;
        }
        /// <summary>Reports known built-in or explicitly registered renderer support without creating a view.</summary>
        /// <param name="codec">Stable codec identity; never a CLR type name.</param>
        /// <returns>The supports result described above.</returns>
        public static bool Supports(string codec) => codec == "DisplayConfiguration" || codec == "DisplaySize" || codec == "RefreshRate" || codec == "InputBinding" || codec == "InputBindingList" || _factories.ContainsKey(codec);
        /// <summary>Edits the two numeric fields of the built-in size and refresh-rate codecs.</summary>
        private sealed class PairView : IUiSettingsStructuredView
        {
            private readonly IntegerField _first, _second;
            private readonly List<IDisposable> _bindings = new List<IDisposable>();
            public VisualElement Root { get; } = new VisualElement();
            /// <summary>Creates both numeric controls and stages the pair when either control changes.</summary>
            /// <param name="codec">The built-in codec identifying this pair.</param>
            /// <param name="stage">The callback that stages the candidate value.</param>
            internal PairView(string codec, Action<ForgeSettingValue> stage)
            {
                _first = new IntegerField(codec == "DisplaySize" ? "Width" : "Numerator (0 uses desktop)") { isDelayed = true };
                _second = new IntegerField(codec == "DisplaySize" ? "Height" : "Denominator") { isDelayed = true };
                Root.Add(_first); Root.Add(_second);
                void Submit() => stage(ForgeSettingValue.Structured(codec, _first.value + ";" + _second.value));
                _bindings.Add(UiControls.BindValue(_first, _ => Submit())); _bindings.Add(UiControls.BindValue(_second, _ => Submit()));
            }
            /// <summary>Hydrates the two numeric controls without emitting a new edit.</summary>
            /// <param name="value">The structured size or refresh-rate pair.</param>
            public void Refresh(ForgeSettingValue value)
            { var fields = value.Text.Split(';'); if (fields.Length != 2) throw new ArgumentException("Expected two numeric components."); _first.SetValueWithoutNotify(int.Parse(fields[0])); _second.SetValueWithoutNotify(int.Parse(fields[1])); }
            /// <summary>Releases the native control subscriptions owned by this pair view.</summary>
            public void Dispose() { foreach (var binding in _bindings) binding.Dispose(); _bindings.Clear(); }
        }
        /// <summary>Clears runtime-only structured renderer registrations at the next Play session.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => _factories.Clear();
        /// <summary>Owns removal of one explicitly registered structured settings renderer.</summary>
        private sealed class Registration : IDisposable
        {
            private Action _release;
            /// <summary>Retains the removal action for an owned renderer registration.</summary>
            /// <param name="release">The action that withdraws the exact factory.</param>
            internal Registration(Action release) { _release = release; }
            /// <summary>Removes an owned factory once.</summary>
            public void Dispose() { var release = _release; _release = null; release?.Invoke(); }
        }
        /// <summary>Edits display dimensions, window mode and refresh rate as one structured value.</summary>
        private sealed class DisplayView : IUiSettingsStructuredView
        {
            private readonly List<IDisposable> _bindings = new List<IDisposable>();
            private readonly IntegerField _width = new IntegerField("Output width") { isDelayed = true };
            private readonly IntegerField _height = new IntegerField("Output height") { isDelayed = true };
            private readonly DropdownField _mode = new DropdownField("Window mode", new List<string> { "Exclusive fullscreen", "Borderless fullscreen", "Windowed" }, 2);
            private readonly IntegerField _numerator = new IntegerField("Refresh rate numerator") { isDelayed = true };
            private readonly IntegerField _denominator = new IntegerField("Refresh rate denominator") { isDelayed = true };
            public VisualElement Root { get; } = new VisualElement();
            /// <summary>Builds the native display controls and stages a complete configuration when one changes.</summary>
            /// <param name="stage">The callback that stages the candidate configuration.</param>
            internal DisplayView(Action<ForgeSettingValue> stage)
            {
                Root.Add(_width); Root.Add(_height); Root.Add(_mode); Root.Add(_numerator); Root.Add(_denominator);
                void Submit() { int mode = _mode.index == 0 ? 0 : _mode.index == 1 ? 1 : 3; stage(ForgeSettingValue.Structured("DisplayConfiguration", _width.value + ";" + _height.value + ";" + mode + ";" + _numerator.value + ";" + _denominator.value)); }
                _bindings.Add(UiControls.BindValue(_width, _ => Submit())); _bindings.Add(UiControls.BindValue(_height, _ => Submit()));
                _bindings.Add(UiControls.BindValue(_numerator, _ => Submit())); _bindings.Add(UiControls.BindValue(_denominator, _ => Submit())); _bindings.Add(UiControls.BindValue(_mode, _ => Submit()));
            }
            /// <summary>Silently restores every display field; unsupported modes remain visibly unavailable.</summary>
            /// <param name="value">Typed candidate value.</param>
            public void Refresh(ForgeSettingValue value)
            {
                var parts = value.Text.Split(';'); if (parts.Length != 5) throw new ArgumentException("Invalid display configuration.");
                _width.SetValueWithoutNotify(int.Parse(parts[0])); _height.SetValueWithoutNotify(int.Parse(parts[1]));
                int mode = int.Parse(parts[2]); _mode.SetValueWithoutNotify(mode == 0 ? "Exclusive fullscreen" : mode == 1 ? "Borderless fullscreen" : mode == 3 ? "Windowed" : "Unavailable mode");
                _numerator.SetValueWithoutNotify(int.Parse(parts[3])); _denominator.SetValueWithoutNotify(int.Parse(parts[4]));
                _numerator.SetEnabled(mode == 0); _denominator.SetEnabled(mode == 0);
            }
            /// <summary>Releases all control subscriptions.</summary>
            public void Dispose() { foreach (var binding in _bindings) binding.Dispose(); _bindings.Clear(); }
        }
    }
}
