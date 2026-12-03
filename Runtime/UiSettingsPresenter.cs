// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Geurts.GameForge.God;
using UnityEngine.UIElements;

namespace Geurts.GameForge.UserInterface
{
    /// <summary>Settings requests presented through the existing navigator, retaining caller focus and input ownership.</summary>
    public sealed class UiSettingsPresenter : IForgeSettingsPresenter, IDisposable
    {
        private readonly ScreenNavigator _navigator;
        private readonly IForgeSettingsService _service;
        private readonly IDisposable _attachment;
        private readonly UiAppearanceService _appearance;
        private readonly BindingConflictDialogs _bindingConflicts;
        private IDisposable _appearanceAttachment;
        private readonly List<UiSettingsBinding> _bindings = new List<UiSettingsBinding>();
        private TaskCompletionSource<FORGE_SETTINGS_CHOICE> _answer;
        private IVisualElementScheduledItem _countdown;

        private bool _disposed;
        public bool Ready => !_disposed && !_navigator.IsDisposed && _navigator.HasAttachedPanel;
        /// <summary>Attaches one presenter to a service without opening a menu or creating project files.</summary>
        /// <param name="navigator">Existing UI navigation owner.</param>
        /// <param name="service">Optional shared Settings service.</param>
        /// <param name="appearance">Existing UI Appearance owner.</param>
        public UiSettingsPresenter(ScreenNavigator navigator, IForgeSettingsService service, UiAppearanceService appearance = null)
        {
            _navigator = navigator ?? throw new ArgumentNullException(nameof(navigator)); _service = service ?? throw new ArgumentNullException(nameof(service));
            _appearance = appearance; _attachment = service.AttachPresenter(this); _bindingConflicts = new BindingConflictDialogs(navigator, service, appearance);
        }

