// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using Geurts.GameForge.God;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;

namespace Geurts.GameForge.UserInterface
{
    /// <summary>Connects user changes of a float channel to scene behavior without choosing units or saving settings.</summary>
    public sealed class UiFloatValueListener : MonoBehaviour
    {
        [SerializeField, ForgeSection("Source"), BoxGroup("Source/Values", false), Required, DisableInPlayMode, Tooltip("Float value channel. Configure scene wiring before Play or edit the source prefab.")]
        private UiFloatValue _value;
        [SerializeField, ForgeSection("Callbacks"), BoxGroup("Callbacks/Values", false), DisableInPlayMode, Tooltip("Receives the new float through UnityEvent dynamic callbacks. Game hydration via SetValue does not invoke this event.")]
        private UnityEvent<float> _onUserChanged = new UnityEvent<float>();
        private UiFloatValue _subscribed;
        private Action<float> _callback;
        private uint _subscriptionVersion;
        /// <summary>Connects a channel, replacing only this component's previous subscription. Editor callers own scene/prefab persistence.</summary>
        /// <param name="value">The UiFloatValue value checked or used by this operation; invalid inputs follow the owner&apos;s reported failure contract.</param>
        public void Configure(UiFloatValue value) { Unsubscribe(); _value = value; if (isActiveAndEnabled) Subscribe(); }
        /// <summary>Connects the configured float channel when the listener enables.</summary>
        private void OnEnable() { Subscribe(); }
        /// <summary>Releases the channel subscription when the listener disables.</summary>
        private void OnDisable() { Unsubscribe(); }
        /// <summary>Subscribes to current-session float edits and guards late callbacks against replacement.</summary>
        private void Subscribe()
        {
            Unsubscribe(); _subscribed = _value;
            if (!_subscribed) return;
            uint version = _subscriptionVersion, session = UiValueSession.Generation;
            _callback = value =>
            {
                if (version == _subscriptionVersion && session == UiValueSession.Generation && isActiveAndEnabled && _subscribed)
                    _onUserChanged.Invoke(value);
            };
            _subscribed.UserChanged += _callback;
        }
        /// <summary>Invalidates captured float callbacks and detaches the preceding subscription.</summary>
        private void Unsubscribe()
        {
            unchecked { _subscriptionVersion++; }
            if (!ReferenceEquals(_subscribed, null)) _subscribed.UserChanged -= _callback;
            _subscribed = null; _callback = null;
        }
    }
}
