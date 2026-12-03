// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Reflection;
using System.Runtime.InteropServices;
using Geurts.GameForge.God;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.TestTools;

namespace Geurts.GameForge.UserInterface.Tests
{
    /// <summary>Optional UI contract tests compile with God alone and never require the Settings implementation.</summary>
    public sealed class UiSettingsBindingTests
    {
        /// <summary>Verifies host and optional Settings rebinding through God without a frame poll.</summary>
        /// <returns>The isolated Play Mode lifecycle checks.</returns>
        [UnityTest]
        public IEnumerator SceneSettingsConnectionFollowsRegistryAndProviderEvents()
        {
            bool previousEnabled = EditorSettings.enterPlayModeOptionsEnabled;
            var previousOptions = EditorSettings.enterPlayModeOptions;
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
            try
            {
                yield return new EnterPlayMode(expectDomainReload: false);
                BrickHost.Shutdown();
                var panel = ScriptableObject.CreateInstance<PanelSettings>();
                var theme = ScriptableObject.CreateInstance<UiTheme>();
                var main = ScriptableObject.CreateInstance<ScreenAsset>();
                var menu = ScriptableObject.CreateInstance<MenuAsset>();
                var owner = new GameObject("CTRL_UiRegistryFixture");
                owner.SetActive(false);
                try
                {
                    main.ConfigureControls("main", null, null, "back", true,
                        new[] { new UiControlBinding { ElementName = "back", Kind = UI_CONTROL_KIND.BUTTON, Caption = "Back", Action = UI_BUTTON_ACTION.BACK } });
                    menu.Configure(theme, new[] { main }, "main");
                    owner.AddComponent<PanelRenderer>().panelSettings = panel;
                    var host = owner.AddComponent<UserInterfaceHost>();
                    host.Configure(menu);
                    var connection = owner.AddComponent<UiSettingsConnection>();
                    owner.SetActive(true);
                    yield return null;
                    Assert.That(host.Navigator, Is.Null);

                    BrickHost.Initialize();
                    var registry = BrickHost.Current;
                    var navigator = host.Navigator;
                    Assert.That(navigator, Is.Not.Null, host.Status);
                    Assert.That(navigator.CurrentId, Is.EqualTo("main"));
                    connection.OpenSettings();
                    Assert.That(navigator.CurrentId, Is.EqualTo("main"));

                    var first = new SettingsPeer();
                    registry.Register(first);
                    connection.OpenSettings();
                    Assert.That(navigator.CurrentId, Is.EqualTo(connection.ScreenId));
                    first.Provider.Stage("game.test", ForgeSettingValue.Integer(2));
                    navigator.Register(new ScreenDefinition("other-owner", () => new VisualElement()));
                    navigator.OpenPopup("other-owner");
                    registry.Unregister(first.Id);
                    Assert.That(navigator.CurrentId, Is.EqualTo("other-owner"));
                    Assert.That(navigator.Contains(connection.ScreenId), Is.False);
                    Assert.That(first.Provider.HasPending, Is.True);
                    Assert.That(first.Provider.Observers, Is.Zero);
                    Assert.That(first.Provider.PresenterCount, Is.Zero);

                    BrickHost.Shutdown();
                    Assert.That(host.Navigator, Is.Null);
                    Assert.That(navigator.IsDisposed, Is.True);
                    BrickHost.Initialize();
                    Assert.That(BrickHost.Current, Is.Not.SameAs(registry));
                    Assert.That(host.Navigator, Is.Not.Null.And.Not.SameAs(navigator));
                    Assert.That(host.Navigator.CurrentId, Is.EqualTo("main"));

                    var replacement = new SettingsPeer();
                    BrickHost.Current.Register(replacement);
                    connection.OpenSettings();
                    Assert.That(host.Navigator.CurrentId, Is.EqualTo(connection.ScreenId));
                    Assert.That(replacement.Provider.PresenterCount, Is.EqualTo(1));
                    connection.enabled = false;
                    connection.OpenSettings();
                    Assert.That(host.Navigator.CurrentId, Is.EqualTo("main"));
                    Assert.That(replacement.Provider.PresenterCount, Is.Zero);

                    host.enabled = false;
                    BrickHost.Initialize();
                    Assert.That(host.Navigator, Is.Null);
                }
                finally
                {
                    foreach (UnityEngine.Object value in new UnityEngine.Object[] { owner, menu, main, theme, panel })
                        UnityEngine.Object.Destroy(value);
                }
                yield return new ExitPlayMode();
            }
            finally
            {
                EditorSettings.enterPlayModeOptions = previousOptions;
                EditorSettings.enterPlayModeOptionsEnabled = previousEnabled;
            }
        }

