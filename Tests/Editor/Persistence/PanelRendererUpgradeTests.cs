// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using Geurts.GameForge.UserInterface.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Geurts.GameForge.UserInterface.Tests
{
    /// <summary>Exercises Panel Renderer Upgrade behavior with isolated inputs and owned fixture cleanup.</summary>
    public sealed class PanelRendererUpgradeTests
    {
        private GameObject _owner;
        private PanelSettings _panel;
        private MenuAsset _menu;
        private UserInterfaceHost _host;

        /// <summary>Creates isolated fixture inputs and captures state needed for restoration after this test.</summary>
        [SetUp]
        public void SetUp()
        {
            _panel = ScriptableObject.CreateInstance<PanelSettings>();
            _menu = ScriptableObject.CreateInstance<MenuAsset>();
            _owner = new GameObject("Legacy menu upgrade test");
            _owner.AddComponent<UIDocument>().panelSettings = _panel;
            _host = _owner.AddComponent<UserInterfaceHost>();
            _host.Configure(_menu);
        }

        /// <summary>Restores retained fixture state and removes only resources created by this test.</summary>
        [TearDown]
        public void TearDown()
        {
            Undo.ClearAll();
            foreach (var value in new UnityEngine.Object[] { _owner, _panel, _menu })
                if (value) UnityEngine.Object.DestroyImmediate(value);
        }

        /// <summary>Asserts conversion Preserves Configuration And Supports Undo Redo using isolated fixture state.</summary>
        [Test]
        public void ConversionPreservesConfigurationAndSupportsUndoRedo()
        {
            var document = _owner.GetComponent<UIDocument>();
            var layout = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Packages/com.geurts.gameforge.userinterface/Runtime/Templates/MainMenu.uxml");
            document.visualTreeAsset = layout;
            document.sortingOrder = 12;
            document.worldSpaceSizeMode = WorldSpaceSizeMode.Fixed;
            document.worldSpaceSize = new Vector2(720, 480);
            document.position = Position.Absolute;
            document.enabled = false;
            var renderer = UiPanelUpgradeUtility.Upgrade(_host);
            Assert.That(_owner.GetComponent<UIDocument>(), Is.Null);
            Assert.That(renderer.panelSettings, Is.SameAs(_panel));
            Assert.That(renderer.visualTreeAsset, Is.SameAs(layout));
            Assert.That(renderer.sortingOrder, Is.EqualTo(12));
            Assert.That(renderer.worldSpaceSizeMode, Is.EqualTo(WorldSpaceSizeMode.Fixed));
            Assert.That(renderer.worldSpaceSize, Is.EqualTo(new Vector2(720, 480)));
            Assert.That(renderer.position, Is.EqualTo(Position.Absolute));
            Assert.That(renderer.enabled, Is.False);
            Assert.That(_host.Menu, Is.SameAs(_menu));
            Undo.PerformUndo();
            Assert.That(_owner.GetComponent<PanelRenderer>(), Is.Null);
            Assert.That(_owner.GetComponent<UIDocument>().panelSettings, Is.SameAs(_panel));
            Assert.That(_owner.GetComponent<UIDocument>().sortingOrder, Is.EqualTo(12));
            Undo.PerformRedo();
            Assert.That(_owner.GetComponent<UIDocument>(), Is.Null);
            Assert.That(_owner.GetComponent<PanelRenderer>().panelSettings, Is.SameAs(_panel));
            Assert.That(_host.Menu, Is.SameAs(_menu));
        }

        /// <summary>Asserts fractional Sorting And Nested Documents Remain Untouched using isolated fixture state.</summary>
        [Test]
        public void FractionalSortingAndNestedDocumentsRemainUntouched()
        {
            var document = _owner.GetComponent<UIDocument>();
            document.sortingOrder = 1.5f;
            Assert.Throws<InvalidOperationException>(() => UiPanelUpgradeUtility.Upgrade(_host));
            Assert.That(_owner.GetComponent<PanelRenderer>(), Is.Null);
            Assert.That(document.sortingOrder, Is.EqualTo(1.5f));
            document.sortingOrder = 0;
            var child = new GameObject("Nested document");
            child.transform.SetParent(_owner.transform);
            child.AddComponent<UIDocument>();
            Assert.That(UiPanelUpgradeUtility.CanUpgrade(_host, out var reason), Is.False);
            Assert.That(reason, Does.Contain("Nested"));
            Assert.That(_owner.GetComponent<UIDocument>(), Is.SameAs(document));
        }

        /// <summary>Asserts new Host Uses Panel Renderer And Existing Document Is Not Silently Replaced using isolated fixture state.</summary>
        [Test]
        public void NewHostUsesPanelRendererAndExistingDocumentIsNotSilentlyReplaced()
        {
            Assert.That(_owner.GetComponent<UIDocument>(), Is.Not.Null);
            Assert.That(_owner.GetComponent<PanelRenderer>(), Is.Null);
            var newOwner = new GameObject("New menu host");
            try
            {
                newOwner.AddComponent<UserInterfaceHost>();
                Assert.That(newOwner.GetComponent<PanelRenderer>(), Is.Not.Null);
                Assert.That(newOwner.GetComponent<UIDocument>(), Is.Null);
            }
            finally { UnityEngine.Object.DestroyImmediate(newOwner); }
        }
    }
}
