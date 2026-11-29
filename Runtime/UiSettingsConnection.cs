// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using Geurts.GameForge.God;
using Sirenix.OdinInspector;
using UnityEngine;
using System;
using System.Linq;

namespace Geurts.GameForge.UserInterface
{
    /// <summary>Explicit opt-in scene hook for the existing UI host; no mandatory Settings package reference.</summary>
    [RequireComponent(typeof(UserInterfaceHost))]
    public sealed class UiSettingsConnection : MonoBehaviour
    {
        [SerializeField, Tooltip("New screen identity. Use a distinct ID to preserve the old demo and manual screens."), Required]
        private string _screenId = "game_settings";
        [SerializeField, Tooltip("Selected Auto Settings Menu catalogue. Empty retains the legacy all-settings view.")]
        private ScriptableObject _catalogue;
        public string ScreenId => _screenId;
        public ScriptableObject Catalogue => _catalogue;
        /// <summary>Configures persistent menu selection. It does not start a brick, alter a theme or apply values.</summary>
        /// <param name="screenId">Stable identity selecting the requested owner, definition or authored route; existing saved identities are retained.</param>
        /// <param name="catalogue">Caller-supplied ScriptableObject input selecting the catalogue for this operation.</param>
        public void Configure(string screenId, ScriptableObject catalogue)
        {
            if (_screen != null) throw new InvalidOperationException("Disable the Settings connection before reconfiguring it.");
            if (string.IsNullOrWhiteSpace(screenId) || (screenId != _screenId && !System.Text.RegularExpressions.Regex.IsMatch(screenId, "^[a-z0-9]+(?:_[a-z0-9]+)*$")) || !(catalogue is IForgeSettingsCatalogue)) throw new ArgumentException("Choose a lower_snake_case menu identity and Settings catalogue; existing saved identities may be retained unchanged.");
            _screenId = screenId; _catalogue = catalogue;
        }
        private UserInterfaceHost _host;
        private BrickRegistry _registry;
        private UiSettingsScreen _screen;
        private IForgeSettingsService _service;
        private double _nextCheck;
        public string Status { get; private set; } = "Waiting for the UI and Settings providers.";
        /// <summary>Connects this component to its host and observes the optional Settings provider.</summary>
        private void OnEnable()
        { _host = GetComponent<UserInterfaceHost>(); _host.Ready += OnReady; _host.Released += Release; _registry = BrickHost.Current; if (_registry != null) _registry.Changed += Reconnect; Reconnect(); }
        /// <summary>Retries connection after scene components have completed their initial enable callbacks.</summary>
        private void Start() { Reconnect(); }
        /// <summary>Checks periodically for replacement of the global registry after its previous notifications are gone.</summary>
        private void Update()
        { if (Time.realtimeSinceStartupAsDouble < _nextCheck) return; _nextCheck = Time.realtimeSinceStartupAsDouble + 0.5; if (!ReferenceEquals(_registry, BrickHost.Current)) Reconnect(); }
        /// <summary>Reconnects the Settings screen when the host publishes its navigator.</summary>
        /// <param name="navigator">The navigator now ready for optional screen registration.</param>
        private void OnReady(ScreenNavigator navigator) { Reconnect(); }
        /// <summary>Replaces stale Settings connections and registers the opted-in screen when both owners are available.</summary>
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
                if (_catalogue != null && !(_catalogue is IForgeSettingsCatalogue)) throw new InvalidOperationException("The selected catalogue does not supply compatible Settings metadata.");
                var selection = (_catalogue as IForgeSettingsCatalogue)?.DescribeSettings().Select(definition => definition.Id);
                _screen = new UiSettingsScreen(_host.Navigator, service, _screenId, appearance, selection); _service = service; Status = "Ready. Connect a menu action to Open Settings.";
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
        /// <summary>Releases the connected screen and provider while leaving their shared values with Settings.</summary>
        private void Release() { _screen?.Dispose(); _screen = null; _service = null; }
        /// <summary>Detaches host and registry subscriptions and releases this component's screen.</summary>
        private void OnDisable() { if (_registry != null) _registry.Changed -= Reconnect; _registry = null; if (_host != null) { _host.Ready -= OnReady; _host.Released -= Release; } Release(); }
    }
}
