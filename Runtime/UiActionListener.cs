// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using Geurts.GameForge.God;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;

namespace Geurts.GameForge.UserInterface
{
    /// <summary>Connects a menu action asset to existing scene behavior through UnityEvents.</summary>
    public sealed class UiActionListener : MonoBehaviour
    {
        [SerializeField, ForgeSection("Source"), BoxGroup("Source/Values", false), Required, DisableInPlayMode, Tooltip("Action raised by menu buttons. Set scene wiring before Play or edit its source prefab asset.")]
        private UiAction _action;
        [SerializeField, ForgeSection("Callbacks"), BoxGroup("Callbacks/Values", false), DisableInPlayMode, Tooltip("Scene callbacks use Unity's scene/prefab workflow. Menu configuration lives in automatically saved assets.")]
        private UnityEvent _onInvoke = new UnityEvent();
        private UiAction _subscribed;
        public UiAction Action => _action;
        public UnityEvent OnInvoke => _onInvoke;
        /// <summary>Assigns the explicit action while preserving persistent callbacks; Editor callers own Undo.</summary>
        /// <param name="action">Caller-supplied UiAction input selecting the action for this operation.</param>
        public void Configure(UiAction action)
        { if (Application.isPlaying) throw new System.InvalidOperationException("Configure menu actions in Edit Mode."); _action = action; }
        private void OnEnable() { _subscribed = _action; if (_subscribed) _subscribed.Invoked += Invoke; }
        private void OnDisable() { if (_subscribed) _subscribed.Invoked -= Invoke; _subscribed = null; }
        private void Invoke() { _onInvoke.Invoke(); }
    }
}
