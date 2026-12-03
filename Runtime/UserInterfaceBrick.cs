// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.IO;
using Geurts.GameForge.God;
using QFSW.QC;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Scripting;
using UnityEngine.UIElements;

namespace Geurts.GameForge.UserInterface
{
    /// <summary>Brick-owned options persisted only through God's per-brick settings store.</summary>
    [Serializable]
    public sealed class UserInterfacePreferences : IValidatedBrickSettings
    {
        [ForgeSection("Navigation"), BoxGroup("Navigation/Values", false), Range(1, 128), Tooltip("Maximum combined screen and popup depth per host. Applies to newly attached hosts.")]
        public int MaximumDepth = 32;
        [ForgeSection("Diagnostics"), BoxGroup("Diagnostics/Values", false), Tooltip("Log completed navigation changes through God, with optional Diagnostics capture.")]
        public bool LogNavigation;
        [HideInInspector, Tooltip("Player appearance overrides by stable theme identity. Runtime appearance never edits theme assets.")]
        public UiAppearancePreferences Appearance = new UiAppearancePreferences();
        /// <summary>Checks saved navigation limits and appearance collection shape without resolving assets or repairing preferences.</summary>
        /// <returns>An unsupported preference reason, or null for supported saved values.</returns>
        public string ValidateSettings() => MaximumDepth < 1 || MaximumDepth > 128 ? "MaximumDepth must be from 1 to 128." :
            Appearance?.Themes == null ? "Appearance must contain a nonnull Themes collection." : null;
    }

    /// <summary>God starts and stops this independently installable UI brick. Never starts another brick.</summary>
    [Brick, Preserve]
    public sealed class UserInterfaceBrick : IBrick, IBrickSettingsEditor, IBrickSettingsValidation
    {
        /// <summary>Checks supported saved configuration while disabled or running, without starting services or repairing stored values.</summary>
        /// <param name="json">The complete object payload from this owner's settings envelope.</param>
        public void ValidateSettingsJson(string json) => BrickSettingsStore.ValidateJson<UserInterfacePreferences>(json);

        public const string PackageId = "com.geurts.gameforge.userinterface";
        public const string PackageVersion = "0.15.10";
        private BrickContext _context;
        private UserInterfaceService _service;
        public string Id => PackageId;
        public string DisplayName => "Geurts Game Forge User Interface Foundations";
        public string Version => PackageVersion;
        public string[] Dependencies => new[] { BrickHost.GodId };
        public UserInterfaceService Service => _service;
        public UserInterfacePreferences Preferences { get; private set; }
        public object Settings => Preferences;

        /// <summary>Acquires settings and registers read-only diagnostic facts; creates no scene objects or project assets.</summary>
        /// <param name="context">Owning lifecycle or contextual evidence supplied by the caller; unrelated ownership is preserved.</param>
        public void Start(BrickContext context)
        {
            if (_service != null) throw new InvalidOperationException("UI Foundations is already running.");
            _context = context ?? throw new ArgumentNullException(nameof(context));
            Preferences = context.Settings.Load<UserInterfacePreferences>(Id);
            Preferences.MaximumDepth = UiSourceRules.NormalizeMaximumDepth(Preferences.MaximumDepth);
            ForgeLog.RegisterTopics("UserInterface");
            _service = new UserInterfaceService(Preferences);
            foreach (var renderer in Resources.LoadAll<UiSettingsRenderer>("")) context.Own(UiSettingsStructuredViews.Register(renderer.Codec, renderer.Create));
            context.Own(ForgeDiagnostics.Register(new ForgeInspection
            {
                Owner = Id, Id = "UserInterface.Hosts", Label = "UI Foundations hosts",
                Audience = FORGE_AUDIENCE.DEVELOPER, Read = () => _service == null ? "Stopped" : _service.HostCount.ToString()
            }));
            context.Own(ForgeDiagnostics.Register(new ForgeHealthCheck
            {
                Owner = Id, Id = "UserInterface.Lifecycle", Description = "Checks UI host ownership and lifecycle without changing navigation.",
                Run = () => new ForgeCheckResult("UserInterface.Lifecycle",
                    _service != null && !_service.IsDisposed ? FORGE_CHECK_STATUS.PASS : FORGE_CHECK_STATUS.FAIL,
                    _service != null && !_service.IsDisposed ? "Running; owned hosts: " + _service.HostCount : "Service is stopped.")
            }));
        }

        /// <summary>Closes every owned host and releases callbacks. Safe after a partially failed start.</summary>
        public void Stop()
        {
            var service = _service;
            _service = null;
            try { service?.Dispose(); }
            finally { _context = null; }
        }

        /// <summary>Persists this brick's options while preserving God's enabled flag.</summary>
        public void Save()
        {
            if (_context == null) throw new InvalidOperationException("Enable UI Foundations before saving its preferences.");
            Preferences.MaximumDepth = UiSourceRules.NormalizeMaximumDepth(Preferences.MaximumDepth);
            // Player appearance may have saved newer choices through its own service since this brick started.
            Preferences.Appearance = _context.Settings.Load<UserInterfacePreferences>(Id).Appearance;
            _context.Settings.Save(Id, Preferences);
        }
    }