        /// <summary>Shows explicit choices. Dismissal, cancellation and host teardown never mean Keep.</summary>
        /// <param name="request">Immutable revision-bound request requiring a decision.</param>
        /// <param name="cancellation">Cancellation requested by the operation owner.</param>
        /// <returns>An awaitable result completing after the documented operation.</returns>
        public async Task<FORGE_SETTINGS_CHOICE> PresentAsync(ForgeSettingsRequest request, CancellationToken cancellation)
        {
            if (request.Kind == FORGE_SETTINGS_REQUEST.CONFLICT && _bindingConflicts.ShowCurrent()) return FORGE_SETTINGS_CHOICE.CANCEL;
            if (!Ready || _answer != null) return FORGE_SETTINGS_CHOICE.CANCEL;
            _answer = new TaskCompletionSource<FORGE_SETTINGS_CHOICE>(TaskCreationOptions.RunContinuationsAsynchronously); var answer = _answer;
            string id = "settings-request-" + request.Id.ToString("N");
            _navigator.Register(new ScreenDefinition(id, () => Create(request), "conservative-choice", true, _ => answer.TrySetResult(FORGE_SETTINGS_CHOICE.CANCEL)));
            try
            {
                if (!_navigator.OpenPopup(id)) return FORGE_SETTINGS_CHOICE.CANCEL;
                using (cancellation.Register(() => answer.TrySetResult(FORGE_SETTINGS_CHOICE.CANCEL))) return await answer.Task;
            }
            finally
            {
                _countdown?.Pause(); _countdown = null;
                _appearanceAttachment?.Dispose(); _appearanceAttachment = null;
                foreach (var binding in _bindings) binding.Dispose(); _bindings.Clear();
                _answer = null;
                if (!_navigator.IsDisposed)
                {
                    _navigator.Withdraw(id);
                }

            }
        }
        /// <summary>Builds the modal that matches the active Settings request and wires its response controls.</summary>
        /// <param name="request">The active service request and its display data.</param>
        /// <returns>A fresh tree for the selected request.</returns>
        private VisualElement Create(ForgeSettingsRequest request)
        {
            var root = new ScrollView(); root.AddToClassList("geurts-settings-dialog");
            var message = new Label(request.Message); message.style.whiteSpace = WhiteSpace.Normal; root.Add(message);
            if (request.Kind == FORGE_SETTINGS_REQUEST.CONFLICT)
                foreach (string id in request.Settings)
                { try { var binding = new UiSettingsBinding(_service, id); _bindings.Add(binding); root.Add(binding.Root); } catch (ArgumentException) { root.Add(new Label("Unavailable definition: " + id)); } }
            if (request.Kind == FORGE_SETTINGS_REQUEST.DISPLAY_CONFIRMATION)
            {
                var countdown = new Label(); root.Add(countdown);
                _countdown = root.schedule.Execute(() =>
                {
                    double remaining = request.Deadline - _service.Now; countdown.text = "Reverting in " + Math.Max(0, Math.Ceiling(remaining)) + " seconds";
                    if (remaining <= 0) _answer?.TrySetResult(FORGE_SETTINGS_CHOICE.REVERT);
                }).Every(50);
                root.Add(Choice("Keep Changes", FORGE_SETTINGS_CHOICE.KEEP)); root.Add(Choice("Revert", FORGE_SETTINGS_CHOICE.REVERT, true));
            }
            else if (request.Kind == FORGE_SETTINGS_REQUEST.DIRTY_EXIT)
            { root.Add(Choice("Apply Changes", FORGE_SETTINGS_CHOICE.APPLY)); root.Add(Choice("Discard Changes", FORGE_SETTINGS_CHOICE.DISCARD)); root.Add(Choice("Keep Editing", FORGE_SETTINGS_CHOICE.CANCEL, true)); }
            else if (request.Kind == FORGE_SETTINGS_REQUEST.RECOVERY && _service is IForgeSettingsFiles files)
            {
                var feedback = new Label(); feedback.style.whiteSpace = WhiteSpace.Normal;
                void Prepare(FORGE_SETTINGS_RECOVERY choice, string backup = null)
                { try { files.PrepareRecovery(choice, backup); _answer?.TrySetResult(FORGE_SETTINGS_CHOICE.REVIEW); } catch (Exception error) { feedback.text = error.Message; } }
                root.Add(new Button(() => Prepare(FORGE_SETTINGS_RECOVERY.RESET)) { text = "Stage Reset to Default" });
                var backups = files.AvailableBackups().ToList();
                if (backups.Count > 0)
                {
                    var select = new DropdownField("Validated backup", backups, 0); root.Add(select);
                    root.Add(new Button(() => Prepare(FORGE_SETTINGS_RECOVERY.BACKUP, select.value)) { text = "Stage Selected Backup" });
                }
                root.Add(new Button(() => Prepare(FORGE_SETTINGS_RECOVERY.RETRY_AFTER_REPAIR)) { text = "Retry After Repair" });
                root.Add(feedback); root.Add(Choice("Keep Editing", FORGE_SETTINGS_CHOICE.CANCEL, true));
            }
            else if (request.Kind == FORGE_SETTINGS_REQUEST.EXTERNAL_CHANGE && _service is IForgeSettingsFiles reviewFiles)
            {
                var review = new VisualElement(); root.Add(review); var feedback = new Label(); root.Add(feedback);
                root.Add(new Button(() => BuildMerge(reviewFiles, review, feedback)) { text = "Review External Changes" });
                root.Add(Choice("Later", FORGE_SETTINGS_CHOICE.CANCEL, true));
            }
            else
            {
                if (request.Kind == FORGE_SETTINGS_REQUEST.ERROR) root.Add(Choice("Retry Save", FORGE_SETTINGS_CHOICE.RETRY));
                if (request.Kind == FORGE_SETTINGS_REQUEST.CONFLICT)
                {
                    var validation = new Label(); root.Add(validation);
                    root.Add(new Button(() => { var conflicts = _service.Validate(); validation.text = conflicts.Count == 0 ? "Conflicts resolved. Return to editing and Apply." : string.Join("\n", conflicts.Select(conflict => conflict.Reason)); }) { text = "Recheck" });
                }
                root.Add(Choice("Return to editing", FORGE_SETTINGS_CHOICE.CANCEL, true));
            }
            _appearanceAttachment = UiSettingsPresentation.Attach(root, _appearance); return root;
        }
        /// <summary>Builds editable review rows from the file owner's external-merge results.</summary>
        /// <param name="files">The owner exposing file review and merge operations.</param>
        /// <param name="container">The current dialog section to populate.</param>
        /// <param name="feedback">The label used to report review feedback.</param>
        private void BuildMerge(IForgeSettingsFiles files, VisualElement container, Label feedback)
        {
            try
            {
                var conflicts = files.BeginExternalReview(); container.Clear();
                var choices = new Dictionary<string, ForgeSettingValue>();
                Dictionary<string, ForgeSettingDescriptor> definitions = null;
                if (conflicts.Count > 1)
                {
                    // Reuse one view of the immutable definitions. Taking a snapshot also checks provider availability.
                    var snapshot = _service.Snapshot();
                    definitions = new Dictionary<string, ForgeSettingDescriptor>(snapshot.Count, StringComparer.Ordinal);
                    foreach (var setting in snapshot)
                        definitions.TryAdd(setting.Definition.Id, setting.Definition);
                }
                foreach (var conflict in conflicts)
                {
                    ForgeSettingDescriptor definition = null;
                    if (definitions == null)
                        definition = _service.Snapshot().FirstOrDefault(setting => setting.Definition.Id == conflict.Id)?.Definition;
                    else if (conflict.Id != null)
                        definitions.TryGetValue(conflict.Id, out definition);
                    var row = new VisualElement();
                    row.Add(new Label(definition?.Label ?? conflict.Id));
                    row.Add(new Label("Local: " + (conflict.Local?.Text ?? "Default") + " | File: " + (conflict.External?.Text ?? "Default")));
                    var select = new DropdownField("Use", new List<string> { "Choose a value", "Local", "File", "Default", "Custom" }, 0);
                    var custom = new TextField("Custom value"); custom.SetEnabled(false);
                    void Resolve()
                    {
                        choices.Remove(conflict.Id); custom.SetEnabled(select.value == "Custom");
                        try
                        {
                            if (select.value == "Local") choices[conflict.Id] = conflict.Local;
                            else if (select.value == "File") choices[conflict.Id] = conflict.External;
                            else if (select.value == "Default") choices[conflict.Id] = null;
                            else if (select.value == "Custom")
                            {
                                var value = ForgeSettingValue.Parse(definition?.Default.Codec ?? conflict.Local?.Codec ?? conflict.External.Codec, custom.value);
                                string error = definition?.Validate(value); if (error != null) throw new ArgumentException(error);
                                choices[conflict.Id] = value;
                            }
                            feedback.text = "";
                        }
                        catch (Exception error) { feedback.text = error.Message; }
                    }
                    select.RegisterValueChangedCallback(_ => Resolve()); custom.RegisterValueChangedCallback(_ => Resolve());
                    row.Add(select); row.Add(custom); container.Add(row);
                }
                if (conflicts.Count == 0) container.Add(new Label("The changes do not overlap. Stage the merged values to review them before Apply."));
                container.Add(new Button(() =>
                {
                    try { files.CompleteExternalReview(choices); _answer?.TrySetResult(FORGE_SETTINGS_CHOICE.REVIEW); }
                    catch (Exception error) { feedback.text = error.Message; }
                }) { text = "Stage Reviewed Merge" });
                UiSettingsPresentation.Decorate(container); _appearance?.Apply(container);
            }
            catch (Exception error) { feedback.text = error.Message; }
        }
        /// <summary>Creates a modal button that completes the pending choice when pressed.</summary>
        /// <param name="label">The button caption.</param>
        /// <param name="choice">The response to submit.</param>
        /// <param name="conservative">Whether to mark the button as the conservative focus target.</param>
        /// <returns>The new response button.</returns>
        private Button Choice(string label, FORGE_SETTINGS_CHOICE choice, bool conservative = false) => new Button(() => _answer?.TrySetResult(choice)) { text = label, name = conservative ? "conservative-choice" : null };
        /// <summary>Cancels an outstanding request and releases the service attachment. Navigation remains owned by the caller.</summary>
        public void Dispose()
        { if (_disposed) return; _disposed = true; _bindingConflicts.Dispose(); _attachment.Dispose(); _answer?.TrySetResult(FORGE_SETTINGS_CHOICE.CANCEL); _countdown?.Pause(); }

