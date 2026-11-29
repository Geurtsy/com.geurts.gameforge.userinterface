// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using Geurts.GameForge.God;
using UnityEngine;

namespace Geurts.GameForge.UserInterface
{
    /// <summary>Project-owned UI configuration. Preferences and navigation never mutate these assets.</summary>
    public abstract class UiAuthoringAsset : ScriptableObject
    {
        public event Action Changed;
        public static event Action<UiAuthoringAsset> ValidationRequested;

        /// <summary>Notifies live consumers after an authored change, on Unity's main thread.</summary>
        public void NotifyChanged()
        {
            if (Changed == null) return;
            foreach (Action listener in Changed.GetInvocationList())
                try { listener(); }
                catch (Exception error) { ForgeLog.Exception(error, this, "UserInterface"); }
        }

        /// <summary>Requests deferred Editor validation when authored asset data changes.</summary>
        protected virtual void OnValidate()
        {
            // Loading-thread callback: the Editor subscriber only queues a reference.
            ValidationRequested?.Invoke(this);
        }
    }
}
