// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using Geurts.GameForge.God;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Geurts.GameForge.UserInterface
{
    /// <summary>Persistent authoring entry point for screens sharing one appearance policy.</summary>
    [CreateAssetMenu(fileName = "DATA_UserInterface_Menu", menuName = "Geurts Game Forge/UI Foundations/Menu")]
    public sealed class MenuAsset : UiAuthoringAsset
    {
        [SerializeField, Required, ForgeSection("Shared appearance"), BoxGroup("Shared appearance/Values", false), Tooltip("Shared colors, font roles and exact player-approved choices.")]
        private UiTheme _theme;
        [SerializeField, Required, ForgeSection("Screens"), BoxGroup("Screens/Values", false), Tooltip("Available screens and popups. Ids must be unique; appearance is reserved.")]
        private ScreenAsset[] _screens = Array.Empty<ScreenAsset>();
        [SerializeField, ForgeSection("Screens"), BoxGroup("Screens/Values", false), Tooltip("Initial screen id. Empty starts with no visible menu.")]
        private string _initialScreenId = "main";
        [SerializeField, ForgeSection("Pause entry"), BoxGroup("Pause entry/Values", false), Tooltip("Popup opened by the shortcut when navigation is empty. The game owns simulation pause.")]
        private string _pauseScreenId = "pause";
        [SerializeField, ForgeSection("Pause entry"), BoxGroup("Pause entry/Values", false), Tooltip("Enable Escape to open the pause popup when navigation is empty.")]
        private bool _escapeOpensPause = true;
        [SerializeField, ForgeSection("Pause entry"), BoxGroup("Pause entry/Values", false), Tooltip("Optional action raised when the pause view opens. Connect your game's pause behavior through an Action Listener.")]
        private UiAction _pauseOpened;
        [SerializeField, ForgeSection("Pause entry"), BoxGroup("Pause entry/Values", false), Tooltip("Optional action raised when the pause view closes or its host stops. The UI never changes time scale itself.")]
        private UiAction _pauseClosed;

        public UiTheme Theme => _theme;
        public ScreenAsset[] Screens => _screens == null ? Array.Empty<ScreenAsset>() : (ScreenAsset[])_screens.Clone();
        public string InitialScreenId => _initialScreenId;
        public string PauseScreenId => _pauseScreenId;
        public bool EscapeOpensPause => _escapeOpensPause;
        public UiAction PauseOpened => _pauseOpened;
        public UiAction PauseClosed => _pauseClosed;

        /// <summary>Configures a new menu. Editor callers own Undo and asset persistence.</summary>
        /// <param name="theme">Caller-supplied UiTheme input selecting the theme for this operation.</param>
        /// <param name="screens">Caller-supplied ScreenAsset[] input selecting the screens for this operation.</param>
        /// <param name="initialScreenId">Caller-supplied string input selecting the initial screen id for this operation.</param>
        /// <param name="pauseScreenId">Caller-supplied string input selecting the pause screen id for this operation.</param>
        public void Configure(UiTheme theme, ScreenAsset[] screens, string initialScreenId, string pauseScreenId = "pause")
        {
            _theme = theme;
            _screens = screens == null ? Array.Empty<ScreenAsset>() : (ScreenAsset[])screens.Clone();
            _initialScreenId = initialScreenId; _pauseScreenId = pauseScreenId;
        }

        /// <summary>Assigns game-owned pause notifications without selecting a simulation policy.</summary>
        /// <param name="opened">Caller-supplied UiAction input selecting the opened for this operation.</param>
        /// <param name="closed">Caller-supplied UiAction input selecting the closed for this operation.</param>
        public void ConfigurePauseActions(UiAction opened, UiAction closed) { _pauseOpened = opened; _pauseClosed = closed; }
        /// <summary>Changes only this menu's selected existing theme. Editor callers own explicit review, Undo and saving.</summary>
        /// <param name="theme">Caller-supplied UiTheme input selecting the theme for this operation.</param>
        public void ConfigureTheme(UiTheme theme) { _theme = theme; }
    }
}
