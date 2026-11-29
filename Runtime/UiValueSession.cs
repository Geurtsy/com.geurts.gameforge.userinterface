// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Geurts.GameForge.UserInterface
{
    // Lazy generations reset retained ScriptableObjects even when Enter Play Mode skips domain reload.
    /// <summary>Tracks Play session generations so retained channel assets can discard previous session state.</summary>
    internal static class UiValueSession
    {
        internal static uint Generation { get; private set; }
        /// <summary>Advances the generation at Unity subsystem registration even when domain reload is disabled.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void BeginSession() { unchecked { Generation++; } }
    }

    // This state is never Unity-serialized. Defaults and persistent callbacks stay on the concrete asset.
    /// <summary>Owns one typed channel's transient value and subscribers within a Play session.</summary>
    /// <typeparam name="T">The concrete value type carried by the channel.</typeparam>
    internal sealed class UiValueState<T>
    {
        internal T Value;
        internal bool HasExplicitValue;
        internal Action<T> ValueChanged, UserChanged;
        private uint _generation;
        private bool _initialized;

        /// <summary>Resets retained state and subscribers on the first use in a new Play session.</summary>
        /// <param name="defaultValue">The current authored initial value.</param>
        internal void Ensure(T defaultValue)
        {
            if (_initialized && _generation == UiValueSession.Generation) return;
            _initialized = true; _generation = UiValueSession.Generation;
            Value = defaultValue; HasExplicitValue = false;
            ValueChanged = UserChanged = null;
        }

        /// <summary>Updates the channel's explicit ownership state and notifies observers when its value changes.</summary>
        /// <param name="value">The value to retain.</param>
        /// <param name="explicitValue">Whether the channel should retain its value independently of authored defaults.</param>
        /// <returns>Whether the effective value changed.</returns>
        internal bool Set(T value, bool explicitValue)
        {
            HasExplicitValue = explicitValue;
            if (EqualityComparer<T>.Default.Equals(Value, value)) return false;
            Value = value;
            ValueChanged?.Invoke(value);
            return true;
        }
    }
}
