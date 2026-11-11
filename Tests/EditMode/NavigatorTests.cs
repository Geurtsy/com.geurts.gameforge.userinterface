// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using NUnit.Framework;
using Geurts.GameForge.God;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine.UIElements;

namespace Geurts.GameForge.UserInterface.Tests
{
    /// <summary>Exercises Navigator behavior with isolated inputs and owned fixture cleanup.</summary>
    public sealed class NavigatorTests
    {
        private VisualElement _container;
        private ScreenNavigator _navigator;

        /// <summary>Creates isolated fixture inputs and captures state needed for restoration after this test.</summary>
        [SetUp]
        public void SetUp()
        {
            _container = new VisualElement();
            _navigator = new ScreenNavigator(_container, 3);
        }

        /// <summary>Restores retained fixture state and removes only resources created by this test.</summary>
        [TearDown]
        public void TearDown() { _navigator.Dispose(); }

        /// <summary>Asserts native Tree Release Still Releases Every Consumer Binding Exactly Once using isolated fixture state.</summary>
        [Test]
        public void NativeTreeReleaseStillReleasesEveryConsumerBindingExactlyOnce()
        {
            var released = new List<string>();
            _navigator.Register(new ScreenDefinition("main", () => new VisualElement(),
                release: view => { Assert.That(view.resourcesReleased, Is.True); released.Add("main"); }));
            _navigator.Register(new ScreenDefinition("popup", () => new VisualElement(),
                release: view => { Assert.That(view.resourcesReleased, Is.True); released.Add("popup"); }));
            _navigator.Open("main");
            _navigator.OpenPopup("popup");
            _container.Clear(VisualElementClearOptions.RecursiveReleaseResources);
            Assert.DoesNotThrow(() => _navigator.Dispose());
            _navigator.Dispose();
            Assert.That(released, Is.EqualTo(new[] { "popup", "main" }));
            Assert.That(_navigator.ScreenCount + _navigator.PopupCount, Is.Zero);
        }

