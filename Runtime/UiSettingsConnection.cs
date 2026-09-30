// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using Geurts.GameForge.God;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Geurts.GameForge.UserInterface
{
    /// <summary>Explicit opt-in scene hook for the existing UI host; no mandatory Settings package reference.</summary>
    [RequireComponent(typeof(UserInterfaceHost))]
    public sealed class UiSettingsConnection : MonoBehaviour
    {
        [SerializeField, Tooltip("New screen identity. Use a distinct ID to preserve the old demo and manual screens."), Required]
        private string _screenId = "game-settings";
        private UserInterfaceHost _host;
        private BrickRegistry _registry;
        private UiSettingsScreen _screen;
        private IForgeSettingsService _service;
        private double _nextCheck;
        public string Status { get; private set; } = "Waiting for the UI and Settings providers.";
        private void OnEnable()
        { _host = GetComponent<UserInterfaceHost>(); _host.Ready += OnReady; _host.Released += Release; _registry = BrickHost.Current; if (_registry != null) _registry.Changed += Reconnect; Reconnect(); }
        private void Start() { Reconnect(); }
        private void Update()
        { if (Time.realtimeSinceStartupAsDouble < _nextCheck) return; _nextCheck = Time.realtimeSinceStartupAsDouble + 0.5; if (!ReferenceEquals(_registry, BrickHost.Current)) Reconnect(); }
        private void OnReady(ScreenNavigator navigator) { Reconnect(); }
        private void Reconnect()
        {
            if (!ReferenceEquals(_registry, BrickHost.Current)) { if (_registry != null) _registry.Changed -= Reconnect; Release(); _registry = BrickHost.Current; if (_registry != null) _registry.Changed += Reconnect; }
            IForgeSettingsService service = null; _registry?.TryGet(out service);
            if (_screen != null && _service == service && _host.Navigator != null) return;
            Release();
            if (service == null || _host.Navigator == null) { Status = "Settings or UI is unavailable. Enable the existing providers, then reconnect."; return; }
            try
            {
                var ui = (_registry.Find(UserInterfaceBrick.PackageId)?.Brick as UserInterfaceBrick)?.Service;
                var appearance = _host.Menu != null ? ui?.GetAppearance(_host.Menu.Theme) : null;
                _screen = new UiSettingsScreen(_host.Navigator, service, _screenId, appearance); _service = service; Status = "Ready. Connect a menu action to Open Settings.";
            }
            catch (System.Exception error) { Release(); Status = "Could not connect Settings: " + error.Message; }
        }
        /// <summary>Opens the explicitly connected real Settings popup through the existing host.</summary>
        [Button("Open Settings")]
        public void OpenSettings() { Reconnect(); _screen?.Open(); }
        /// <summary>Scene action hook for manual menu Apply buttons; uses the existing shared presenter.</summary>
        public void ApplyChanges() { Reconnect(); _screen?.Apply(); }
        /// <summary>Scene action hook for manual menu Cancel buttons; never changes effective settings.</summary>
        public void CancelChanges() { Reconnect(); _screen?.CancelChanges(); }
        /// <summary>Explicit menu Quit hook that first resolves unapplied Settings edits.</summary>
        public void RequestQuit() { Reconnect(); _screen?.RequestQuit(); }
        private void Release() { _screen?.Dispose(); _screen = null; _service = null; }
        private void OnDisable() { if (_registry != null) _registry.Changed -= Reconnect; _registry = null; if (_host != null) { _host.Ready -= OnReady; _host.Released -= Release; } Release(); }
    }
}
