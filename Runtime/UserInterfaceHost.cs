// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using Geurts.GameForge.God;
using QFSW.QC;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Geurts.GameForge.UserInterface
{
    /// <summary>Connects a game-owned Panel Renderer and persistent menu asset to God's running UI brick.</summary>
    [DisallowMultipleComponent]
    public sealed class UserInterfaceHost : MonoBehaviour
    {
        [SerializeField, Required, DisableInPlayMode, ForgeSection("Authoring source"), BoxGroup("Authoring source/Values", false), Tooltip("Edit this source Menu asset during Play: its authored settings save automatically. Navigation remains transient.")]
        private MenuAsset _menu;
        [SerializeField, DisableInPlayMode, ForgeSection("Optional gameplay input"), BoxGroup("Optional gameplay input/Values", false), Tooltip("Explicit game action asset to suspend while UI is displayed. Empty keeps input policy entirely in the game.")]
        private InputActionAsset _gameplayActions = default;
        [SerializeField, DisableInPlayMode, ForgeSection("Optional gameplay input"), BoxGroup("Optional gameplay input/Values", false), Tooltip("Gameplay map names only. Never include UI. Uses God's shared suspension leases.")]
        private string[] _gameplayMaps = Array.Empty<string>();
        private readonly List<UiAuthoringAsset> _sources = new List<UiAuthoringAsset>();
        private readonly List<PanelEventHandler> _panelFocusHandlers = new List<PanelEventHandler>();
        private BrickRegistry _registry;
        private UserInterfaceService _service;
        private UIDocument _document;
        private PanelRenderer _panelRenderer;
        private VisualElement _panelRoot;
        private int _panelVersion = -1;
        private bool _surfaceBound, _bindingSurface;
        private VisualElement _documentRoot;
        private ForgeInputSuspensionLease _inputLease;
        private InputAction _pauseShortcut;
        private bool _attaching, _quitting, _refreshRequested, _pauseRequested;
        private bool _wasPauseVisible, _suppressGameActions;
        private UiAction _activePauseClosedAction;
        private int _changedFrame = -1;
        private int _panelFocusAttempts;
        [ShowInInspector, ReadOnly, ForgeSection("Live status"), BoxGroup("Live status/Values", false)]
        public string Status { get; private set; } = "Waiting for Play Mode.";
        public MenuAsset Menu => _menu;
        public ScreenNavigator Navigator { get; private set; }
        public event Action<ScreenNavigator> Ready;
        public event Action Released;

        /// <summary>Assigns a source menu before enabling a host; never writes asset or scene files.</summary>
        /// <param name="menu">Caller-supplied MenuAsset input selecting the menu for this operation.</param>
        public void Configure(MenuAsset menu) { _menu = menu; if (Application.isPlaying && isActiveAndEnabled) RefreshMenu(); }

        /// <summary>Observes registry lifecycle changes and connects the enabled host during play.</summary>
        private void OnEnable()
        {
            _quitting = false;
            BrickHost.CurrentChanged += Reconnect;
            Reconnect();
        }
        /// <summary>Adds a Panel Renderer only when the host has no existing UI surface.</summary>
        private void Reset()
        {
            // Existing documents remain usable until their owner explicitly upgrades them.
            if (!GetComponent<PanelRenderer>() && !GetComponent<UIDocument>()) gameObject.AddComponent<PanelRenderer>();
        }
        /// <summary>Retries connection after other scene startup has had a chance to register providers.</summary>
        private void Start() { if (Application.isPlaying) Reconnect(); }
        /// <summary>Prevents new UI connections while Unity is quitting.</summary>
        private void OnApplicationQuit() { _quitting = true; }
        /// <summary>Releases the host's registry, view, input and surface bindings on disable.</summary>
        private void OnDisable()
        {
            BrickHost.CurrentChanged -= Reconnect;
            if (_registry != null) _registry.Changed -= RegistryChanged;
            _registry = null;
            Release(); Status = "Host disabled.";
            UnbindSurface();
        }

        /// <summary>Reconnects after an explicitly replaced renderer or God registry without starting other bricks.</summary>
        [Button("Reconnect host"), EnableIf("CanReconnect")]
        public void Reconnect()
        {
            if (!Application.isPlaying || !isActiveAndEnabled || _quitting) return;
            BindSurface();
            if (!ReferenceEquals(BrickHost.Current, _registry))
            {
                if (_registry != null) _registry.Changed -= RegistryChanged;
                Release(); _registry = BrickHost.Current;
                if (_registry != null) _registry.Changed += RegistryChanged;
            }
            RegistryChanged();
        }
        /// <summary>Reports whether the enabled host can reconnect in Play Mode.</summary>
        /// <returns>Whether play is active and this host is enabled.</returns>
        private bool CanReconnect() => Application.isPlaying && isActiveAndEnabled;

        /// <summary>Releases stale UI ownership and attaches to the current running provider when needed.</summary>
        private void RegistryChanged()
        {
            if (_attaching || _quitting || !isActiveAndEnabled) return;
            var registration = _registry?.Find(UserInterfaceBrick.PackageId);
            var service = registration?.Status == BRICK_STATUS.RUNNING ? (registration.Brick as UserInterfaceBrick)?.Service : null;
            if (service == null || service.IsDisposed)
            {
                Release(); Status = "Unavailable: enable UI Foundations in Game Forge God."; return;
            }
            BindSurface();
            if (_service == service && Navigator != null && !Navigator.IsDisposed && SurfaceAvailable && _documentRoot == SurfaceRoot) return;
            Attach(service, null);
        }

        private VisualElement SurfaceRoot => _panelRenderer ? _panelRoot : _document ? _document.rootVisualElement : null;
        private bool SurfaceAvailable => _panelRenderer
            ? _panelRenderer.enabled && _panelRenderer.panelSettings && _panelRoot != null && _panelRoot.panel != null
            : _document && _document.enabled && _document.panelSettings && _document.rootVisualElement != null;

        /// <summary>Selects the supported renderer or existing document and observes native renderer reloads.</summary>
        private void BindSurface()
        {
            var renderer = GetComponent<PanelRenderer>();
            var document = renderer ? null : GetComponent<UIDocument>();
            if (_surfaceBound && ReferenceEquals(_panelRenderer, renderer) && ReferenceEquals(_document, document)) return;
            UnbindSurface();
            _surfaceBound = true;
            _panelRenderer = renderer;
            _document = document;
            if (!renderer) return;
            _bindingSurface = true;
            try { renderer.RegisterUIReloadCallback(PanelReloaded); }
            finally { _bindingSurface = false; }
        }

        /// <summary>Detaches the renderer reload callback and clears cached surface ownership.</summary>
        private void UnbindSurface()
        {
            if (_panelRenderer) _panelRenderer.UnregisterUIReloadCallback(PanelReloaded);
            _panelRenderer = null; _panelRoot = null; _panelVersion = -1; _document = null; _surfaceBound = false;
        }

        /// <summary>Records a changed renderer root and schedules view recreation while retaining navigation state.</summary>
        /// <param name="renderer">The native renderer reporting the reload.</param>
        /// <param name="root">The current native visual tree.</param>
        /// <param name="version">The renderer's reload version.</param>
        private void PanelReloaded(PanelRenderer renderer, VisualElement root, int version)
        {
            if (_panelRoot == root && _panelVersion == version) return;
            _panelRoot = root; _panelVersion = version;
            if (_bindingSurface || !Application.isPlaying || !isActiveAndEnabled || _quitting) return;
            // Rebuild through the same snapshot-preserving path as authored menu edits.
            if (_service != null && !_service.IsDisposed) RefreshMenu();
            else Reconnect();
        }

        /// <summary>Creates this host's views on the current surface and restores optional navigation history.</summary>
        /// <param name="service">The running provider that owns the navigator and theme service.</param>
        /// <param name="snapshot">The retained history, when the previous views are being replaced.</param>
        private void Attach(UserInterfaceService service, ScreenNavigator.NavigationSnapshot snapshot)
        {
            BindSurface();
            Release();
            if (!SurfaceAvailable)
            { Status = "Assign Panel Settings and enable the Panel Renderer, then reconnect. Existing UI Documents remain supported until upgraded."; return; }
            if (!_menu || !_menu.Theme) { Status = "Assign a Menu asset with a shared Theme, then reconnect."; return; }
            _attaching = true;
            try
            {
                ValidateInputMaps();
                var screens = _menu.Screens;
                var ids = new HashSet<string>(StringComparer.Ordinal) { "appearance" };
                foreach (var screen in screens)
                {
                    if (!screen || string.IsNullOrWhiteSpace(screen.Id) || !ids.Add(screen.Id))
                        throw new InvalidOperationException("Assign unique screen ids; appearance is reserved.");
                }
                _service = service; _service.Stopped += ServiceStopped;
                _documentRoot = SurfaceRoot;
                Navigator = service.Attach(_documentRoot);
                var appearance = service.GetAppearance(_menu.Theme);
                foreach (var screen in screens) { Navigator.Register(screen.ToDefinition(Navigator, appearance)); Observe(screen); }
                Observe(_menu);
                var windows = new Dictionary<VisualElement, AppearanceView>();
                Navigator.Register(new ScreenDefinition("appearance", () =>
                {
                    var window = new AppearanceView(appearance, () => Navigator?.Close());
                    windows.Add(window.Root, window); return window.Root;
                }, null, true, root => { if (windows.TryGetValue(root, out var window)) { windows.Remove(root); window.Dispose(); } }));
                Navigator.Changed += NavigationChanged;
                Ready?.Invoke(Navigator);
                if (snapshot != null)
                {
                    // Removed source identities are skipped; surviving history retains its original layer and order.
                    foreach (string id in snapshot.Screens) Navigator.Open(id);
                    foreach (string id in snapshot.Popups) Navigator.OpenPopup(id);
                }
                else if (!string.IsNullOrWhiteSpace(_menu.InitialScreenId) && !Navigator.Open(_menu.InitialScreenId))
                    throw new InvalidOperationException("Unknown initial screen: " + _menu.InitialScreenId);
                _pauseShortcut = new InputAction("UI Foundations pause entry", InputActionType.Button, "<Keyboard>/escape");
                _pauseShortcut.performed += PauseRequested; _pauseShortcut.Enable();
                Status = "Ready. Source asset authoring saves automatically.";
                NavigationChanged();
            }
            catch (Exception error) { Release(); Status = "Failed: " + error.Message; ForgeLog.Exception(error, this, "UserInterface"); }
            finally { _attaching = false; }
        }

        /// <summary>Observes an authored menu or screen for deferred live refresh.</summary>
        /// <param name="source">The source asset used by the current navigation views.</param>
        private void Observe(UiAuthoringAsset source) { _sources.Add(source); source.Changed += RefreshMenu; }
        /// <summary>Queues one live menu rebuild for the host's frame boundary.</summary>
        private void RefreshMenu() { _refreshRequested = true; }
        /// <summary>Admits the Escape pause request only when navigation and console ownership allow it.</summary>
        /// <param name="context">The performed pause shortcut context.</param>
        private void PauseRequested(InputAction.CallbackContext context)
        {
            if (!_menu || !_menu.EscapeOpensPause || Navigator == null || Navigator.ScreenCount + Navigator.PopupCount != 0 || _changedFrame == Time.frameCount) return;
            if (DeveloperConsoleActive()) return;
            _pauseRequested = true;
        }
        /// <summary>Rebuilds queued views, settles native keyboard focus and processes eligible pause requests at the frame boundary.</summary>
        private void LateUpdate()
        {
            if (_refreshRequested && !_attaching && _service != null && !_service.IsDisposed)
            {
                _refreshRequested = false;
                var snapshot = Navigator != null && !Navigator.IsDisposed ? Navigator.CaptureSnapshot() : null;
                _suppressGameActions = true;
                try { Attach(_service, snapshot); }
                finally { _suppressGameActions = false; NavigationChanged(); }
            }
            ConnectInitialPanelFocus();
            if (!_pauseRequested) return;
            _pauseRequested = false;
            if (Navigator != null && _menu && _changedFrame != Time.frameCount && Navigator.ScreenCount + Navigator.PopupCount == 0)
                Navigator.OpenPopup(_menu.PauseScreenId);
        }

        // uGUI creates a panel's keyboard recipient in its Update, after early document focus can occur.
        // Retry briefly after navigation without taking focus from another UI or the developer console.
        /// <summary>Checks the configured God console before claiming pause input or panel focus.</summary>
        /// <returns>Whether the configured developer console currently owns input.</returns>
        private static bool DeveloperConsoleActive()
        {
            var console = DeveloperConsoleBridge.CurrentConsole;
            return console && console.IsActive;
        }
        /// <summary>Connects the native keyboard recipient for this panel when it is available and unclaimed.</summary>
        private void ConnectInitialPanelFocus()
        {
            if (_panelFocusAttempts <= 0) return;
            _panelFocusAttempts--;
            var view = Navigator != null && !Navigator.IsDisposed ? Navigator.CurrentView : null;
            if (view == null || _documentRoot == null || _quitting) { _panelFocusAttempts = 0; return; }
            if (DeveloperConsoleActive()) { _panelFocusAttempts = 0; return; }
            var events = EventSystem.current;
            if (!events || !events.isActiveAndEnabled || _documentRoot.panel == null) return;
            if (events.currentSelectedGameObject) { _panelFocusAttempts = 0; return; }
            var focus = _documentRoot.focusController?.focusedElement as VisualElement;
            if (focus == null) return;
            if (focus != view && focus != view.parent && !view.Contains(focus)) { _panelFocusAttempts = 0; return; }
            _panelFocusHandlers.Clear();
            events.GetComponentsInChildren(false, _panelFocusHandlers);
            foreach (var handler in _panelFocusHandlers)
            {
                if (!handler.isActiveAndEnabled || !ReferenceEquals(handler.panel, _documentRoot.panel)) continue;
                _panelFocusAttempts = 0;
                events.SetSelectedGameObject(handler.gameObject);
                break;
            }
            _panelFocusHandlers.Clear();
        }
        /// <summary>Validates configured gameplay action maps while reserving the UI map for navigation.</summary>
        private void ValidateInputMaps()
        {
            if (!_gameplayActions) return;
            foreach (var name in _gameplayMaps ?? Array.Empty<string>())
            {
                if (string.Equals(name, "UI", StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Keep the UI action map enabled.");
                if (string.IsNullOrWhiteSpace(name) || _gameplayActions.FindActionMap(name) == null) throw new InvalidOperationException("Gameplay map not found: " + name);
            }
        }
        /// <summary>Synchronizes pause callbacks, native focus retries and gameplay input suspension after navigation.</summary>
        private void NavigationChanged()
        {
            _changedFrame = Time.frameCount;
            bool pauseVisible = _menu && Navigator != null && !Navigator.IsDisposed && Navigator.Contains(_menu.PauseScreenId);
            if (!_suppressGameActions && pauseVisible != _wasPauseVisible)
            {
                _wasPauseVisible = pauseVisible;
                if (pauseVisible)
                {
                    _activePauseClosedAction = _menu.PauseClosed;
                    InvokeGameAction(_menu.PauseOpened);
                }
                else
                {
                    var closed = _activePauseClosedAction;
                    _activePauseClosedAction = null;
                    InvokeGameAction(closed);
                }
            }
            bool visible = Navigator != null && !Navigator.IsDisposed && Navigator.ScreenCount + Navigator.PopupCount > 0;
            _panelFocusAttempts = visible ? 8 : 0;
            if (!visible) { ReleaseInput(); return; }
            if (_inputLease != null || !_gameplayActions) return;
            var maps = new List<InputActionMap>();
            foreach (var name in _gameplayMaps ?? Array.Empty<string>()) maps.Add(_gameplayActions.FindActionMap(name, true));
            _inputLease = ForgeInputSuspension.Acquire(maps);
        }
        /// <summary>Releases this host's live views and reports that its UI provider stopped.</summary>
        private void ServiceStopped() { Release(); Status = "UI Foundations stopped. Enable it in Game Forge God to reconnect."; }
        /// <summary>Releases the host's gameplay input suspension lease once.</summary>
        private void ReleaseInput() { var lease = _inputLease; _inputLease = null; lease?.Dispose(); }
        /// <summary>Releases view, asset, input and service ownership while settling host callbacks.</summary>
        private void Release()
        {
            _panelFocusAttempts = 0;
            _panelFocusHandlers.Clear();
            bool wasPaused = _wasPauseVisible;
            var closed = _activePauseClosedAction;
            if (!_suppressGameActions) { _wasPauseVisible = false; _activePauseClosedAction = null; }
            foreach (var source in _sources) if (source) source.Changed -= RefreshMenu;
            _sources.Clear();
            if (_pauseShortcut != null) { _pauseShortcut.performed -= PauseRequested; _pauseShortcut.Dispose(); _pauseShortcut = null; }
            _pauseRequested = false;
            var navigator = Navigator; var service = _service;
            Navigator = null; _service = null; _documentRoot = null;
            if (service != null) service.Stopped -= ServiceStopped;
            if (navigator != null) navigator.Changed -= NavigationChanged;
            try { if (navigator != null) service?.Release(navigator); }
            catch (Exception error) { ForgeLog.Exception(error, this, "UserInterface"); }
            try { ReleaseInput(); } catch (Exception error) { ForgeLog.Exception(error, this, "UserInterface"); }
            if (wasPaused && !_suppressGameActions) InvokeGameAction(closed);
            if (navigator != null && Released != null)
                foreach (Action listener in Released.GetInvocationList())
                    try { listener(); } catch (Exception error) { ForgeLog.Exception(error, this, "UserInterface"); }
        }

        /// <summary>Invokes an authored game action and reports a consumer failure through Diagnostics.</summary>
        /// <param name="action">The optional game-owned UI action.</param>
        private void InvokeGameAction(UiAction action)
        {
            if (!action) return;
            try { action.Invoke(); } catch (Exception error) { ForgeLog.Exception(error, this, "UserInterface"); }
        }
        /// <summary>Opens a registered screen when running.</summary>
        /// <param name="id">Stable identity selecting the requested owner, definition or authored route; existing saved identities are retained.</param>
        /// <returns>True when the requested condition or operation succeeds; otherwise false according to the owning operation&apos;s status.</returns>
        public bool Open(string id) => Navigator != null && Navigator.Open(id);
        /// <summary>Opens a modal popup when running.</summary>
        /// <param name="id">Stable identity selecting the requested owner, definition or authored route; existing saved identities are retained.</param>
        /// <returns>True when the requested condition or operation succeeds; otherwise false according to the owning operation&apos;s status.</returns>
        public bool OpenPopup(string id) => Navigator != null && Navigator.OpenPopup(id);
        /// <summary>Dismisses the top dismissible view.</summary>
        /// <returns>True when the requested condition or operation succeeds; otherwise false according to the owning operation&apos;s status.</returns>
        public bool Back() => Navigator != null && Navigator.Back();
        /// <summary>Closes the top view including nondismissible views.</summary>
        /// <returns>True when the requested condition or operation succeeds; otherwise false according to the owning operation&apos;s status.</returns>
        public bool Close() => Navigator != null && Navigator.Close();
        /// <summary>Opens the authored settings popup while retaining its main or pause caller.</summary>
        /// <returns>Whether the registered settings view opened.</returns>
        public bool OpenSettings() => Navigator != null && !Navigator.IsDisposed && Navigator.OpenPopup("settings");
        /// <summary>Opens the shared appearance popup while retaining its caller.</summary>
        /// <returns>Whether the appearance view opened.</returns>
        public bool OpenAppearance() => Navigator != null && !Navigator.IsDisposed && Navigator.OpenPopup("appearance");
        /// <summary>Closes the configured pause view and views above it without changing simulation time or underlying screens.</summary>
        /// <returns>Whether an active pause view closed.</returns>
        public bool Resume() => ScreenAsset.ResumeNavigation(Navigator, _menu ? _menu.PauseScreenId : "pause");
        /// <summary>Replaces all menu history with the authored main screen; game transitions remain game-owned actions.</summary>
        /// <returns>Whether the registered main screen opened.</returns>
        public bool ReturnToMain() => Navigator != null && !Navigator.IsDisposed && Navigator.Replace("main");
        /// <summary>Reconnects enabled hosts after scene load when Unity retains objects across Play sessions.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void ReconnectRetainedHosts()
        {
            foreach (var host in FindObjectsByType<UserInterfaceHost>(FindObjectsInactive.Exclude)) host.Reconnect();
        }
    }
}
