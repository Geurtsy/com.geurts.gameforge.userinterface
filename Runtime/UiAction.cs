// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;

namespace Geurts.GameForge.UserInterface
{
    /// <summary>Game-owned action channel with Inspector asset callbacks and optional scene listeners.</summary>
    [CreateAssetMenu(fileName = "UI_Action", menuName = "Geurts Game Forge/UI Foundations/Action")]
    public sealed class UiAction : UiAuthoringAsset
    {
        [SerializeField, BoxGroup("Game callbacks"), Tooltip("Persistent callbacks to project assets. Use a UiActionListener for scene callbacks, which cannot be saved in an asset.")]
        private UnityEvent _onInvoke = new UnityEvent();
        public event Action Invoked;

        /// <summary>Invokes configured asset callbacks and active scene listeners without choosing game policy.</summary>
        public void Invoke() { _onInvoke.Invoke(); Invoked?.Invoke(); }
    }
}
