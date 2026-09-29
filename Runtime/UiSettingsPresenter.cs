// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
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
        { _navigator = navigator ?? throw new ArgumentNullException(nameof(navigator)); _service = service ?? throw new ArgumentNullException(nameof(service)); _appearance = appearance; _attachment = service.AttachPresenter(this); }

        /// <summary>Shows explicit choices. Dismissal, cancellation and host teardown never mean Keep.</summary>
        /// <param name="request">Immutable revision-bound request requiring a decision.</param>
        /// <param name="cancellation">Cancellation requested by the operation owner.</param>
        /// <returns>An awaitable result completing after the documented operation.</returns>
        public async Task<FORGE_SETTINGS_CHOICE> PresentAsync(ForgeSettingsRequest request, CancellationToken cancellation)
        {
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
                    if (_navigator.CurrentId == id) _navigator.Close();
                    if (!_navigator.Contains(id)) _navigator.Unregister(id);
                }

            }
        }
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
        private void BuildMerge(IForgeSettingsFiles files, VisualElement container, Label feedback)
        {
            try
            {
                var conflicts = files.BeginExternalReview(); container.Clear();
                var choices = new Dictionary<string, ForgeSettingValue>();
                foreach (var conflict in conflicts)
                {
                    var row = new VisualElement(); var state = _service.Snapshot().FirstOrDefault(item => item.Definition.Id == conflict.Id);
                    row.Add(new Label(state?.Definition.Label ?? conflict.Id));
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
                                var value = ForgeSettingValue.Parse(state?.Definition.Default.Codec ?? conflict.Local?.Codec ?? conflict.External.Codec, custom.value);
                                string error = state?.Definition.Validate(value); if (error != null) throw new ArgumentException(error);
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
        private Button Choice(string label, FORGE_SETTINGS_CHOICE choice, bool conservative = false) => new Button(() => _answer?.TrySetResult(choice)) { text = label, name = conservative ? "conservative-choice" : null };
        /// <summary>Cancels an outstanding request and releases the service attachment. Navigation remains owned by the caller.</summary>
        public void Dispose()
        { if (_disposed) return; _disposed = true; _attachment.Dispose(); _answer?.TrySetResult(FORGE_SETTINGS_CHOICE.CANCEL); _countdown?.Pause(); }
    }
}
