// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Linq;
using Geurts.GameForge.God;
using UnityEngine.UIElements;

namespace Geurts.GameForge.UserInterface
{
    /// <summary>View-owned optional connection for manually ordered setting controls, including provider startup in either order.</summary>
    public sealed class UiSettingsSlot : IDisposable
    {
        private readonly VisualElement _container;
        private readonly string _id;
        private readonly Label _message = new Label("Settings provider unavailable.");
        private BrickRegistry _registry;
        private Action _unsubscribeCapabilities;
        private IForgeSettingsService _service;
        private UiSettingsBinding _binding;
        private bool _disposed;
        /// <summary>Attaches only owned elements to the supplied placeholder. No existing child or menu state is deleted.</summary>
        /// <param name="container">Author-selected visual container for this binding.</param>
        /// <param name="settingId">Stable identity of the setting to bind or edit.</param>
        public UiSettingsSlot(VisualElement container, string settingId)
        {
            _container = container ?? throw new ArgumentNullException(nameof(container)); _id = settingId;
            _message.style.whiteSpace = WhiteSpace.Normal; container.Add(_message);
            BrickHost.CurrentChanged += Connect;
            try { Connect(); }
            catch { Dispose(); throw; }
        }
        /// <summary>Follows the current registry and rebinds this slot when its provider changes.</summary>
        private void Connect()
        {
            if (_disposed) return;
            var current = BrickHost.Current;
            if (!ReferenceEquals(_registry, current))
            {
                _unsubscribeCapabilities?.Invoke();
                _registry = current;
                _unsubscribeCapabilities = _registry?.Subscribe<CapabilityChanged>(OnCapabilityChanged);
            }
            IForgeSettingsService service = null; _registry?.TryGet(out service);
            if (!ReferenceEquals(service, _service))
            {
                if (_service != null) _service.Changed -= Refresh;
                ReleaseBinding(); _service = service;
                if (_service != null) _service.Changed += Refresh;
            }
            Refresh();
        }

        /// <summary>Reconnects only when the optional Settings service is published or withdrawn.</summary>
        /// <param name="change">The registry notification identifying the changed capability.</param>
        private void OnCapabilityChanged(CapabilityChanged change)
        {
            if (change.Contract == typeof(IForgeSettingsService)) Connect();
        }

        /// <summary>Creates this slot's row when the selected definition becomes available.</summary>
        private void Refresh()
        {
            if (_disposed) return;
            if (_service == null) { _message.text = "Settings provider unavailable. Enable Settings to use " + _id + "."; return; }
            if (_binding != null) return;
            var state = _service.Snapshot().FirstOrDefault(candidate => candidate.Definition.Id == _id);
            if (state == null) { _message.text = "Definition unavailable: " + _id; return; }
            _binding = new UiSettingsBinding(_service, state, observeChanges: true);
            _container.Add(_binding.Root); _message.style.display = DisplayStyle.None;
        }
        /// <summary>Releases only this slot's bound control and restores its availability message.</summary>
        private void ReleaseBinding() { if (_binding != null) { _binding.Root.RemoveFromHierarchy(); _binding.Dispose(); _binding = null; } _message.style.display = DisplayStyle.Flex; }
        /// <summary>Releases this view's callbacks and owned row without clearing shared staged values.</summary>
        public void Dispose()
        {
            if (_disposed) return; _disposed = true;
            BrickHost.CurrentChanged -= Connect;
            _unsubscribeCapabilities?.Invoke(); _unsubscribeCapabilities = null;
            if (_service != null) _service.Changed -= Refresh;
            ReleaseBinding(); _message.RemoveFromHierarchy(); _service = null; _registry = null;
        }
    }
}