        /// <summary>Checks manual control admission, late definition availability, and release through God notifications.</summary>
        /// <returns>The isolated Play Mode lifecycle checks.</returns>
        [UnityTest]
        public IEnumerator ManualSlotFollowsRegistryAndLateDefinitionEvents()
        {
            bool previousEnabled = EditorSettings.enterPlayModeOptionsEnabled;
            var previousOptions = EditorSettings.enterPlayModeOptions;
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
            try
            {
                yield return new EnterPlayMode(expectDomainReload: false);
                BrickHost.Shutdown();
                var root = new VisualElement();
                var unrelated = new Label("Unrelated view content");
                root.Add(unrelated);
                using (var slot = new UiSettingsSlot(root, "game.test"))
                {
                    BrickHost.Initialize();
                    var first = new SettingsPeer();
                    first.Provider.Visible = false;
                    Assert.That(BrickHost.Current.Register(first), Is.True);
                    Assert.That(first.Provider.SnapshotReads, Is.EqualTo(1));
                    Assert.That(root.Q<IntegerField>("value"), Is.Null);
                    BrickHost.Current.Reconcile();
                    Assert.That(first.Provider.SnapshotReads, Is.EqualTo(1));

                    first.Provider.Visible = true;
                    first.Provider.Publish();
                    var field = root.Q<IntegerField>("value");
                    Assert.That(field, Is.Not.Null);
                    Assert.That(first.Provider.SnapshotReads, Is.EqualTo(2));
                    first.Provider.Stage("game.test", ForgeSettingValue.Integer(4));
                    Assert.That(root.Q<IntegerField>("value"), Is.SameAs(field));
                    Assert.That(field.value, Is.EqualTo(4));

                    BrickHost.Shutdown();
                    Assert.That(first.Provider.Observers, Is.Zero);
                    Assert.That(first.Provider.HasPending, Is.True);
                    Assert.That(root.Q<IntegerField>("value"), Is.Null);
                    BrickHost.Initialize();
                    var replacement = new SettingsPeer();
                    Assert.That(BrickHost.Current.Register(replacement), Is.True);
                    Assert.That(root.Q<IntegerField>("value").value, Is.EqualTo(1));

                    slot.Dispose();
                    Assert.That(replacement.Provider.Observers, Is.Zero);
                    Assert.That(root.childCount, Is.EqualTo(1));
                    Assert.That(root[0], Is.SameAs(unrelated));
                    BrickHost.Current.Unregister(replacement.Id);
                    Assert.That(root.childCount, Is.EqualTo(1));
                }
                yield return new ExitPlayMode();
            }
            finally
            {
                EditorSettings.enterPlayModeOptions = previousOptions;
                EditorSettings.enterPlayModeOptionsEnabled = previousEnabled;
            }
        }

        /// <summary>Supplies a controllable optional capability through the actual registry fixture.</summary>
        private sealed class SettingsPeer : IBrick
        {
            public string Id => "com.geurts.gameforge.ui.settings-fixture";
            public string DisplayName => "UI Settings fixture";
            public string Version => "1.0.0";
            public string[] Dependencies => new[] { BrickHost.GodId };
            internal Service Provider { get; } = new Service();
            /// <summary>Registers the fixture Settings capability without starting project services.</summary>
            /// <param name="context">The actual God registry's owner context.</param>
            public void Start(BrickContext context) => context.Provide<IForgeSettingsService>(Provider);
            /// <summary>Lets God withdraw the fixture Settings capability through its normal lifecycle.</summary>
            public void Stop() { }
        }

