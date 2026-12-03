// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Geurts.GameForge.God;
using UnityEngine.UIElements;

namespace Geurts.GameForge.UserInterface
{
    /// <summary>Opt-in real Settings screen using existing navigation and virtualized reusable bindings.</summary>
    public sealed class UiSettingsScreen : IDisposable
    {
        private readonly IForgeSettingsService _service;
        private readonly ScreenNavigator _navigator;
        private readonly UiSettingsPresenter _presenter;
        private readonly UiSettingsPresetLibrary _presets;
        private readonly UiAppearanceService _appearance;
        private IDisposable _appearanceAttachment;
        private readonly string _id;
        private readonly HashSet<string> _selection;
        private readonly bool _preview;
        private Label _empty;
        private readonly List<ForgeSettingState> _rows = new List<ForgeSettingState>();
        private (ForgeSettingDescriptor Definition, bool Available)[] _rowInputs;
        private List<int> _rowSourceIndices;
        private readonly HashSet<UiSettingsBinding> _visible = new HashSet<UiSettingsBinding>();
        private VisualElement _root;
        private ListView _list;
        private Label _status;
        private Button _apply, _cancel, _review;
        private ConditionalWeakTable<ForgeSettingDescriptor, string> _searchText;
        private string _search = "";
        private string _category = "";
        private DropdownField _categories;
        private readonly List<string> _categoryKeys = new List<string>();
        private bool _closing, _disposed;

