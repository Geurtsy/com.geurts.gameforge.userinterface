// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Geurts.GameForge.UserInterface
{
    // Lazy generations reset retained ScriptableObjects even when Enter Play Mode skips domain reload.
    internal static class UiValueSession
    {
        internal static uint Generation { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void BeginSession() { unchecked { Generation++; } }
    }

    // This state is never Unity-serialized. Defaults and persistent callbacks stay on the concrete asset.
    internal sealed class UiValueState<T>
    {
        internal T Value;
        internal bool HasExplicitValue;
        internal Action<T> ValueChanged, UserChanged;
        private uint _generation;
        private bool _initialized;

        internal void Ensure(T defaultValue)
        {
            if (_initialized && _generation == UiValueSession.Generation) return;
            _initialized = true; _generation = UiValueSession.Generation;
            Value = defaultValue; HasExplicitValue = false;
            ValueChanged = UserChanged = null;
        }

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