        /// <summary>Owns independently retained modal collision editors; a new pair opens above earlier unresolved editors.</summary>
        private sealed class BindingConflictDialogs : IDisposable
        {
            private readonly ScreenNavigator _navigator;
            private readonly IForgeSettingsService _service;
            private readonly UiAppearanceService _appearance;
            private readonly Dictionary<string, Dialog> _dialogs = new Dictionary<string, Dialog>(StringComparer.Ordinal);
            private readonly Dictionary<string, string> _dismissed = new Dictionary<string, string>(StringComparer.Ordinal);
            private readonly HashSet<string> _registered = new HashSet<string>(StringComparer.Ordinal);
            private bool _refreshing, _disposed;
            /// <summary>Observes the shared draft without starting capture or applying values.</summary>
            internal BindingConflictDialogs(ScreenNavigator navigator, IForgeSettingsService service, UiAppearanceService appearance)
            { _navigator = navigator; _service = service; _appearance = appearance; service.Changed += Refresh; }
            /// <summary>Opens currently unresolved binding pairs after an explicit Apply/Review request.</summary>
            internal bool ShowCurrent() { _dismissed.Clear(); Refresh(); return _dialogs.Count > 0; }
            /// <summary>Finds new collisions while keeping existing editor instances and their shared draft intact.</summary>
            private void Refresh()
            {
                if (_disposed || _refreshing || _service.IsBusy || _navigator.IsDisposed || _navigator.CurrentId == null) return;
                _refreshing = true;
                try
                {
                    // Closed-view release runs inside navigation. Retire its definition on the next safe draft event.
                    foreach (string identity in _registered.Where(identity => !_navigator.Contains(identity)).ToArray())
                    { _navigator.Unregister(identity); _registered.Remove(identity); }
                    var validation = _service.Validate();
                    var states = validation.Count > 0 ? _service.Snapshot().ToDictionary(state => state.Definition.Id, StringComparer.Ordinal) : null;
                    var conflicts = states == null ? Array.Empty<ForgeSettingsConflict>() : validation.Where(conflict => conflict.Settings.Count > 0
                        && conflict.Settings.All(identity => states.TryGetValue(identity, out var state) && state.Available
                            && (state.Definition.Default.Codec == "InputBinding" || state.Definition.Default.Codec == "InputBindingList"))).ToArray();
                    var current = new HashSet<string>(conflicts.Select(Key), StringComparer.Ordinal);
                    foreach (var dialog in _dialogs.Values)
                    {
                        bool unresolved = current.Contains(dialog.Key);
                        dialog.Status.text = unresolved ? "Change or remove either conflicting binding. Changes remain pending until Apply." : "This conflict is resolved. Continue to the previous dialog.";
                        dialog.Continue.SetEnabled(!unresolved);
                    }
                    if (!_service.HasPending) _dismissed.Clear();
                    foreach (var conflict in conflicts)
                    {
                        string key = Key(conflict); string signature = Signature(conflict.Settings, states);
                        if (_dialogs.ContainsKey(key) || (_dismissed.TryGetValue(key, out var dismissed) && dismissed == signature)) continue;
                        if (!_service.HasPending) continue;
                        var dialog = new Dialog(key, conflict.Settings.ToArray());
                        _dialogs.Add(key, dialog);
                        _navigator.Register(new ScreenDefinition(dialog.Identity, () => Create(dialog, conflict.Reason), "conflict_return", true, _ => Release(dialog)));
                        _registered.Add(dialog.Identity);
                        if (!_navigator.OpenPopup(dialog.Identity)) { _navigator.Unregister(dialog.Identity); _registered.Remove(dialog.Identity); Release(dialog); break; }
                    }
                }
                finally { _refreshing = false; }
            }
            /// <summary>Builds editable rows for both named controls using the same production binding view as the menu.</summary>
            private VisualElement Create(Dialog dialog, string reason)
            {
                var root = new ScrollView { name = "binding_conflict" }; root.AddToClassList("geurts-settings-dialog");
                root.Add(new Label("Keybinding conflict"));
                var message = new Label(reason); message.style.whiteSpace = WhiteSpace.Normal; root.Add(message);
                foreach (string identity in dialog.Settings)
                { var binding = new UiSettingsBinding(_service, identity); dialog.Bindings.Add(binding); root.Add(binding.Root); }
                dialog.Status = new Label("Change or remove either conflicting binding. Changes remain pending until Apply.");
                dialog.Status.style.whiteSpace = WhiteSpace.Normal; root.Add(dialog.Status);
                dialog.Continue = new Button(() => { if (_navigator.CurrentId == dialog.Identity) _navigator.Close(); }) { text = "Continue", name = "conflict_continue" };
                dialog.Continue.SetEnabled(false); root.Add(dialog.Continue);
                root.Add(new Button(() => { if (_navigator.CurrentId == dialog.Identity) _navigator.Close(); }) { text = "Return to editing", name = "conflict_return" });
                dialog.Appearance = UiSettingsPresentation.Attach(root, _appearance); return root;
            }
            /// <summary>Builds a stable unordered identity for one pair of setting fields.</summary>
            private static string Key(ForgeSettingsConflict conflict) => string.Join("|", conflict.Settings.OrderBy(identity => identity, StringComparer.Ordinal));
            /// <summary>Tracks exact draft values so dismissing a popup does not reopen it on unrelated notifications.</summary>
            private static string Signature(IEnumerable<string> identities, IReadOnlyDictionary<string, ForgeSettingState> states)
                => string.Join("\n", identities.OrderBy(identity => identity, StringComparer.Ordinal).Select(identity => states.TryGetValue(identity, out var state) ? state.DisplayValue.Text : "Unavailable"));
            /// <summary>Releases only the closed editor and retains all pending settings and other popup layers.</summary>
            private void Release(Dialog dialog)
            {
                foreach (var binding in dialog.Bindings) binding.Dispose(); dialog.Bindings.Clear(); dialog.Appearance?.Dispose(); dialog.Appearance = null;
                _dialogs.Remove(dialog.Key);
                if (!_disposed) _dismissed[dialog.Key] = Signature(dialog.Settings, _service.Snapshot().ToDictionary(state => state.Definition.Id, StringComparer.Ordinal));
            }
            /// <summary>Withdraws this owner's dialogs even when another owner's popup is above them.</summary>
            public void Dispose()
            {
                if (_disposed) return; _disposed = true; _service.Changed -= Refresh;
                foreach (var dialog in _dialogs.Values.ToArray())
                { if (!_navigator.IsDisposed) _navigator.Withdraw(dialog.Identity); else Release(dialog); }
                if (!_navigator.IsDisposed) foreach (string identity in _registered) _navigator.Unregister(identity);
                _registered.Clear();
                _dismissed.Clear();
            }
            /// <summary>Retains a collision editor's own controls, appearance subscription and modal identity.</summary>
            private sealed class Dialog
            {
                internal readonly string Key;
                internal readonly string[] Settings;
                internal readonly string Identity = "binding_conflict_" + Guid.NewGuid().ToString("N");
                internal readonly List<UiSettingsBinding> Bindings = new List<UiSettingsBinding>();
                internal Label Status;
                internal Button Continue;
                internal IDisposable Appearance;
                /// <summary>Creates one independent popup lifetime for the conflicting fields.</summary>
                internal Dialog(string key, string[] settings) { Key = key; Settings = settings; }
            }
        }
    }
}