        /// <summary>Registers a new screen identity without replacing existing menus, demos, themes or Appearance.</summary>
        /// <param name="navigator">Existing UI navigation owner.</param>
        /// <param name="service">Optional shared Settings service.</param>
        /// <param name="id">Stable owner-qualified identity.</param>
        /// <param name="appearance">Existing UI Appearance owner.</param>
        public UiSettingsScreen(ScreenNavigator navigator, IForgeSettingsService service, string id = "game-settings", UiAppearanceService appearance = null, IEnumerable<string> selection = null, bool preview = false)
        {
            _selection = selection == null ? null : new HashSet<string>(selection, StringComparer.Ordinal); _preview = preview;
            _navigator = navigator; _service = service; _id = id; _appearance = appearance; _presenter = new UiSettingsPresenter(navigator, service, appearance);
            if (!preview && service is IForgeSettingsPresets presets) _presets = new UiSettingsPresetLibrary(navigator, service, presets, id + "-presets", appearance);
            var definition = new ScreenDefinition(id, Create, "settings-search", false, _ => ReleaseView()) { RequestDismiss = RequestClose };
            try { navigator.Register(definition); } catch { _presets?.Dispose(); _presenter.Dispose(); throw; }
        }
        /// <summary>Opens the opt-in popup above the caller, retaining its pause and input policy.</summary>
        /// <returns>The open result described above.</returns>
        public bool Open() => !_disposed && _navigator.OpenPopup(_id);
        /// <summary>Creates the Settings popup, virtualized control rows and shared draft actions.</summary>
        /// <returns>The live Settings popup root owned by the navigator.</returns>
        private VisualElement Create()
        {
            _root = new VisualElement { name = "geurts-real-settings" }; _root.AddToClassList("geurts-settings-screen"); _root.style.flexGrow = 1;
            _root.Add(new Label(_preview ? "Preview — Auto Settings Menu" : "Auto Settings Menu"));
            var scope = new Label("Apply and Cancel affect the shared Settings draft, including edits outside this catalogue."); scope.style.whiteSpace = WhiteSpace.Normal; _root.Add(scope);
            if (_preview) { var notice = new Label("Preview values only. Files, import/export, quit and real effects are unavailable."); notice.style.whiteSpace = WhiteSpace.Normal; _root.Add(notice); }
            var search = new TextField("Search") { name = "settings-search" }; search.RegisterValueChangedCallback(change => { _search = change.newValue; RefreshRows(); }); _root.Add(search);
            _categories = new DropdownField("Category") { name = "settings-category" };
            _categories.RegisterValueChangedCallback(_ =>
            {
                int index = _categories.index;
                if (index < 0 || index >= _categoryKeys.Count) return;
                _category = _categoryKeys[index]; RefreshRows();
            });
            _root.Add(_categories);
            _list = new ListView { itemsSource = _rows, virtualizationMethod = CollectionVirtualizationMethod.DynamicHeight, selectionType = SelectionType.None };
            _list.style.flexGrow = 1; _list.style.minHeight = 200;
            _list.makeItem = () => new VisualElement();
            _list.bindItem = (container, index) => { Unbind(container); var binding = new UiSettingsBinding(_service, _rows[index]); _visible.Add(binding); container.userData = binding; container.Add(binding.Root); UiSettingsPresentation.Decorate(binding.Root); _appearance?.Apply(binding.Root); };
            _list.unbindItem = (container, _) => Unbind(container);
            _root.Add(_list);
            _empty = new Label("This catalogue has no visible settings. Add definitions, enable Show in Auto Settings Menu and check provider availability."); _empty.style.whiteSpace = WhiteSpace.Normal; _root.Add(_empty);
            _status = new Label(); _status.style.whiteSpace = WhiteSpace.Normal; _root.Add(_status);
            var actions = new VisualElement(); actions.style.flexDirection = FlexDirection.Row; actions.style.flexWrap = Wrap.Wrap;
            _apply = new Button(Apply) { text = "Apply Changes" }; _cancel = new Button(() => _service.Cancel()) { text = "Cancel Changes" };
            actions.Add(_apply); actions.Add(_cancel); actions.Add(new Button(RetrySave) { text = "Retry Save" });
            _review = new Button(ReviewLatest) { text = "Review Notice" }; actions.Add(_review);
            if (!_preview && _service is IForgeSettingsFiles) actions.Add(new Button(ReviewExternal) { text = "Review File Changes" });
            if (_presets != null) actions.Add(new Button(() => _presets.Open()) { text = "Presets" });
            actions.Add(new Button(RequestClose) { text = "Back" }); _root.Add(actions);
            _appearanceAttachment = UiSettingsPresentation.Attach(_root, _appearance);
            _service.Changed += RefreshState; RefreshRows(); RefreshStatus(); return _root;
        }
        /// <summary>Refreshes filtered catalogue rows and preserves focused controls when the definitions are unchanged.</summary>
        /// <param name="force">Whether to rebuild rows even when their definitions match.</param>
        private void RefreshRows(bool force = true)
        {
            if (_list == null) return;
            var snapshot = _service.Snapshot();
            if (!force && MatchesRowInputs(snapshot))
            {
                RefreshRetainedRows(snapshot);
                return;
            }

            var inputs = new (ForgeSettingDescriptor Definition, bool Available)[snapshot.Count];
            var exposed = new List<int>();
            for (int index = 0; index < inputs.Length; index++)
            {
                var state = snapshot[index];
                var definition = state.Definition;
                inputs[index] = (definition, state.Available);
                if ((_selection == null || _selection.Contains(definition.Id)) && definition.Exposed &&
                    (!definition.DeveloperOnly || UnityEngine.Debug.isDebugBuild) && (!definition.HideUnavailable || state.Available))
                    exposed.Add(index);
            }
            var categories = exposed.Select(index => snapshot[index].Definition).OrderBy(definition => definition.CategoryOrder).ThenBy(definition => definition.Category, StringComparer.Ordinal).GroupBy(definition => definition.Category).ToArray();
            var keys = new[] { "" }.Concat(categories.Select(group => group.Key)).ToList();
            var labels = new[] { "All categories" }.Concat(categories.Select(group => group.First().CategoryLabel)).ToList();
            if (!_categoryKeys.SequenceEqual(keys) || !_categories.choices.SequenceEqual(labels))
            {
                _categoryKeys.Clear(); _categoryKeys.AddRange(keys);
                if (!_categoryKeys.Contains(_category)) _category = "";
                _categories.choices = labels;
                _categories.SetValueWithoutNotify(labels[_categoryKeys.IndexOf(_category)]);
            }
            var next = exposed.Where(index =>
                (string.IsNullOrEmpty(_category) || snapshot[index].Definition.Category == _category)
                && MatchesSearch(snapshot[index].Definition))
                .OrderBy(index => snapshot[index].Definition.CategoryOrder).ThenBy(index => snapshot[index].Definition.Category, StringComparer.Ordinal).ThenBy(index => snapshot[index].Definition.Order).ToList();
            _rowInputs = inputs;
            _rowSourceIndices = next;
            if (!force && _rows.Select(row => row.Definition).SequenceEqual(next.Select(index => snapshot[index].Definition)))
            {
                RefreshRetainedRows(snapshot);
                return;
            }

            _rows.Clear();
            foreach (int index in next) _rows.Add(snapshot[index]);
            _empty.style.display = _rows.Count == 0 ? DisplayStyle.Flex : DisplayStyle.None;
            _list.Rebuild();
        }

