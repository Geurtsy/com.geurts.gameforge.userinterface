// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Linq;
using Geurts.GameForge.God;
using UnityEngine.UIElements;

namespace Geurts.GameForge.UserInterface
{
    /// <summary>Opt-in paged preset library using the existing modal navigator and Settings-owned storage.</summary>
    public sealed class UiSettingsPresetLibrary : IDisposable
    {
        private readonly ScreenNavigator _navigator;
        private readonly IForgeSettingsService _service;
        private readonly IForgeSettingsPresets _presets;
        private readonly string _id;
        private readonly UiAppearanceService _appearance;
        private IDisposable _appearanceAttachment;
        private readonly List<ForgeSettingsPreset> _rows = new List<ForgeSettingsPreset>();
        private readonly HashSet<string> _selectedSettings = new HashSet<string>(StringComparer.Ordinal);
        private ListView _list;
        private TextField _name, _description;
        private DropdownField _source;
        private Label _feedback, _page;
        private VisualElement _deleteConfirmation;
        private VisualElement _restoreConfirmation;
        private DropdownField _backup;
        private ForgeSettingsPreset _selected;
        private string _search = "";
        private int _offset;
        private bool _disposed;
        /// <summary>Registers an inert library. No preset is loaded or created until an explicit user action.</summary>
        /// <param name="navigator">Existing UI navigation owner.</param>
        /// <param name="service">Optional shared Settings service.</param>
        /// <param name="presets">Optional preset capability supplied by the Settings owner.</param>
        /// <param name="id">Stable owner-qualified identity.</param>
        /// <param name="appearance">Existing UI Appearance owner.</param>
        public UiSettingsPresetLibrary(ScreenNavigator navigator, IForgeSettingsService service, IForgeSettingsPresets presets, string id, UiAppearanceService appearance = null)
        {
            _navigator = navigator ?? throw new ArgumentNullException(nameof(navigator));
            _service = service ?? throw new ArgumentNullException(nameof(service)); _presets = presets ?? throw new ArgumentNullException(nameof(presets)); _id = id; _appearance = appearance;
            _navigator.Register(new ScreenDefinition(id, Create, "preset-search", true, _ => Release()));
        }
        /// <summary>Opens above the current screen, preserving its input and pause ownership.</summary>
        /// <returns>The open result described above.</returns>
        public bool Open() => !_disposed && _navigator.OpenPopup(_id);
        /// <summary>Builds the searchable preset browser, editable metadata and explicitly confirmed actions.</summary>
        /// <returns>A fresh visual tree for the preset library.</returns>
        private VisualElement Create()
        {
            var root = new ScrollView(); root.AddToClassList("geurts-settings-presets"); root.style.flexGrow = 1;
            root.Add(new Label("Presets"));
            var search = new TextField("Search") { name = "preset-search" }; search.RegisterValueChangedCallback(change => { _search = change.newValue; _offset = 0; Refresh(); }); root.Add(search);
            _list = new ListView { itemsSource = _rows, fixedItemHeight = 28, selectionType = SelectionType.Single, makeItem = () => new Label(), bindItem = (element, index) => ((Label)element).text = _rows[index].Name + (_rows[index].Protected ? " (protected)" : "") + (string.IsNullOrEmpty(_rows[index].Error) ? "" : " - unavailable") };
            _list.style.height = 160; _list.selectionChanged += Select; root.Add(_list);
            var paging = new VisualElement(); paging.style.flexDirection = FlexDirection.Row;
            paging.Add(new Button(() => { _offset = Math.Max(0, _offset - 50); Refresh(); }) { text = "Previous" });
            paging.Add(new Button(() => { if (_rows.Count == 50) { _offset += 50; Refresh(); } }) { text = "Next" }); _page = new Label(); paging.Add(_page); root.Add(paging);
            _name = new TextField("Name"); _description = new TextField("Description"); root.Add(_name); root.Add(_description);
            _source = new DropdownField("Capture from", new List<string> { "Pending configuration", "Applied settings" }, 0); root.Add(_source);
            var mask = new Foldout { text = "Settings included in a new preset", value = false };
            var definitions = _service.Snapshot().Where(state => state.Definition.PresetEligible).ToList(); _selectedSettings.Clear();
            foreach (var state in definitions) _selectedSettings.Add(state.Definition.Id);
            var categoryControls = new List<(Toggle toggle, string[] ids)>();
            void RefreshCategories()
            {
                foreach (var item in categoryControls)
                {
                    int selected = item.ids.Count(id => _selectedSettings.Contains(id));
                    item.toggle.SetValueWithoutNotify(selected == item.ids.Length);
                    item.toggle.showMixedValue = selected > 0 && selected < item.ids.Length;
                }
            }
            var selection = new ListView { itemsSource = definitions, fixedItemHeight = 28, selectionType = SelectionType.None, makeItem = () => new Toggle() };
            selection.style.height = 160;
            selection.bindItem = (element, index) =>
            {
                var toggle = (Toggle)element; string settingId = definitions[index].Definition.Id; toggle.label = definitions[index].Definition.Label;
                toggle.SetValueWithoutNotify(_selectedSettings.Contains(settingId));
                EventCallback<ChangeEvent<bool>> callback = change => { if (change.newValue) _selectedSettings.Add(settingId); else _selectedSettings.Remove(settingId); RefreshCategories(); };
                toggle.userData = callback; toggle.RegisterValueChangedCallback(callback);
            };
            selection.unbindItem = (element, _) => { var toggle = (Toggle)element; if (toggle.userData is EventCallback<ChangeEvent<bool>> callback) toggle.UnregisterValueChangedCallback(callback); toggle.userData = null; };
            mask.Add(new Button(() => { foreach (var state in definitions) _selectedSettings.Add(state.Definition.Id); selection.Rebuild(); RefreshCategories(); }) { text = "Select All" });
            mask.Add(new Button(() => { _selectedSettings.Clear(); selection.Rebuild(); RefreshCategories(); }) { text = "Select None" }); mask.Add(selection); root.Add(mask);
            foreach (var category in definitions.GroupBy(state => state.Definition.Category))
            {
                var ids = category.Select(state => state.Definition.Id).ToArray();
                var categoryToggle = new Toggle(category.First().Definition.CategoryLabel); categoryToggle.SetValueWithoutNotify(true);
                categoryControls.Add((categoryToggle, ids));
                categoryToggle.RegisterValueChangedCallback(change => { foreach (string id in ids) { if (change.newValue) _selectedSettings.Add(id); else _selectedSettings.Remove(id); } selection.Rebuild(); RefreshCategories(); });
                mask.Insert(0, categoryToggle);
            }
            var actions = new VisualElement(); actions.style.flexDirection = FlexDirection.Row; actions.style.flexWrap = Wrap.Wrap;
            actions.Add(new Button(() => Run(() => { _presets.CreatePreset(_name.value, _description.value, _selectedSettings, _source.index == 0 ? FORGE_PRESET_SOURCE.PENDING_CONFIGURATION : FORGE_PRESET_SOURCE.APPLIED_SETTINGS); Refresh(); return "Preset created. Game settings have not changed."; })) { text = "Create New" });
            actions.Add(new Button(() => Run(() => { RequireSelection(); var unavailable = _presets.StagePreset(_selected.Id, _selected.Fingerprint); return unavailable.Count == 0 ? "Preset staged. Return to Settings to review and Apply." : "Preset staged with unavailable entries: " + string.Join(", ", unavailable); })) { text = "Stage Selected" });
            actions.Add(new Button(() => Run(() => { RequireSelection(); _presets.RenamePreset(_selected.Id, _name.value, _description.value, _selected.Fingerprint); Refresh(); return "Preset renamed."; })) { text = "Rename" });
            actions.Add(new Button(() => Run(() => { RequireSelection(); _presets.DuplicatePreset(_selected.Id, _name.value, _selected.Fingerprint); Refresh(); return "Preset duplicated."; })) { text = "Duplicate" });
            actions.Add(new Button(() => Run(() => { RequireSelection(); if (_selected.Protected) throw new InvalidOperationException("Default is protected."); _deleteConfirmation.style.display = DisplayStyle.Flex; return "Confirm deletion of " + _selected.Name + ". Current settings are unchanged."; })) { text = "Delete" });
            actions.Add(new Button(() => Run(() => { byte[] bytes = UiSettingsPresetFiles.Import(); if (bytes == null) return "Import cancelled."; _presets.ImportPreset(bytes, _name.value); Refresh(); return "Preset imported. Stage it to review its values."; })) { text = "Import as New" });
            actions.Add(new Button(() => Run(() => { RequireSelection(); return UiSettingsPresetFiles.Export(_presets.ExportPreset(_selected.Id, _selected.Fingerprint)) ? "Preset exported." : "Export cancelled."; })) { text = "Export Selected" }); root.Add(actions);
            _deleteConfirmation = new VisualElement(); _deleteConfirmation.style.display = DisplayStyle.None;
            _deleteConfirmation.Add(new Button(() => Run(() => { RequireSelection(); _presets.DeletePreset(_selected.Id, true, _selected.Fingerprint); _deleteConfirmation.style.display = DisplayStyle.None; Refresh(); return "Preset deleted. Current settings are unchanged."; })) { text = "Confirm Delete" });
            _deleteConfirmation.Add(new Button(() => _deleteConfirmation.style.display = DisplayStyle.None) { text = "Keep Preset" }); root.Add(_deleteConfirmation);
            if (_service is IForgeSettingsPresetRecovery recovery)
            {
                _backup = new DropdownField("Validated preset backup") { choices = new List<string>() }; root.Add(_backup);
                root.Add(new Button(() => Run(() => { RequireSelection(); if (_selected.Protected || string.IsNullOrEmpty(_backup.value)) throw new InvalidOperationException("Select a custom preset and its validated backup."); _restoreConfirmation.style.display = DisplayStyle.Flex; return "Restore only this preset? Its current bytes will be preserved. Game settings will not change."; })) { text = "Review Preset Recovery" });
                _restoreConfirmation = new VisualElement(); _restoreConfirmation.style.display = DisplayStyle.None;
                _restoreConfirmation.Add(new Button(() => Run(() => { RequireSelection(); recovery.RestorePreset(_selected.Id, _backup.value, _selected.Fingerprint); _restoreConfirmation.style.display = DisplayStyle.None; Refresh(); return "Preset recovered. Stage it separately to review game-setting changes."; })) { text = "Confirm Preset Recovery" });
                _restoreConfirmation.Add(new Button(() => _restoreConfirmation.style.display = DisplayStyle.None) { text = "Cancel Recovery" }); root.Add(_restoreConfirmation);
            }
            _feedback = new Label(); _feedback.style.whiteSpace = WhiteSpace.Normal; root.Add(_feedback);
            root.Add(new Button(Refresh) { text = "Refresh Library" }); root.Add(new Button(() => _navigator.Close()) { text = "Back to Settings" }); _appearanceAttachment = UiSettingsPresentation.Attach(root, _appearance); Refresh(); return root;
        }
        /// <summary>Updates fields and available backups for the selected preset and clears pending confirmations.</summary>
        /// <param name="selection">The current list selection reported by UI Toolkit.</param>
        private void Select(IEnumerable<object> selection)
        {
            _selected = selection.OfType<ForgeSettingsPreset>().FirstOrDefault(); _deleteConfirmation.style.display = DisplayStyle.None;
            if (_restoreConfirmation != null) _restoreConfirmation.style.display = DisplayStyle.None;
            if (_backup != null) { _backup.choices = new List<string>(); _backup.SetValueWithoutNotify(""); }
            if (_selected == null) return; _name.SetValueWithoutNotify(_selected.Name); _description.SetValueWithoutNotify(_selected.Description); _feedback.text = _selected.Error;
            if (_backup != null && !_selected.Protected && _service is IForgeSettingsPresetRecovery recovery)
                try { _backup.choices = recovery.PresetBackups(_selected.Id).ToList(); if (_backup.choices.Count > 0) _backup.SetValueWithoutNotify(_backup.choices[0]); } catch (Exception error) { _feedback.text = error.Message; }
        }
        /// <summary>Reloads the current bounded page and resets the previous selection.</summary>
        private void Refresh()
        { _selected = null; _rows.Clear(); _rows.AddRange(_presets.ListPresets(_search, _offset, 50)); _list.ClearSelection(); _list.Rebuild(); _page.text = "Page " + (_offset / 50 + 1); }
        /// <summary>Rejects library actions that require a preset when no row is selected.</summary>
        private void RequireSelection() { if (_selected == null) throw new InvalidOperationException("Select a preset first."); }
        /// <summary>Runs a requested library action when Settings is idle and reports its outcome.</summary>
        /// <param name="action">The explicit operation returning its status message.</param>
        private void Run(Func<string> action) { try { if (_service.IsBusy) throw new InvalidOperationException("Wait for Apply to finish."); _feedback.text = action(); } catch (Exception error) { _feedback.text = error.Message; } }
        /// <summary>Detaches this library view's appearance and selection observers.</summary>
        private void Release() { _appearanceAttachment?.Dispose(); _appearanceAttachment = null; if (_list != null) _list.selectionChanged -= Select; _list = null; _selected = null; }
        /// <summary>Releases only the owned library screen and callbacks.</summary>
        public void Dispose() { if (_disposed) return; _disposed = true; Release(); if (!_navigator.IsDisposed) _navigator.Withdraw(_id); }
    }
}
