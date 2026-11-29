// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Geurts.GameForge.UserInterface
{
    /// <summary>Local-only settings showcase. Native child controls and their defaults remain editable in UXML.</summary>
    [UxmlElement]
    public partial class SettingsDemoPanel : VisualElement
    {
        public const string MasterVolumeName = "demo-master-volume";
        public const string MusicVolumeName = "demo-music-volume";
        public const string FullscreenName = "demo-fullscreen";
        public const string QualityName = "demo-quality";
        public const string ValuesName = "demo-values";
        public const string StatusName = "demo-status";
        public const string ResetName = "demo-reset";

        private readonly List<IDisposable> _bindings = new List<IDisposable>();
        private Slider _master, _music;
        private Toggle _fullscreen;
        private DropdownField _quality;
        private Label _values, _status, _generatedStatus;
        private bool _captured, _bound, _defaultFullscreen;
        private float _defaultMaster, _defaultMusic;
        private string _defaultQuality;

        /// <summary>Registers local lifecycle callbacks; child UXML is available when the panel attaches.</summary>
        public SettingsDemoPanel()
        {
            RegisterCallback<AttachToPanelEvent>(Attached);
            RegisterCallback<DetachFromPanelEvent>(Detached);
        }

        /// <summary>Captures authored child defaults once and binds this view. It never reads or writes real settings.</summary>
        /// <returns>False when required named children or quality choices are missing; the available status label explains why.</returns>
        public bool Initialize()
        {
            if (_bound) return true;
            _master = this.Q<Slider>(MasterVolumeName);
            _music = this.Q<Slider>(MusicVolumeName);
            _fullscreen = this.Q<Toggle>(FullscreenName);
            _quality = this.Q<DropdownField>(QualityName);
            _values = this.Q<Label>(ValuesName);
            _status = this.Q<Label>(StatusName);
            var reset = this.Q<Button>(ResetName);
            bool missingStatus = _status == null;
            if (missingStatus)
            {
                if (_generatedStatus == null)
                {
                    _generatedStatus = new Label { name = "demo-configuration-error" };
                    _generatedStatus.AddToClassList("ggf-body");
                    Add(_generatedStatus);
                }
                _status = _generatedStatus;
            }
            else { _generatedStatus?.RemoveFromHierarchy(); _generatedStatus = null; }
            if (_master == null || _music == null || _fullscreen == null || _quality == null ||
                _values == null || missingStatus || reset == null || _quality.choices == null || _quality.choices.Count == 0)
            {
                _status.AddToClassList("ggf-error");
                _status.text = "Demo unavailable: restore the named sliders, toggle, quality choices, labels and Reset button in the layout.";
                return false;
            }
            _status.RemoveFromClassList("ggf-error");
            if (!_captured)
            {
                _defaultMaster = _master.value;
                _defaultMusic = _music.value;
                _defaultFullscreen = _fullscreen.value;
                _defaultQuality = _quality.choices.Contains(_quality.value) ? _quality.value : _quality.choices[0];
                _quality.SetValueWithoutNotify(_defaultQuality);
                _captured = true;
            }
            _bindings.Add(UiControls.BindSlider(this, MasterVolumeName, _ => Changed()));
            _bindings.Add(UiControls.BindSlider(this, MusicVolumeName, _ => Changed()));
            _bindings.Add(UiControls.BindToggle(this, FullscreenName, _ => Changed()));
            _bindings.Add(UiControls.BindButton(this, ResetName, ResetValues));
            _quality.RegisterValueChangedCallback(QualityChanged);
            _bound = true;
            Refresh("Demo only. Changes stay in this view; no game settings or Appearance preferences are saved.");
            return true;
        }

        /// <summary>Restores this view's original UXML values without invoking consumer change callbacks or saving anything.</summary>
        public void ResetValues()
        {
            if (!_bound && !Initialize()) return;
            _master.SetValueWithoutNotify(_defaultMaster);
            _music.SetValueWithoutNotify(_defaultMusic);
            _fullscreen.SetValueWithoutNotify(_defaultFullscreen);
            _quality.SetValueWithoutNotify(_defaultQuality);
            Refresh("Demo reset to this layout's defaults. Real settings and Appearance preferences are unchanged.");
        }

        /// <summary>Initializes demo controls when this panel joins a UI Toolkit panel.</summary>
        /// <param name="evt">The panel attachment event.</param>
        private void Attached(AttachToPanelEvent evt) { if (evt.target == this) Initialize(); }
        /// <summary>Detaches the demo's owned control callbacks so a later attachment can bind once.</summary>
        /// <param name="evt">The panel detachment event.</param>
        private void Detached(DetachFromPanelEvent evt)
        {
            if (evt.target != this) return;
            foreach (var binding in _bindings) binding.Dispose();
            _bindings.Clear();
            if (_quality != null) _quality.UnregisterValueChangedCallback(QualityChanged);
            _bound = false;
        }
        /// <summary>Refreshes the summary when the demo quality field changes.</summary>
        /// <param name="evt">The local quality dropdown change.</param>
        private void QualityChanged(ChangeEvent<string> evt) { Changed(); }
        /// <summary>Reports revised demo values as view-local state.</summary>
        private void Changed() { Refresh("Demo values changed locally. Close this view to discard them; nothing is saved."); }
        /// <summary>Updates the demo value summary and its status message.</summary>
        /// <param name="status">The current demo status shown beneath the controls.</param>
        private void Refresh(string status)
        {
            _values.text = "Master volume: " + Mathf.RoundToInt(_master.value) + "%\nMusic volume: " +
                Mathf.RoundToInt(_music.value) + "%\nFullscreen: " + (_fullscreen.value ? "On" : "Off") + "\nQuality: " + _quality.value;
            _status.text = status;
        }
    }
}