        /// <summary>Checks whether the latest snapshot can reuse the current category and row order.</summary>
        /// <param name="snapshot">The current provider-ordered Settings state.</param>
        /// <returns>True when definitions, source order, and availability that affects visibility match the last projection.</returns>
        private bool MatchesRowInputs(IReadOnlyList<ForgeSettingState> snapshot)
        {
            if (_rowInputs == null || _rowInputs.Length != snapshot.Count) return false;
            for (int index = 0; index < _rowInputs.Length; index++)
            {
                var state = snapshot[index];
                var input = _rowInputs[index];
                if (!ReferenceEquals(input.Definition, state.Definition) ||
                    (input.Definition.HideUnavailable && input.Available != state.Available)) return false;
            }
            return true;
        }

        /// <summary>Updates recycled and visible row data while keeping the existing native controls and their focus.</summary>
        /// <param name="snapshot">The current snapshot from which the retained row slots were selected.</param>
        private void RefreshRetainedRows(IReadOnlyList<ForgeSettingState> snapshot)
        {
            for (int index = 0; index < _rowSourceIndices.Count; index++) _rows[index] = snapshot[_rowSourceIndices[index]];
            RefreshVisible(snapshot);
        }

        /// <summary>Matches the same complete searchable text across the ordered authoring fields.</summary>
        /// <param name="definition">The immutable definition for one catalogue setting.</param>
        /// <returns>Whether the definition matches the current case-insensitive search.</returns>
        private bool MatchesSearch(ForgeSettingDescriptor definition)
        {
            if (string.IsNullOrEmpty(_search)) return true;
            // Weak identity keys let replaced definitions go even while the view stays open.
            _searchText ??= new ConditionalWeakTable<ForgeSettingDescriptor, string>();
            string searchable = _searchText.GetValue(definition, static source =>
                source.Label + " " + source.CategoryLabel + " " + source.Description + " " + source.SearchTerms);
            return searchable.IndexOf(_search, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>Uses the screen's current snapshot to hydrate existing controls without rebuilding them.</summary>
        /// <param name="snapshot">The same state read used to select the current catalogue rows.</param>
        private void RefreshVisible(IReadOnlyList<ForgeSettingState> snapshot)
        {
            if (_visible.Count == 0) return;
            var states = new Dictionary<string, ForgeSettingState>(snapshot.Count, StringComparer.Ordinal);
            foreach (var state in snapshot) states.TryAdd(state.Definition.Id, state);
            foreach (var binding in _visible.ToArray())
            {
                states.TryGetValue(binding.SettingId, out var state);
                binding.Refresh(state);
            }
        }

        /// <summary>Synchronizes Settings availability, pending state and the latest review notice.</summary>
        private void RefreshState()
        {
            if (_root == null) return;
            RefreshRows(false);
            RefreshStatus();
        }

        /// <summary>Updates pending actions and notice text without reading the catalogue again.</summary>
        private void RefreshStatus()
        {
            if (_root == null) return;
            _apply.SetEnabled(!_service.IsBusy && _service.HasPending); _cancel.SetEnabled(!_service.IsBusy && _service.HasPending);
            _status.text = _service.IsBusy ? "Applying changes..." : _service.HasPending ? "Unapplied changes" : "No pending edits";
            if (_preview) _status.text = "Preview: " + _status.text;
            var request = _service.Requests.LastOrDefault(); if (request != null) _status.text += "\n" + request.Message;
            _review.SetEnabled(!_service.IsBusy && request != null);
        }
        /// <summary>Applies the shared proposal and presents conflicts through the same owner, including manually placed rows.</summary>
        public async void Apply()
        { try { await ApplyAndPresent(); } catch (Exception error) { ShowError(error); } }
        /// <summary>Discards unapplied edits without closing the caller or changing active values.</summary>
        public void CancelChanges() { if (!_disposed && !_service.IsBusy) _service.Cancel(); }
        /// <summary>Applies the shared draft and presents any resulting conflict or recovery notice.</summary>
        /// <returns>Whether the resulting settings are saved with no pending edits.</returns>
        private async Task<bool> ApplyAndPresent()
        {
            var result = await _service.ApplyAsync(); RefreshState();
            var request = _service.Requests.LastOrDefault(item => item.Kind == FORGE_SETTINGS_REQUEST.CONFLICT || item.Kind == FORGE_SETTINGS_REQUEST.ERROR || item.Kind == FORGE_SETTINGS_REQUEST.RECOVERY);
            if (request != null) await PresentNotice(request);
            return !_service.HasPending && result.Saved;
        }
        /// <summary>Retries persistence through the Settings owner and refreshes the view when it completes.</summary>
        private async void RetrySave()
        { try { await _service.RetrySaveAsync(); RefreshState(); } catch (Exception error) { ShowError(error); } }
        /// <summary>Presents the current Settings notice when one is available.</summary>
        private async void ReviewLatest()
        { try { var request = _service.Requests.LastOrDefault(); if (request != null) await PresentNotice(request); } catch (Exception error) { ShowError(error); } }
        /// <summary>Requests review of file changes when the Settings owner is idle.</summary>
        private async void ReviewExternal()
        {
            if (_service.IsBusy) return;
            try { await PresentNotice(new ForgeSettingsRequest(FORGE_SETTINGS_REQUEST.EXTERNAL_CHANGE, _service.Revision, "Read the current file and review its changes before staging them.")); }
            catch (Exception error) { ShowError(error); }
        }
        /// <summary>Presents a Settings request and applies the selected retry or dismissal action.</summary>
        /// <param name="request">The owner-issued request to review.</param>
        private async Task PresentNotice(ForgeSettingsRequest request)
        {
            var choice = await _presenter.PresentAsync(request, CancellationToken.None);
            if (_disposed) return;
            if (choice == FORGE_SETTINGS_CHOICE.RETRY) await _service.RetrySaveAsync();
            if (choice == FORGE_SETTINGS_CHOICE.REVIEW || request.Kind == FORGE_SETTINGS_REQUEST.CONFLICT) _service.DismissRequest(request.Id);
            RefreshRows(); RefreshStatus();
        }
        /// <summary>Routes closing this Settings popup through the pending-edit decision.</summary>
        private void RequestClose() => RequestExit(() => { if (!_navigator.IsDisposed && _navigator.CurrentId == _id) _navigator.Close(); });
        /// <summary>Routes an explicitly wired Quit action through the same unapplied-changes decision.</summary>
        public void RequestQuit() { if (!_preview) RequestExit(() => UnityEngine.Application.Quit()); }
        /// <summary>Waits for the shared draft decision before invoking an approved close or quit action.</summary>
        /// <param name="accepted">The operation to perform after exit is accepted.</param>
        private async void RequestExit(Action accepted)
        {
            if (_closing || _disposed || _service.IsBusy) return; _closing = true;
            try
            {
                bool close = !_service.HasPending;
                if (!close)
                {
                    var request = new ForgeSettingsRequest(FORGE_SETTINGS_REQUEST.DIRTY_EXIT, _service.Revision, "There are unapplied changes. Apply them, discard them, or keep editing.");
                    var choice = await _presenter.PresentAsync(request, CancellationToken.None);
                    if (choice == FORGE_SETTINGS_CHOICE.DISCARD) { _service.Cancel(); close = true; }
                    else if (choice == FORGE_SETTINGS_CHOICE.APPLY) close = await ApplyAndPresent();
                }
                if (close && !_disposed) accepted();
            }
            catch (Exception error) { ShowError(error); }
            finally { _closing = false; }
        }
        /// <summary>Shows a failed Settings action and reports its error to Diagnostics.</summary>
        /// <param name="error">The error from the requested operation.</param>
        private void ShowError(Exception error) { if (_status != null) _status.text = error.Message; ForgeLog.Warning("Settings UI: " + error.Message, FORGE_AUDIENCE.DEVELOPER, null, "Settings"); }
        /// <summary>Releases a recycled Settings row's binding and clears its owned child controls.</summary>
        /// <param name="container">The virtualized row container being recycled.</param>
        private void Unbind(VisualElement container)
        { if (container.userData is UiSettingsBinding binding) { binding.Dispose(); _visible.Remove(binding); } container.userData = null; container.Clear(); }
        /// <summary>Releases the open Settings view and its row bindings while retaining the shared draft.</summary>
        private void ReleaseView()
        {
            if (_root == null) return;
            _service.Changed -= RefreshState;
            _appearanceAttachment?.Dispose();
            _appearanceAttachment = null;
            foreach (var binding in _visible) binding.Dispose();
            _visible.Clear();
            _list = null;
            _categories = null;
            _categoryKeys.Clear();
            _searchText = null;
            _rowInputs = null;
            _rowSourceIndices = null;
            _root = null;
        }
        /// <summary>Releases this registration and presenter; never alters unrelated menu assets or preferences.</summary>
        public void Dispose()
        {
            if (_disposed) return; _disposed = true; _presets?.Dispose(); _presenter.Dispose(); ReleaseView();
            if (!_navigator.IsDisposed) _navigator.Withdraw(_id);
        }
    }
}
