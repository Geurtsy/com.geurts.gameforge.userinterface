// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using Geurts.GameForge.God;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;

namespace Geurts.GameForge.UserInterface
{
    /// <summary>Shared session-only finite float value; the game owns its units, actual setting behavior and persistence.</summary>
    [CreateAssetMenu(fileName = "DATA_UserInterface_FloatValue", menuName = "Geurts Game Forge/UI Foundations/Float Value")]
    public sealed class UiFloatValue : UiAuthoringAsset
    {
        [SerializeField, ForgeSection("Default"), BoxGroup("Default/Values", false), ValidateInput(nameof(IsFinite), "Choose a finite default."), Tooltip("Initial finite value for each player launch or Play session. Runtime changes never overwrite it.")]
        private float _defaultValue;
        [SerializeField, ForgeSection("User changes"), BoxGroup("User changes/Values", false), Tooltip("Persistent asset callbacks for user changes only. Use a Float Value Listener to target scene objects.")]
        private UnityEvent<float> _onUserChanged = new UnityEvent<float>();
        private readonly UiValueState<float> _state = new UiValueState<float>();
        /// <summary>The authored initial value; runtime methods do not overwrite it.</summary>
        public float DefaultValue => _defaultValue;
        /// <summary>This Play session's current finite value, retained while menus close and reopen.</summary>
        public float Value { get { Ensure(); return _state.Value; } }
        /// <summary>Synchronizes views after any actual value change, including silent game hydration and reset.</summary>
        public event Action<float> ValueChanged
        { add { Ensure(); _state.ValueChanged += value; } remove { _state.ValueChanged -= value; } }
        /// <summary>Game notification emitted only by SubmitValue when the value changes.</summary>
        public event Action<float> UserChanged
        { add { Ensure(); _state.UserChanged += value; } remove { _state.UserChanged -= value; } }

        /// <summary>Configures a finite authored default. Editor callers own Undo and persistence; existing explicit runtime values are retained.</summary>
        /// <param name="value">Finite initial value for a new session or silent reset.</param>
        public void ConfigureDefault(float value) { RequireFinite(value); _defaultValue = value; RefreshDefault(); }
        /// <summary>Hydrates finite game-owned state and synchronizes controls without user-change callbacks or saving.</summary>
        /// <param name="value">Finite current value supplied by the game.</param>
        public void SetValue(float value) { RequireFinite(value); Ensure(); _state.Set(value, true); }
        /// <summary>Updates finite runtime state and invokes user callbacks only on an actual change. Does not save settings.</summary>
        /// <param name="value">Finite new value selected by the user.</param>
        public void SubmitValue(float value)
        {
            RequireFinite(value); Ensure();
            if (!_state.Set(value, true)) return;
            _onUserChanged.Invoke(value); _state.UserChanged?.Invoke(value);
        }
        /// <summary>Restores the finite authored default and synchronizes controls without user-change callbacks.</summary>
        public void ResetValue() { Ensure(); _state.Set(_defaultValue, false); }
        /// <summary>Pure finite-value predicate used by authoring and the existing runtime contract.</summary>
        /// <param name="value">The float value checked or used by this operation; invalid inputs follow the owner&apos;s reported failure contract.</param>
        /// <returns>True when the requested condition or operation succeeds; otherwise false according to the owning operation&apos;s status.</returns>
        public static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        /// <summary>Rejects non-finite values at the float channel boundary.</summary>
        /// <param name="value">The value to validate.</param>
        private static void RequireFinite(float value)
        { if (!IsFinite(value)) throw new ArgumentOutOfRangeException(nameof(value), "UI float values must be finite."); }
        /// <summary>Validates the default and initializes the float channel for this Play session.</summary>
        private void Ensure() { RequireFinite(_defaultValue); _state.Ensure(_defaultValue); }
        /// <summary>Subscribes once to authored default changes for this float asset.</summary>
        private void OnEnable() { Changed -= RefreshDefault; Changed += RefreshDefault; }
        /// <summary>Stops observing authored default changes while this asset is disabled.</summary>
        private void OnDisable() { Changed -= RefreshDefault; }
        /// <summary>Applies an authored float default only while the session still follows defaults.</summary>
        private void RefreshDefault() { Ensure(); if (!_state.HasExplicitValue) _state.Set(_defaultValue, false); }
    }
}
