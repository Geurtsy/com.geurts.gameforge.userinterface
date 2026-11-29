// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using Geurts.GameForge.God;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;

namespace Geurts.GameForge.UserInterface
{
    /// <summary>Shared session-only string value; consumers own choice validation, game behavior and persistence.</summary>
    [CreateAssetMenu(fileName = "DATA_UserInterface_StringValue", menuName = "Geurts Game Forge/UI Foundations/String Value")]
    public sealed class UiStringValue : UiAuthoringAsset
    {
        [SerializeField, ForgeSection("Default"), BoxGroup("Default/Values", false), Tooltip("Initial string for each player launch or Play session. Runtime changes never overwrite this default.")]
        private string _defaultValue = string.Empty;
        [SerializeField, ForgeSection("User changes"), BoxGroup("User changes/Values", false), Tooltip("Persistent asset callbacks for user changes only. Use a String Value Listener to target scene objects.")]
        private UnityEvent<string> _onUserChanged = new UnityEvent<string>();
        private readonly UiValueState<string> _state = new UiValueState<string>();
        /// <summary>The authored initial value; runtime methods do not overwrite it.</summary>
        public string DefaultValue => _defaultValue;
        /// <summary>This Play session's current value, retained while menus close and reopen.</summary>
        public string Value { get { Ensure(); return _state.Value; } }
        /// <summary>Synchronizes views after any actual value change, including silent game hydration and reset.</summary>
        public event Action<string> ValueChanged
        { add { Ensure(); _state.ValueChanged += value; } remove { _state.ValueChanged -= value; } }
        /// <summary>Game notification emitted only by SubmitValue when the value changes.</summary>
        public event Action<string> UserChanged
        { add { Ensure(); _state.UserChanged += value; } remove { _state.UserChanged -= value; } }

        /// <summary>Configures the authored default. Editor callers own Undo and persistence; explicit runtime values are retained.</summary>
        /// <param name="value">Non-null initial value; empty strings are supported by the channel.</param>
        public void ConfigureDefault(string value) { RequireValue(value); _defaultValue = value; RefreshDefault(); }
        /// <summary>Hydrates game state and synchronizes controls without invoking user-change callbacks or saving.</summary>
        /// <param name="value">Non-null current value supplied by the game.</param>
        public void SetValue(string value) { RequireValue(value); Ensure(); _state.Set(value, true); }
        /// <summary>Updates runtime state and invokes user callbacks only on an actual ordinal string change. Does not save.</summary>
        /// <param name="value">Non-null new value selected by the user.</param>
        public void SubmitValue(string value)
        {
            RequireValue(value); Ensure();
            if (!_state.Set(value, true)) return;
            _onUserChanged.Invoke(value); _state.UserChanged?.Invoke(value);
        }
        /// <summary>Restores the authored default and synchronizes controls without user-change callbacks.</summary>
        public void ResetValue() { Ensure(); _state.Set(_defaultValue, false); }
        /// <summary>Rejects null values at the string channel boundary.</summary>
        /// <param name="value">The string to validate.</param>
        private static void RequireValue(string value) { if (value == null) throw new ArgumentNullException(nameof(value), "UI string values must not be null."); }
        /// <summary>Validates the default and initializes the string channel for this Play session.</summary>
        private void Ensure() { RequireValue(_defaultValue); _state.Ensure(_defaultValue); }
        /// <summary>Subscribes once to authored default changes for this string asset.</summary>
        private void OnEnable() { Changed -= RefreshDefault; Changed += RefreshDefault; }
        /// <summary>Stops observing authored default changes while this asset is disabled.</summary>
        private void OnDisable() { Changed -= RefreshDefault; }
        /// <summary>Applies an authored string default only while the session still follows defaults.</summary>
        private void RefreshDefault() { Ensure(); if (!_state.HasExplicitValue) _state.Set(_defaultValue, false); }
    }
}