        /// <summary>Optional Settings withdrawal removes its hidden view without closing an unrelated popup or blocking reconnection.</summary>
        [Test] public void DisposingSettingsBeneathAnotherPopupPreservesTheOtherOwner()
        {
            var service = new Service(); var root = new VisualElement();
            using (var navigator = new ScreenNavigator(root))
            {
                navigator.Register(new ScreenDefinition("caller", () => new VisualElement())); navigator.Open("caller");
                navigator.Register(new ScreenDefinition("other-owner", () => new VisualElement()));
                var screen = new UiSettingsScreen(navigator, service); screen.Open(); navigator.OpenPopup("other-owner");
                screen.Dispose();
                Assert.That(navigator.CurrentId, Is.EqualTo("other-owner"));
                Assert.That(navigator.Contains("game-settings"), Is.False);
                Assert.That(service.Observers, Is.Zero); Assert.That(service.PresenterCount, Is.Zero);
                using (var replacement = new UiSettingsScreen(navigator, service))
                {
                    navigator.Close(); Assert.That(navigator.CurrentId, Is.EqualTo("caller"));
                    Assert.That(replacement.Open(), Is.True);
                }
            }
        }

        /// <summary>An open generated screen includes newly available rows and removes withdrawn hidden rows on notification.</summary>
        [Test] public void OpenScreenTracksProviderMembershipWithoutReopening()
        {
            var service = new Service { Visible = false }; var root = new VisualElement();
            using (var navigator = new ScreenNavigator(root))
            using (var screen = new UiSettingsScreen(navigator, service))
            {
                navigator.Register(new ScreenDefinition("caller", () => new VisualElement())); navigator.Open("caller"); screen.Open();
                var list = root.Q<ListView>(); Assert.That(list.itemsSource.Count, Is.Zero);
                var categories = root.Q<DropdownField>("settings-category");
                Assert.That(categories.choices, Is.EqualTo(new[] { "All categories" }));
                service.Visible = true; service.Publish(); Assert.That(list.itemsSource.Count, Is.EqualTo(1));
                Assert.That(categories.choices, Does.Contain("Game"));

                service.ReplacePrimaryDefinition(new ForgeSettingDescriptor("game.test", "game.owner", "Test setting",
                    "Hide this setting while its provider is unavailable", ForgeSettingValue.Integer(1), "Game", hideUnavailable: true));
                Assert.That(list.itemsSource.Count, Is.EqualTo(1));
                service.Available = false; service.Publish();
                Assert.That(list.itemsSource.Count, Is.Zero);
                Assert.That(categories.choices, Is.EqualTo(new[] { "All categories" }));
                service.Available = true; service.Publish();
                Assert.That(list.itemsSource.Count, Is.EqualTo(1));
                Assert.That(categories.choices, Does.Contain("Game"));

                service.Visible = false; service.Publish(); Assert.That(list.itemsSource.Count, Is.Zero);
                Assert.That(categories.choices, Is.EqualTo(new[] { "All categories" }));
                Assert.That(service.Submissions, Is.Zero, "Provider hydration must never stage a value.");
            }
            Assert.That(service.Observers, Is.Zero);
        }
        /// <summary>Materializes 32 generated rows without extra snapshots and retains current draft state when a row recycles.</summary>
        [Test]
        public void GeneratedRowsShareOneSnapshotPerNotification()
        {
            var service = new Service(definitionCount: 128);
            var root = new VisualElement();
            using (var navigator = new ScreenNavigator(root))
            using (var screen = new UiSettingsScreen(navigator, service))
            {
                Assert.That(screen.Open(), Is.True);
                var list = root.Q<ListView>();
                Assert.That(list.itemsSource.Count, Is.EqualTo(128));
                var containers = new VisualElement[32];
                try
                {
                    // Materialize rows through the same callbacks the native ListView uses while scrolling.
                    int before = service.SnapshotReads;
                    for (int index = 0; index < containers.Length; index++)
                    {
                        containers[index] = list.makeItem();
                        list.bindItem(containers[index], index);
                    }
                    Assert.That(service.SnapshotReads - before, Is.Zero, "Rows use the snapshot already read by the screen.");
                    var control = containers[0].Q<IntegerField>("value");
                    Assert.That(control.value, Is.EqualTo(1));
                    before = service.SnapshotReads;
                    service.Stage("game.test", ForgeSettingValue.Integer(5));
                    Assert.That(service.SnapshotReads - before, Is.EqualTo(1));
                    Assert.That(containers[0].Q<IntegerField>("value"), Is.SameAs(control));
                    Assert.That(control.value, Is.EqualTo(5));
                    Assert.That(containers[31].Q<IntegerField>("value").value, Is.EqualTo(1));
                    before = service.SnapshotReads;
                    list.bindItem(containers[0], 31);
                    Assert.That(containers[0].Q<IntegerField>("value").value, Is.EqualTo(1));
                    list.bindItem(containers[0], 0);
                    control = containers[0].Q<IntegerField>("value");
                    Assert.That(control.value, Is.EqualTo(5));
                    Assert.That(service.SnapshotReads - before, Is.Zero, "Recycled rows use the current draft from the screen.");
                    before = service.SnapshotReads;
                    service.Cancel();
                    Assert.That(service.SnapshotReads - before, Is.EqualTo(1));
                    Assert.That(control.value, Is.EqualTo(1));
                    Assert.That(service.Submissions, Is.EqualTo(1));
                }
                finally
                {
                    for (int index = 0; index < containers.Length; index++)
                        if (containers[index] != null) list.unbindItem(containers[index], index);
                }
            }
            Assert.That(service.Observers, Is.Zero);
        }

