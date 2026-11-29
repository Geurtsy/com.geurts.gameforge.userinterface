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
        /// <summary>Subscribes to the configured action for the enabled lifetime.</summary>
        private void OnEnable() { _subscribed = _action; if (_subscribed) _subscribed.Invoked += Invoke; }
        /// <summary>Detaches the exact action subscription retained for this lifetime.</summary>
        private void OnDisable() { if (_subscribed) _subscribed.Invoked -= Invoke; _subscribed = null; }
        /// <summary>Invokes the Inspector-configured listener callbacks for the selected action.</summary>
        private void Invoke() { _onInvoke.Invoke(); }
    }
}
