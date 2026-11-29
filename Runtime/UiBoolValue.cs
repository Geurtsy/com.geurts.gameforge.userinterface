// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using Geurts.GameForge.God;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;

namespace Geurts.GameForge.UserInterface
{
    /// <summary>Shared session-only boolean value; the game owns actual setting behavior and persistence.</summary>
    [CreateAssetMenu(fileName = "DATA_UserInterface_BoolValue", menuName = "Geurts Game Forge/UI Foundations/Boolean Value")]
    public sealed class UiBoolValue : UiAuthoringAsset
    {
        [SerializeField, ForgeSection("Default"), BoxGroup("Default/Values", false), Tooltip("Initial value for each player launch or Play session. Runtime changes never overwrite this default.")]
        private bool _defaultValue;
        [SerializeField, ForgeSection("User changes"), BoxGroup("User changes/Values", false), Tooltip("Persistent asset callbacks for user changes only. Use a Boolean Value Listener to target scene objects.")]
        private UnityEvent<bool> _onUserChanged = new UnityEvent<bool>();
        private readonly UiValueState<bool> _state = new UiValueState<bool>();
        /// <summary>The authored initial value; runtime methods do not overwrite it.</summary>
        public bool DefaultValue => _defaultValue;
        /// <summary>This Play session's current value, retained while menus close and reopen.</summary>
        public bool Value { get { Ensure(); return _state.Value; } }
        /// <summary>Synchronizes views after any actual value change, including silent game hydration and reset.</summary>
        public event Action<bool> ValueChanged
        { add { Ensure(); _state.ValueChanged += value; } remove { _state.ValueChanged -= value; } }
        /// <summary>Game notification emitted only by SubmitValue when the value changes.</summary>
        public event Action<bool> UserChanged
        { add { Ensure(); _state.UserChanged += value; } remove { _state.UserChanged -= value; } }

        /// <summary>Configures the authored default. Editor callers own Undo and persistence; existing explicit runtime values are retained.</summary>
        /// <param name="value">Initial value for a new session or silent reset.</param>
        public void ConfigureDefault(bool value) { _defaultValue = value; RefreshDefault(); }
        /// <summary>Hydrates game-owned state and synchronizes visible controls without invoking user-change callbacks or saving.</summary>
        /// <param name="value">Current value supplied by the game.</param>
        public void SetValue(bool value) { Ensure(); _state.Set(value, true); }
        /// <summary>Updates runtime state and invokes user callbacks only when the value actually changes. Does not save settings.</summary>
        /// <param name="value">New value selected by the user.</param>
        public void SubmitValue(bool value)
        {
            Ensure();
            if (!_state.Set(value, true)) return;
            _onUserChanged.Invoke(value); _state.UserChanged?.Invoke(value);
        }
        /// <summary>Restores the authored default and synchronizes controls without invoking user-change callbacks.</summary>
        public void ResetValue() { Ensure(); _state.Set(_defaultValue, false); }
        /// <summary>Initializes the boolean channel for the current Play session from its authored default.</summary>
        private void Ensure() { _state.Ensure(_defaultValue); }
        /// <summary>Subscribes once to authored default changes for this boolean asset.</summary>
        private void OnEnable() { Changed -= RefreshDefault; Changed += RefreshDefault; }
        /// <summary>Stops observing authored default changes while this asset is disabled.</summary>
        private void OnDisable() { Changed -= RefreshDefault; }
        /// <summary>Applies an authored boolean default only while the session still follows defaults.</summary>
        private void RefreshDefault() { Ensure(); if (!_state.HasExplicitValue) _state.Set(_defaultValue, false); }
    }
}