        /// <summary>Preserves phrase matching across fields and observes replacement metadata for the same setting ID.</summary>
        [Test]
        public void GeneratedSearchUsesReplacementDefinitionText()
        {
            var service = new Service();
            var root = new VisualElement();
            using var navigator = new ScreenNavigator(root);
            using var screen = new UiSettingsScreen(navigator, service);
            Assert.That(screen.Open(), Is.True);
            var list = root.Q<ListView>();
            var search = typeof(UiSettingsScreen).GetField("_search", BindingFlags.Instance | BindingFlags.NonPublic);
            var refresh = (Action<bool>)typeof(UiSettingsScreen).GetMethod("RefreshRows", BindingFlags.Instance | BindingFlags.NonPublic)
                .CreateDelegate(typeof(Action<bool>), screen);

            search.SetValue(screen, "SETTING gAmE tYpEd");
            refresh(true);
            Assert.That(list.itemsSource.Count, Is.EqualTo(1), "A phrase may include three authored fields.");
            service.ReplacePrimaryDefinition(new ForgeSettingDescriptor("game.test", "game.owner", "Camera mode",
                "Select follow style", ForgeSettingValue.Integer(1), "Display", searchTerms: "visibility"));
            Assert.That(list.itemsSource.Count, Is.Zero, "A replacement definition must not retain the old search text.");
            search.SetValue(screen, "sTyLe ViSiBiLiTy");
            refresh(true);
            Assert.That(list.itemsSource.Count, Is.EqualTo(1), "Search terms remain part of phrase matching.");
            search.SetValue(screen, "");
            refresh(true);
            Assert.That(list.itemsSource.Count, Is.EqualTo(1));
            Assert.That(service.Submissions, Is.Zero);
        }

