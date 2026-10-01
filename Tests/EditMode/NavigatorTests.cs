// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine.UIElements;

namespace Geurts.GameForge.UserInterface.Tests
{
    public sealed class NavigatorTests
    {
        private VisualElement _container;
        private ScreenNavigator _navigator;

        [SetUp]
        public void SetUp()
        {
            _container = new VisualElement();
            _navigator = new ScreenNavigator(_container, 3);
        }

        [TearDown]
        public void TearDown() { _navigator.Dispose(); }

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
    }
}
