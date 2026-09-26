// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Geurts.GameForge.UserInterface.Tests
{
    public sealed class HostRefreshPlayModeTests
    {
        private GameObject _owner;
        private PanelSettings _panel;
        private UserInterfaceHost _host;
        private UserInterfaceService _service;
        private UiTheme _theme;
        private MenuAsset _menu;
        private ScreenAsset _main, _details, _pause;
        private UiAction _opened, _closed, _replacementClosed;
        private int _openCalls, _closeCalls, _replacementCloseCalls;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _openCalls = _closeCalls = _replacementCloseCalls = 0;
            _theme = ScriptableObject.CreateInstance<UiTheme>();
            _main = NewScreen("main"); _details = NewScreen("details"); _pause = NewScreen("pause");
            _opened = ScriptableObject.CreateInstance<UiAction>();
            _closed = ScriptableObject.CreateInstance<UiAction>();
            _replacementClosed = ScriptableObject.CreateInstance<UiAction>();
            _opened.Invoked += () => _openCalls++;
            _closed.Invoked += () => _closeCalls++;
            _replacementClosed.Invoked += () => _replacementCloseCalls++;
            _menu = ScriptableObject.CreateInstance<MenuAsset>();
            _menu.Configure(_theme, new[] { _main, _details, _pause }, "main");
            _menu.ConfigurePauseActions(_opened, _closed);
            _panel = ScriptableObject.CreateInstance<PanelSettings>();
            _owner = new GameObject("UI Foundations host refresh tests");
            _owner.AddComponent<UIDocument>().panelSettings = _panel;
            _host = _owner.AddComponent<UserInterfaceHost>();
            _host.enabled = false;
            _host.Configure(_menu);
            yield return null;
            // Isolate the host from the project's God registry while exercising its actual view/rebuild lifecycle.
            _service = (UserInterfaceService)Activator.CreateInstance(typeof(UserInterfaceService),
                BindingFlags.Instance | BindingFlags.NonPublic, null, new object[] { new UserInterfacePreferences() }, null);
            CallHost("Attach", _service, null);
            Assert.That(_host.Navigator, Is.Not.Null, _host.Status);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_host) CallHost("Release");
            _service?.Dispose();
            foreach (UnityEngine.Object asset in new UnityEngine.Object[] { _owner, _panel, _theme, _menu, _main, _details, _pause, _opened, _closed, _replacementClosed })
                if (asset) UnityEngine.Object.Destroy(asset);
            yield return null;
        }

        [UnityTest]
        public IEnumerator SourceRefreshPreservesHistoryPausePopupAndEmptyNavigation()
        {
            Assert.That(_host.Open("details"), Is.True);
            Assert.That(_host.OpenPopup("pause"), Is.True);
            Assert.That(_host.OpenPopup("appearance"), Is.True);
            Assert.That(_openCalls, Is.EqualTo(1));
            var previous = _host.Navigator;
            _pause.ConfigurePresentation("Edited pause", "Preview without changing the current menu flow.");
            _pause.NotifyChanged();
            CallHost("LateUpdate");
            yield return null;
            Assert.That(previous.IsDisposed, Is.True);
            Assert.That(_host.Navigator.ScreenCount, Is.EqualTo(2));
            Assert.That(_host.Navigator.PopupCount, Is.EqualTo(2));
            Assert.That(_host.Navigator.CurrentId, Is.EqualTo("appearance"));
            Assert.That(_openCalls, Is.EqualTo(1));
            Assert.That(_closeCalls, Is.Zero);
            _host.Close();
            Assert.That(_host.Navigator.CurrentId, Is.EqualTo("pause"));
            Assert.That(_host.Navigator.CurrentView.Q<Label>("menu-title").text, Is.EqualTo("Edited pause"));
            Assert.That(_closeCalls, Is.Zero);
            _host.Close();
            Assert.That(_host.Navigator.CurrentId, Is.EqualTo("details"));
            Assert.That(_closeCalls, Is.EqualTo(1));
            _host.Back();
            Assert.That(_host.Navigator.CurrentId, Is.EqualTo("main"));
            _host.Navigator.Clear();
            _main.NotifyChanged();
            CallHost("LateUpdate");
            Assert.That(_host.Navigator.ScreenCount + _host.Navigator.PopupCount, Is.Zero);
            Assert.That(_openCalls, Is.EqualTo(1));
            Assert.That(_closeCalls, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator RemovingPausedSourceBalancesItsOriginalCloseActionOnce()
        {
            _host.Navigator.Clear();
            _host.OpenPopup("pause");
            _host.OpenPopup("appearance");
            _menu.Configure(_theme, new[] { _main }, "main");
            _menu.ConfigurePauseActions(_opened, _replacementClosed);
            _menu.NotifyChanged();
            CallHost("LateUpdate");
            yield return null;
            Assert.That(_host.Navigator.ScreenCount, Is.Zero);
            Assert.That(_host.Navigator.PopupCount, Is.EqualTo(1));
            Assert.That(_host.Navigator.CurrentId, Is.EqualTo("appearance"));
            Assert.That(_openCalls, Is.EqualTo(1));
            Assert.That(_closeCalls, Is.EqualTo(1));
            Assert.That(_replacementCloseCalls, Is.Zero);
            _host.Close();
            _service.Dispose();
            Assert.That(_host.Navigator, Is.Null);
            Assert.That(_closeCalls, Is.EqualTo(1));
            Assert.That(_replacementCloseCalls, Is.Zero);
        }

        private static ScreenAsset NewScreen(string id)
        {
            var screen = ScriptableObject.CreateInstance<ScreenAsset>();
            screen.Configure(id, null, null, null, true, Array.Empty<UiButtonBinding>());
            return screen;
        }

        private void CallHost(string method, params object[] arguments)
        {
            typeof(UserInterfaceHost).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_host, arguments);
        }
    }
}