        /// <summary>Two independently placed rows share a draft, while hydration and cancellation never submit another edit.</summary>
        [Test] public void TwoViewsHydrateSilentlyAndShareOneDraft()
        {
            var service = new Service();
            var window = ScriptableObject.CreateInstance<SettingsBindingTestWindow>(); window.Show();
            try
            {
            using (var first = new UiSettingsBinding(service, "game.test"))
            using (var second = new UiSettingsBinding(service, "game.test"))
            {
                window.rootVisualElement.Add(first.Root); window.rootVisualElement.Add(second.Root);
                Assert.That(service.Submissions, Is.Zero); first.Root.Q<IntegerField>("value").value = 5;
                Assert.That(service.Submissions, Is.EqualTo(1)); Assert.That(second.Root.Q<IntegerField>("value").value, Is.EqualTo(5));
                service.Cancel(); Assert.That(first.Root.Q<IntegerField>("value").value, Is.EqualTo(1)); Assert.That(service.Submissions, Is.EqualTo(1));
            }
            Assert.That(service.Observers, Is.Zero);
            }
            finally { window.Close(); }
        }
        /// <summary>The native file-dialog payload has a blittable Windows layout that Mono can inspect without a marshalling crash.</summary>
        [Test] public void NativeFileDialogStructureHasCorrectWindowsSize()
        {
#if UNITY_EDITOR_WIN
            var native = typeof(UiSettingsPresetFiles).GetNestedType("OpenFileName", BindingFlags.NonPublic);
            Assert.That(Marshal.SizeOf(native), Is.EqualTo(IntPtr.Size == 8 ? 152 : 88));
#endif
        }
        /// <summary>Closing a display popup returns conservative cancellation and releases its registration.</summary>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [Test] public async Task DisplayDismissalNeverMeansKeep()
        {
            var window = ScriptableObject.CreateInstance<SettingsBindingTestWindow>(); window.Show();
            try
            {
            var service = new Service(); using (var navigator = new ScreenNavigator(window.rootVisualElement))
            using (var presenter = new UiSettingsPresenter(navigator, service))
            {
                var request = new ForgeSettingsRequest(FORGE_SETTINGS_REQUEST.DISPLAY_CONFIRMATION, 1, "Keep this display?", deadline: 15);
                var answer = presenter.PresentAsync(request, CancellationToken.None); Assert.That(navigator.CurrentId, Does.StartWith("settings-request-"));
                navigator.Close(); Assert.That(await answer, Is.EqualTo(FORGE_SETTINGS_CHOICE.CANCEL)); Assert.That(navigator.CurrentId, Is.Null);
            }
            Assert.That(service.PresenterCount, Is.Zero);
            }
            finally { window.Close(); }
        }
        /// <summary>A detached UI tree cannot authorize a real display change or consume a presentation request.</summary>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [Test] public async Task DetachedPresenterIsNotReady()
        {
            using (var navigator = new ScreenNavigator(new VisualElement()))
            using (var presenter = new UiSettingsPresenter(navigator, new Service()))
            {
                Assert.That(presenter.Ready, Is.False);
                Assert.That(await presenter.PresentAsync(new ForgeSettingsRequest(FORGE_SETTINGS_REQUEST.DISPLAY_CONFIRMATION, 1, "Detached"), CancellationToken.None), Is.EqualTo(FORGE_SETTINGS_CHOICE.CANCEL));
                Assert.That(navigator.PopupCount, Is.Zero);
            }
        }
        /// <summary>A dirty-exit hook intercepts Back without closing an explicitly protected settings screen.</summary>
        [Test] public void DismissRequestPreservesCallerUntilDecision()
        {
            using (var navigator = new ScreenNavigator(new VisualElement()))
            {
                int requested = 0;
                navigator.Register(new ScreenDefinition("caller", () => new VisualElement()));
                navigator.Register(new ScreenDefinition("settings", () => new VisualElement(), dismissible: false) { RequestDismiss = () => requested++ });
                navigator.Open("caller"); navigator.OpenPopup("settings");
                navigator.Back(); Assert.That(requested, Is.EqualTo(1)); Assert.That(navigator.CurrentId, Is.EqualTo("settings"));
                navigator.Close(); Assert.That(navigator.CurrentId, Is.EqualTo("caller"));
            }
        }
        /// <summary>Models optional Settings definitions with a controllable pending value and recorded submissions.</summary>
        private sealed class Service : IForgeSettingsService
        {
            private readonly ForgeSettingDescriptor _definition = new ForgeSettingDescriptor("game.test", "game.owner", "Test setting", "Typed value used by two views", ForgeSettingValue.Integer(1), "Game", minimum: 0, maximum: 10);
            private readonly ForgeSettingDescriptor[] _definitions;
            private ForgeSettingValue _pending;
            private string _pendingId;
            private Action _changed;
            internal int Submissions, Observers, PresenterCount, SnapshotReads;
            internal bool Visible = true, Available = true;