    /// <summary>Owns navigators within one God lifecycle. Games reference this brick directly; peer bricks need no UI reference.</summary>
    public sealed class UserInterfaceService : IDisposable
    {
        private readonly Dictionary<ScreenNavigator, Action> _hosts = new Dictionary<ScreenNavigator, Action>();
        private readonly UserInterfacePreferences _preferences;
        private readonly Dictionary<UiTheme, UiAppearanceService> _appearance = new Dictionary<UiTheme, UiAppearanceService>();
        private readonly BrickSettingsStore _playerStore = new BrickSettingsStore(Path.Combine(Application.persistentDataPath, "GeurtsGameForge"));
        public bool IsDisposed { get; private set; }
        public int HostCount => _hosts.Count;
        public event Action Stopped;
        /// <summary>Creates one God-owned navigation and appearance provider using the supplied project preferences.</summary>
        /// <param name="preferences">The UI settings supplied for this service lifetime.</param>
        internal UserInterfaceService(UserInterfacePreferences preferences) { _preferences = preferences; }

        /// <summary>Gets shared appearance for this theme. Editor Play preferences remain separate from project defaults.</summary>
        /// <param name="theme">Caller-supplied UiTheme input selecting the theme for this operation.</param>
        /// <returns>The UiAppearanceService result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public UiAppearanceService GetAppearance(UiTheme theme)
        {
            if (IsDisposed) throw new ObjectDisposedException(nameof(UserInterfaceService));
            if (!theme) throw new ArgumentNullException(nameof(theme));
            if (!_appearance.TryGetValue(theme, out var service))
            {
                service = new UiAppearanceService(theme, _playerStore);
                _appearance.Add(theme, service);
            }
            return service;
        }

        /// <summary>Creates navigation in an owned subtree of the supplied document, retaining unrelated content.</summary>
        /// <param name="container">A game-owned UI Toolkit root.</param>
        /// <returns>A navigator that must be returned with Release when its host disables.</returns>
        public ScreenNavigator Attach(VisualElement container)
        {
            if (IsDisposed) throw new ObjectDisposedException(nameof(UserInterfaceService));
            var navigator = new ScreenNavigator(container, _preferences.MaximumDepth);
            Action changed = () =>
            {
                if (_preferences.LogNavigation && ForgeLog.CaptureAvailable)
                    ForgeLog.Info("UI navigation: screen=" + (navigator.CurrentId ?? "none") + "; screens=" + navigator.ScreenCount + "; popups=" + navigator.PopupCount,
                        FORGE_AUDIENCE.DEVELOPER, null, "UserInterface");
            };
            _hosts.Add(navigator, changed);
            navigator.Changed += changed;
            return navigator;
        }

        /// <summary>Closes one owned navigator and removes its diagnostic callback. Repeated release is harmless.</summary>
        /// <param name="navigator">Caller-supplied ScreenNavigator input selecting the navigator for this operation.</param>
        public void Release(ScreenNavigator navigator)
        {
            if (navigator == null || !_hosts.TryGetValue(navigator, out var changed)) return;
            _hosts.Remove(navigator);
            navigator.Changed -= changed;
            navigator.Dispose();
        }

        /// <summary>Closes all owned navigation, then notifies hosts so their own bindings can be released.</summary>
        public void Dispose()
        {
            if (IsDisposed) return;
            IsDisposed = true;
            foreach (var navigator in new List<ScreenNavigator>(_hosts.Keys))
                try { Release(navigator); }
                catch (Exception error) { ForgeLog.Exception(error, null, "UserInterface"); }
            foreach (var appearance in _appearance.Values)
                try { appearance.Dispose(); } catch (Exception error) { ForgeLog.Exception(error, null, "UserInterface"); }
            _appearance.Clear();
            var stopped = Stopped;
            Stopped = null;
            if (stopped == null) return;
            foreach (Action listener in stopped.GetInvocationList())
                try { listener(); }
                catch (Exception error) { ForgeLog.Exception(error, null, "UserInterface"); }
        }
    }

    /// <summary>Read-only Quantum Console inspection. God's fallback command gate remains authoritative without Diagnostics.</summary>
    public static class UserInterfaceCommands
    {
        /// <summary>Returns read-only lifecycle information for the active God registry.</summary>
        /// <returns>The string result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        [Command("GeurtsGameForge.UserInterface.Status", "Reports UI Foundations lifecycle and attached host count without changing game state.")]
        [ForgeCommand(FORGE_AUDIENCE.DEVELOPER), Preserve]
        public static string Status()
        {
            var registration = BrickHost.Current?.Find(UserInterfaceBrick.PackageId);
            var brick = registration?.Brick as UserInterfaceBrick;
            return registration == null ? "UI Foundations is not registered." :
                "UI Foundations " + UserInterfaceBrick.PackageVersion + ": " + registration.Status + "; hosts=" + (brick?.Service?.HostCount ?? 0);
        }
    }
}