        /// <summary>Asserts screens Preserve History And Popup Keeps Underlying View Visible using isolated fixture state.</summary>
        [Test]
        public void ScreensPreserveHistoryAndPopupKeepsUnderlyingViewVisible()
        {
            _navigator.Register(new ScreenDefinition("main", () => new VisualElement()));
            _navigator.Register(new ScreenDefinition("details", () => new VisualElement()));
            _navigator.Register(new ScreenDefinition("confirm", () => new VisualElement()));
            Assert.That(_navigator.Open("main"), Is.True);
            VisualElement main = _navigator.CurrentView;
            Assert.That(_navigator.Open("details"), Is.True);
            VisualElement details = _navigator.CurrentView;
            Assert.That(main.parent.style.display.value, Is.EqualTo(DisplayStyle.None));
            Assert.That(_navigator.OpenPopup("confirm"), Is.True);
            Assert.That(details.parent.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(details.enabledInHierarchy, Is.False);
            Assert.That(_navigator.Open("main"), Is.False);
            Assert.That(_navigator.Back(), Is.True);
            Assert.That(_navigator.CurrentView, Is.SameAs(details));
            Assert.That(details.enabledInHierarchy, Is.True);
            Assert.That(_navigator.Back(), Is.True);
            Assert.That(_navigator.CurrentView, Is.SameAs(main));
            Assert.That(main.parent.style.display.value, Is.EqualTo(DisplayStyle.Flex));
        }

        /// <summary>Asserts nondismissible Popup Blocks Back But Programmatic Close Works using isolated fixture state.</summary>
        [Test]
        public void NondismissiblePopupBlocksBackButProgrammaticCloseWorks()
        {
            _navigator.Register(new ScreenDefinition("main", () => new VisualElement(), dismissible: false));
            _navigator.Register(new ScreenDefinition("locked", () => new VisualElement(), dismissible: false));
            _navigator.Open("main");
            _navigator.OpenPopup("locked");
            Assert.That(_navigator.Back(), Is.False);
            Assert.That(_navigator.CurrentId, Is.EqualTo("locked"));
            Assert.That(_navigator.Close(), Is.True);
            Assert.That(_navigator.CurrentId, Is.EqualTo("main"));
            Assert.That(_navigator.Back(), Is.False);
            Assert.That(_navigator.Close(), Is.True);
            Assert.That(_navigator.CurrentId, Is.Null);
            Assert.That(_navigator.Close(), Is.False);
        }

        /// <summary>Asserts depth And Unknown Identity Do Not Invoke Factory Or Change State using isolated fixture state.</summary>
        [Test]
        public void DepthAndUnknownIdentityDoNotInvokeFactoryOrChangeState()
        {
            int creations = 0;
            _navigator.Register(new ScreenDefinition("view", () => { creations++; return new VisualElement(); }));
            _navigator.Open("view");
            _navigator.OpenPopup("view");
            _navigator.OpenPopup("view");
            Assert.That(_navigator.OpenPopup("view"), Is.False);
            Assert.That(_navigator.OpenPopup("unknown"), Is.False);
            Assert.That(_navigator.Open(null), Is.False);
            Assert.That(creations, Is.EqualTo(3));
            Assert.That(_navigator.ScreenCount, Is.EqualTo(1));
            Assert.That(_navigator.PopupCount, Is.EqualTo(2));
        }

        /// <summary>Asserts factory Failure And Invalid Trees Leave Current View Intact using isolated fixture state.</summary>
        [Test]
        public void FactoryFailureAndInvalidTreesLeaveCurrentViewIntact()
        {
            _navigator.Register(new ScreenDefinition("main", () => new VisualElement()));
            _navigator.Register(new ScreenDefinition("null", () => null));
            _navigator.Register(new ScreenDefinition("throw", () => throw new InvalidOperationException("factory")));
            var external = new VisualElement();
            var externalChild = new VisualElement();
            external.Add(externalChild);
            _navigator.Register(new ScreenDefinition("attached", () => externalChild));
            _navigator.Register(new ScreenDefinition("ancestor", () => _container));
            _navigator.Open("main");
            VisualElement main = _navigator.CurrentView;
            foreach (string id in new[] { "null", "throw", "attached", "ancestor" })
            {
                Assert.Throws<InvalidOperationException>(() => _navigator.Open(id));
                Assert.That(_navigator.CurrentView, Is.SameAs(main));
                Assert.That(main.enabledInHierarchy, Is.True);
                Assert.That(_navigator.ScreenCount, Is.EqualTo(1));
            }
            Assert.That(externalChild.parent, Is.SameAs(external));
        }

        /// <summary>Asserts reentrant Factory Is Rejected Before Any Stack Change using isolated fixture state.</summary>
        [Test]
        public void ReentrantFactoryIsRejectedBeforeAnyStackChange()
        {
            _navigator.Register(new ScreenDefinition("main", () => new VisualElement()));
            _navigator.Register(new ScreenDefinition("recursive", () => { _navigator.Clear(); return new VisualElement(); }));
            _navigator.Open("main");
            Assert.Throws<InvalidOperationException>(() => _navigator.Open("recursive"));
            Assert.That(_navigator.CurrentId, Is.EqualTo("main"));
            Assert.That(_navigator.ScreenCount, Is.EqualTo(1));
        }

        /// <summary>Asserts changed Failure Leaves Committed State And Does Not Skip Other Subscribers using isolated fixture state.</summary>
        [Test]
        public void ChangedFailureLeavesCommittedStateAndDoesNotSkipOtherSubscribers()
        {
            int notifications = 0;
            _navigator.Register(new ScreenDefinition("main", () => new VisualElement()));
            Action reenter = () => _navigator.Close();
            _navigator.Changed += reenter;
            _navigator.Changed += () => notifications++;
            AggregateException failure = Assert.Throws<AggregateException>(() => _navigator.Open("main"));
            Assert.That(failure.InnerExceptions[0], Is.TypeOf<InvalidOperationException>());
            Assert.That(_navigator.CurrentId, Is.EqualTo("main"));
            Assert.That(notifications, Is.EqualTo(1));
            _navigator.Changed -= reenter;
            Assert.That(_navigator.Close(), Is.True);
        }

        /// <summary>Asserts clear Releases Every View Once Even When One Release Throws using isolated fixture state.</summary>
        [Test]
        public void ClearReleasesEveryViewOnceEvenWhenOneReleaseThrows()
        {
            var released = new List<VisualElement>();
            _navigator.Register(new ScreenDefinition("view", () => new VisualElement(), release: root =>
            {
                released.Add(root);
                if (released.Count == 1) throw new InvalidOperationException("release");
            }));
            _navigator.Open("view");
            _navigator.Open("view");
            _navigator.OpenPopup("view");
            Assert.Throws<AggregateException>(() => _navigator.Clear());
            Assert.That(released.Count, Is.EqualTo(3));
            Assert.That(new HashSet<VisualElement>(released).Count, Is.EqualTo(3));
            Assert.That(_navigator.CurrentView, Is.Null);
            Assert.That(_navigator.ScreenCount + _navigator.PopupCount, Is.Zero);
            _navigator.Dispose();
            Assert.That(released.Count, Is.EqualTo(3));
        }

        /// <summary>Asserts close Releases Bindings Before Next Opening using isolated fixture state.</summary>
        [Test]
        public void CloseReleasesBindingsBeforeNextOpening()
        {
            int releases = 0;
            _navigator.Register(new ScreenDefinition("view", () => new VisualElement(), release: root => releases++));
            _navigator.Open("view");
            _navigator.Close();
            _navigator.Open("view");
            Assert.That(releases, Is.EqualTo(1));
            _navigator.Dispose();
            Assert.That(releases, Is.EqualTo(2));
        }

        /// <summary>Asserts dispose From Changed Stops Later Callbacks And Removes Only Owned Tree using isolated fixture state.</summary>
        [Test]
        public void DisposeFromChangedStopsLaterCallbacksAndRemovesOnlyOwnedTree()
        {
            var unrelated = new Label("Preserve me");
            _container.Add(unrelated);
            int releases = 0;
            int laterCallbacks = 0;
            _navigator.Register(new ScreenDefinition("view", () => new VisualElement(), release: root => releases++));
            _navigator.Changed += _navigator.Dispose;
            _navigator.Changed += () => laterCallbacks++;
            _navigator.Open("view");
            Assert.That(_navigator.IsDisposed, Is.True);
            Assert.That(releases, Is.EqualTo(1));
            Assert.That(laterCallbacks, Is.Zero);
            Assert.That(_container.childCount, Is.EqualTo(1));
            Assert.That(_container[0], Is.SameAs(unrelated));
            Assert.Throws<ObjectDisposedException>(() => _navigator.Open("view"));
            _navigator.Dispose();
        }

        /// <summary>Asserts dispose Still Removes Owned Tree When Release Fails using isolated fixture state.</summary>
        [Test]
        public void DisposeStillRemovesOwnedTreeWhenReleaseFails()
        {
            _navigator.Register(new ScreenDefinition("view", () => new VisualElement(), release: root => throw new InvalidOperationException("release")));
            _navigator.Open("view");
            Assert.Throws<AggregateException>(() => _navigator.Dispose());
            Assert.That(_navigator.IsDisposed, Is.True);
            Assert.That(_container.childCount, Is.Zero);
            _navigator.Dispose();
        }

        /// <summary>Asserts registration Requires Unused Unique Identity And Clear Retains Definitions using isolated fixture state.</summary>
        [Test]
        public void RegistrationRequiresUnusedUniqueIdentityAndClearRetainsDefinitions()
        {
            var definition = new ScreenDefinition("view", () => new VisualElement());
            _navigator.Register(definition);
            Assert.Throws<ArgumentException>(() => _navigator.Register(definition));
            _navigator.Open("view");
            Assert.Throws<InvalidOperationException>(() => _navigator.Unregister("view"));
            _navigator.Clear();
            Assert.That(_navigator.Open("view"), Is.True);
            _navigator.Clear();
            Assert.That(_navigator.Unregister("view"), Is.True);
            Assert.That(_navigator.Unregister("view"), Is.False);
            Assert.That(_navigator.Open("view"), Is.False);
        }

        /// <summary>Asserts binding Errors Name Missing Controls Without Changing Tree using isolated fixture state.</summary>
        [Test]
        public void BindingErrorsNameMissingControlsWithoutChangingTree()
        {
            var button = new Button { name = "action" };
            _container.Add(button);
            Assert.Throws<ArgumentException>(() => UiControls.BindButton(_container, "missing", () => { }));
            Assert.Throws<ArgumentException>(() => UiControls.BindToggle(_container, "action", value => { }));
            Assert.Throws<ArgumentNullException>(() => UiControls.BindButton(_container, "action", null));
            Assert.That(button.parent, Is.SameAs(_container));
        }

        /// <summary>Asserts replace Failure Preserves Screen History Popup And Bindings using isolated fixture state.</summary>
        [Test]
        public void ReplaceFailurePreservesScreenHistoryPopupAndBindings()
        {
            int releases = 0;
            _navigator.Register(new ScreenDefinition("view", () => new VisualElement(), release: root => releases++));
            _navigator.Register(new ScreenDefinition("broken", () => throw new InvalidOperationException("factory")));
            _navigator.Open("view");
            VisualElement main = _navigator.CurrentView;
            _navigator.OpenPopup("view");
            VisualElement popup = _navigator.CurrentView;
            Assert.That(_navigator.Replace("missing"), Is.False);
            Assert.Throws<InvalidOperationException>(() => _navigator.Replace("broken"));
            Assert.That(_navigator.ScreenCount, Is.EqualTo(1));
            Assert.That(_navigator.PopupCount, Is.EqualTo(1));
            Assert.That(_navigator.CurrentView, Is.SameAs(popup));
            Assert.That(main.enabledInHierarchy, Is.False);
            Assert.That(popup.enabledInHierarchy, Is.True);
            Assert.That(releases, Is.Zero);
        }

        /// <summary>Asserts replace At Depth Limit Commits New View And Releases Retired Views Once using isolated fixture state.</summary>
        [Test]
        public void ReplaceAtDepthLimitCommitsNewViewAndReleasesRetiredViewsOnce()
        {
            var releases = new List<VisualElement>();
            _navigator.Register(new ScreenDefinition("view", () => new VisualElement(), release: root => releases.Add(root)));
            _navigator.Register(new ScreenDefinition("replacement", () => new VisualElement()));
            _navigator.Open("view");
            VisualElement first = _navigator.CurrentView;
            _navigator.Open("view");
            VisualElement second = _navigator.CurrentView;
            _navigator.OpenPopup("view");
            VisualElement popup = _navigator.CurrentView;
            Assert.That(_navigator.Replace("replacement"), Is.True);
            Assert.That(_navigator.CurrentId, Is.EqualTo("replacement"));
            Assert.That(_navigator.ScreenCount, Is.EqualTo(1));
            Assert.That(_navigator.PopupCount, Is.Zero);
            CollectionAssert.AreEqual(new[] { popup, second, first }, releases);
            _navigator.Dispose();
            Assert.That(releases.Count, Is.EqualTo(3));
        }

        /// <summary>Asserts replace Release Failure Keeps New View Usable And Cleans Other Views using isolated fixture state.</summary>
        [Test]
        public void ReplaceReleaseFailureKeepsNewViewUsableAndCleansOtherViews()
        {
            int releases = 0;
            _navigator.Register(new ScreenDefinition("old", () => new VisualElement(), release: root =>
            {
                releases++;
                if (releases == 1) throw new InvalidOperationException("release");
            }));
            _navigator.Register(new ScreenDefinition("new", () => new VisualElement()));
            _navigator.Open("old");
            _navigator.OpenPopup("old");
            Assert.Throws<AggregateException>(() => _navigator.Replace("new"));
            Assert.That(releases, Is.EqualTo(2));
            Assert.That(_navigator.CurrentId, Is.EqualTo("new"));
            Assert.That(_navigator.CurrentView.enabledInHierarchy, Is.True);
            Assert.That(_navigator.Back(), Is.True);
            Assert.That(_navigator.CurrentId, Is.Null);
        }

        /// <summary>A second collision opens in front while the exact first editor and its shared draft survive.</summary>
        [Test] public void BindingConflictsStackAndReturnToTheOriginalEditor()
        {
            var service = new BindingConflictService();
            _navigator.Register(new ScreenDefinition("settings", () => new VisualElement())); _navigator.Open("settings");
            using (var presenter = new UiSettingsPresenter(_navigator, service))
            {
                service.Stage("game.inventory", service.Binding("game.inventory", "<Keyboard>/tab"));
                Assert.That(_navigator.PopupCount, Is.EqualTo(1)); var original = _navigator.CurrentView;
                var labels = original.Query<Label>().ToList().Select(label => label.text).ToArray();
                Assert.That(labels, Does.Contain("Inventory")); Assert.That(labels, Does.Contain("Map"));
                Assert.That(original.Query<Button>("change_binding").ToList().Count, Is.EqualTo(2));
                Assert.That(original.Query<Button>("remove_binding").ToList().Count, Is.EqualTo(2));
                service.Stage("game.map", service.Binding("game.map", "<Keyboard>/q"));
                Assert.That(_navigator.PopupCount, Is.EqualTo(2)); Assert.That(_navigator.CurrentView, Is.Not.SameAs(original));
                service.Stage("game.quest", service.Binding("game.quest", "<Keyboard>/j"));
                Assert.That(_navigator.CurrentView.Q<Button>("conflict_continue").enabledSelf, Is.True);
                _navigator.Close(); Assert.That(_navigator.CurrentView, Is.SameAs(original));
                Assert.That(original.Q<Button>("conflict_continue").enabledSelf, Is.True);
                Assert.That(service.Values["game.inventory"].Text, Does.Contain(Convert.ToBase64String(Encoding.UTF8.GetBytes("<Keyboard>/tab"))));
                _navigator.Register(new ScreenDefinition("another_owner", () => new VisualElement())); _navigator.OpenPopup("another_owner");
            }
            Assert.That(_navigator.CurrentId, Is.EqualTo("another_owner")); Assert.That(_navigator.PopupCount, Is.EqualTo(1));
            Assert.That(service.Observers, Is.Zero);
        }

        /// <summary>Alternate rows render every selected control and offer per-binding removal without submitting hydration edits.</summary>
        [Test] public void AlternateBindingRowsHaveNoPresetSlotLimit()
        {
            var service = new BindingConflictService(); var action = Guid.NewGuid();
            service.Definitions.Clear(); service.Values.Clear();
            string payload = action + "|" + string.Join(";", new[] { "i", "tab", "q", "1" }.Select(key => Guid.NewGuid() + "," + Convert.ToBase64String(Encoding.UTF8.GetBytes("<Keyboard>/" + key))));
            var value = ForgeSettingValue.Structured("InputBindingList", payload);
            service.Definitions.Add("game.inventory", new ForgeSettingDescriptor("game.inventory", "game.controls", "Inventory", "Alternate controls", value));
            service.Values.Add("game.inventory", value);
            using (var binding = new UiSettingsBinding(service, "game.inventory"))
            {
                Assert.That(binding.Root.Q<Button>("add_binding"), Is.Not.Null);
                Assert.That(binding.Root.Query<Button>("remove_binding").ToList().Count, Is.EqualTo(4));
                Assert.That(service.HasPending, Is.False);
            }
            Assert.That(service.Observers, Is.Zero);
        }

        /// <summary>Deterministic neutral-service fixture for collision-layer and input-list presentation checks.</summary>
        private sealed class BindingConflictService : IForgeSettingsService, IForgeSettingsCapture
        {
            internal readonly Dictionary<string, ForgeSettingDescriptor> Definitions = new Dictionary<string, ForgeSettingDescriptor>();
            internal readonly Dictionary<string, ForgeSettingValue> Values = new Dictionary<string, ForgeSettingValue>();
            private Action _changed;
            internal int Observers;
            public bool IsBusy => false;
            public bool HasPending { get; private set; }
            public long Revision => 1;
            public double Now => 0;
            public IReadOnlyList<ForgeSettingsRequest> Requests => Array.Empty<ForgeSettingsRequest>();
            public event Action Changed { add { _changed += value; Observers++; } remove { _changed -= value; Observers--; } }
            /// <summary>Creates three independently editable controls that initially do not conflict.</summary>
            internal BindingConflictService()
            {
                foreach (var pair in new[] { ("inventory", "Inventory", "i"), ("map", "Map", "tab"), ("quest", "Quest", "q") })
                {
                    string identity = "game." + pair.Item1;
                    var value = ForgeSettingValue.Structured("InputBinding", Guid.NewGuid() + "|" + Guid.NewGuid() + "|" + Convert.ToBase64String(Encoding.UTF8.GetBytes("<Keyboard>/" + pair.Item3)) + "||");
                    Definitions.Add(identity, new ForgeSettingDescriptor(identity, "game.controls", pair.Item2, "Edit this control", value)); Values.Add(identity, value);
                }
            }
            /// <summary>Constructs a replacement path while preserving the selected binding's published identities.</summary>
            internal ForgeSettingValue Binding(string identity, string path)
            { var fields = Values[identity].Text.Split('|'); fields[2] = Convert.ToBase64String(Encoding.UTF8.GetBytes(path)); return ForgeSettingValue.Structured("InputBinding", string.Join("|", fields)); }
            /// <summary>Returns the shared draft alongside the unchanged current defaults.</summary>
            public IReadOnlyList<ForgeSettingState> Snapshot() => Definitions.Select(pair => new ForgeSettingState(pair.Value, pair.Value.Default, pair.Value.Default, HasPending ? Values[pair.Key] : null, pair.Value.Default, true, false, true, true, false, "", 1)).ToArray();
            /// <summary>Publishes a draft edit to every menu and dialog observer.</summary>
            public string Stage(string identity, ForgeSettingValue value) { Values[identity] = value; HasPending = true; _changed?.Invoke(); return null; }
            /// <summary>Stages the authored default for one control.</summary>
            public string Reset(string identity) => Stage(identity, Definitions[identity].Default);
            /// <summary>Discards the draft and notifies all retained dialogs.</summary>
            public void Cancel() { foreach (var pair in Definitions) Values[pair.Key] = pair.Value.Default; HasPending = false; _changed?.Invoke(); }
            /// <summary>Reports each duplicate path as an editable pair.</summary>
            public IReadOnlyList<ForgeSettingsConflict> Validate()
            {
                var result = new List<ForgeSettingsConflict>(); var entries = Values.ToArray();
                for (int first = 0; first < entries.Length; first++)
                    for (int second = first + 1; second < entries.Length; second++)
                        if (entries[first].Value.Text.Split('|')[2] == entries[second].Value.Text.Split('|')[2])
                            result.Add(new ForgeSettingsConflict(new[] { entries[first].Key, entries[second].Key }, "These controls overlap."));
                return result.AsReadOnly();
            }
            /// <summary>Provides a neutral completed result without applying real game effects.</summary>
            public Task<ForgeSettingsResult> ApplyAsync(CancellationToken cancellation = default) => Task.FromResult(new ForgeSettingsResult(Guid.NewGuid(), new Dictionary<string, string>(), Validate(), false));
            /// <summary>Does not write files in this fixture.</summary>
            public Task<bool> RetrySaveAsync(CancellationToken cancellation = default) => Task.FromResult(false);
            /// <summary>Retains no persistent notice queue.</summary>
            public void DismissRequest(Guid identity) { }
            /// <summary>Returns an inert presenter token owned by the test.</summary>
            public IDisposable AttachPresenter(IForgeSettingsPresenter presenter) => new PresenterToken();
            /// <summary>Exposes capture controls without requiring a physical device.</summary>
            public bool CanCapture(string identity) => true;
            /// <summary>Returns a cancelled capture without submitting another edit.</summary>
            public Task<string> CaptureAsync(string identity, CancellationToken cancellation = default) => Task.FromResult("Cancelled");
            /// <summary>Inert fixture attachment with no external resources.</summary>
            private sealed class PresenterToken : IDisposable
            {
                /// <summary>Releases the inert attachment.</summary>
                public void Dispose() { }
            }
        }
    }
}
