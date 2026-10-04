// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using Geurts.GameForge.God;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;

namespace Geurts.GameForge.UserInterface
{
    /// <summary>Game-owned action channel with Inspector asset callbacks and optional scene listeners.</summary>
    [CreateAssetMenu(fileName = "DATA_UserInterface_Action", menuName = "Geurts Game Forge/UI Foundations/Action")]
    public sealed class UiAction : UiAuthoringAsset
    {
        [SerializeField, ForgeSection("Game callbacks"), BoxGroup("Game callbacks/Values", false), Tooltip("Persistent callbacks to project assets. Use a UiActionListener for scene callbacks, which cannot be saved in an asset.")]
        private UnityEvent _onInvoke = new UnityEvent();
        public event Action Invoked;

        /// <summary>Invokes configured asset callbacks and active scene listeners without choosing game policy.</summary>
        public void Invoke() { _onInvoke.Invoke(); Invoked?.Invoke(); }
    }
}
