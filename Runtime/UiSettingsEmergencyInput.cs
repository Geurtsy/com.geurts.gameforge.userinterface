// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using UnityEngine;
using UnityEngine.InputSystem;

namespace Geurts.GameForge.UserInterface
{
    /// <summary>Explicit opt-in recovery shortcut independent of rebindable gameplay maps. Does not change pause or gameplay policy.</summary>
    [RequireComponent(typeof(UiSettingsConnection))]
    public sealed class UiSettingsEmergencyInput : MonoBehaviour
    {
        [SerializeField, Tooltip("Also permit the gamepad Start button to open settings. Leave disabled when the game owns that button elsewhere.")]
        private bool _gamepadStart = default;
        private InputAction _open;
        private UiSettingsConnection _connection;
        private void OnEnable()
        {
            _connection = GetComponent<UiSettingsConnection>();
            _open = new InputAction("Settings emergency navigation", InputActionType.Button, "<Keyboard>/f10");
            if (_gamepadStart) _open.AddBinding("<Gamepad>/start");
            _open.performed += Open; _open.Enable();
        }
        private void Open(InputAction.CallbackContext context) { if (Application.isPlaying && isActiveAndEnabled) _connection.OpenSettings(); }
        private void OnDisable() { if (_open == null) return; _open.performed -= Open; _open.Dispose(); _open = null; }
    }
}