            /// <summary>Creates the primary editable definition and optional extra generated rows.</summary>
            /// <param name="definitionCount">Total settings in the fixture snapshot.</param>
            internal Service(int definitionCount = 1)
            {
                _definitions = new ForgeSettingDescriptor[definitionCount];
                _definitions[0] = _definition;
                for (int index = 1; index < definitionCount; index++)
                    _definitions[index] = new ForgeSettingDescriptor("game.extra-" + index, "game.owner", "Additional setting " + index,
                        "Extra generated row", ForgeSettingValue.Integer(1), "Game", order: index, minimum: 0, maximum: 10);
            }
            /// <summary>Publishes the current fixture state to connected UI observers.</summary>
            internal void Publish() => _changed?.Invoke();
            /// <summary>Replaces one immutable definition while retaining the fixture's setting identity.</summary>
            /// <param name="definition">The new descriptor supplied by the Settings fixture.</param>
            internal void ReplacePrimaryDefinition(ForgeSettingDescriptor definition)
            {
                _definitions[0] = definition;
                Publish();
            }
            public bool IsBusy => false;
            public bool HasPending => _pending != null;
            public long Revision => 1;
            public double Now => 0;
            public event Action Changed { add { _changed += value; Observers++; } remove { _changed -= value; Observers--; } }
            public IReadOnlyList<ForgeSettingsRequest> Requests => Array.Empty<ForgeSettingsRequest>();
            /// <summary>Reads the available fixture setting and its current pending value.</summary>
            /// <returns>The test snapshot, empty while the definition is hidden.</returns>
            public IReadOnlyList<ForgeSettingState> Snapshot()
            {
                SnapshotReads++;
                if (!Visible) return Array.Empty<ForgeSettingState>();
                var result = new ForgeSettingState[_definitions.Length];
                for (int index = 0; index < result.Length; index++)
                {
                    var definition = _definitions[index];
                    var pending = definition.Id == _pendingId ? _pending : null;
                    result[index] = new ForgeSettingState(definition, definition.Default, definition.Default, pending, definition.Default,
                        true, false, true, Available, false, "", 1);
                }
                return result;
            }
            /// <summary>Stages the supplied fixture value and notifies connected controls.</summary>
            /// <param name="id">The stable identity of the screen, setting or selected authored control.</param>
            /// <param name="value">The typed value staged by the fixture.</param>
            /// <returns>An empty error result for the fixture&#x27;s accepted submission.</returns>
            public string Stage(string id, ForgeSettingValue value) { Submissions++; _pendingId = id; _pending = value; _changed?.Invoke(); return null; }
            /// <summary>Stages the authored default through the same fixture submission route.</summary>
            /// <param name="id">The stable identity of the screen, setting or selected authored control.</param>
            /// <returns>An empty error result for the reset.</returns>
            public string Reset(string id) => Stage(id, _definition.Default);
            /// <summary>Discards the fixture draft and notifies connected controls.</summary>
            public void Cancel() { _pending = null; _changed?.Invoke(); }
            /// <summary>Reports the absence of conflicts in the fixture.</summary>
            /// <returns>An empty list of cross-setting conflicts.</returns>
            public IReadOnlyList<ForgeSettingsConflict> Validate() => Array.Empty<ForgeSettingsConflict>();
            /// <summary>Supplies a successful Apply result without persistent or gameplay effects.</summary>
            /// <param name="cancellation">The cancellation token supplied through the Settings contract.</param>
            /// <returns>A completed task with the fixture result.</returns>
            public Task<ForgeSettingsResult> ApplyAsync(CancellationToken cancellation = default) => Task.FromResult(new ForgeSettingsResult(Guid.NewGuid(), new Dictionary<string, string>(), Array.Empty<ForgeSettingsConflict>(), true));
            /// <summary>Supplies a successful retry result without writing settings files.</summary>
            /// <param name="cancellation">The cancellation token supplied through the Settings contract.</param>
            /// <returns>A completed task with a successful result.</returns>
            public Task<bool> RetrySaveAsync(CancellationToken cancellation = default) => Task.FromResult(true);
            /// <summary>Accepts acknowledgement without changing the fixture&#x27;s empty request queue.</summary>
            /// <param name="id">The request identity acknowledged by the optional presenter.</param>
            public void DismissRequest(Guid id) { }
            /// <summary>Counts one presenter for the fixture&#x27;s ownership assertions.</summary>
            /// <param name="presenter">The presenter whose attachment is being counted by the fixture.</param>
            /// <returns>A disposable token for the registered presenter.</returns>
            public IDisposable AttachPresenter(IForgeSettingsPresenter presenter) { PresenterCount++; return new Release(() => PresenterCount--); }
        }
        /// <summary>Owns one release callback for each attached test presenter.</summary>
        private sealed class Release : IDisposable
        {
            private Action _action;
            /// <summary>Retains the callback that unregisters this presenter.</summary>
            /// <param name="action">The callback executed by this control or ownership token.</param>
            internal Release(Action action) { _action = action; }
            /// <summary>Invokes and clears the release callback on first disposal.</summary>
            public void Dispose() { var action = _action; _action = null; action?.Invoke(); }
        }
    }
    /// <summary>Owned temporary panel for real UI Toolkit field events in EditMode tests.</summary>
    public sealed class SettingsBindingTestWindow : EditorWindow { }
}
