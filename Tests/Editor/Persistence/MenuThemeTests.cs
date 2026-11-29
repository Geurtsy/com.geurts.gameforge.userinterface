// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Geurts.GameForge.UserInterface.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Geurts.GameForge.UserInterface.Tests
{
    /// <summary>Verifies named asset placement, persistence, preservation and the authoring section's handoff.</summary>
    public sealed class MenuThemeTests
    {
        private string _name;
        private readonly List<string> _owned = new List<string>();

        /// <summary>Uses unique names; existing project assets and folders remain untouched.</summary>
        [SetUp]
        public void SetUp() { _name = "MenuThemeTests " + Guid.NewGuid().ToString("N"); }

        /// <summary>Deletes only this test's explicitly recorded assets; shared folders remain.</summary>
        [TearDown]
        public void TearDown()
        {
            foreach (string path in _owned) AssetDatabase.DeleteAsset(path);
            _owned.Clear();
        }

        /// <summary>The named Menu and Theme persist in their respective folders without an implicit game configuration.</summary>
        [Test]
        public void NamedAssetsUseCorrectFoldersAndSurviveReimport()
        {
            Assert.That(MenuThemeUtility.CanCreateTheme(_name, out string themePath, out _), Is.True);
            Assert.That(themePath, Is.EqualTo("Assets/_Project/UI/Themes/" + _name + ".asset"));
            _owned.Add(themePath);
            var theme = MenuThemeUtility.CreateTheme(_name);
            string themeId = theme.ThemeId;
            Assert.That(theme.ValidateConfiguration(), Is.Empty);
            Assert.That(theme.Colors.Count, Is.EqualTo(11));
            Assert.That(theme.Fonts.Count, Is.EqualTo(3));
            Assert.That(theme.name, Is.EqualTo(_name));
            Assert.That(MenuThemeUtility.CanCreateMenu(_name, theme, out string menuPath, out _), Is.True);
            Assert.That(menuPath, Is.EqualTo("Assets/_Project/UI/" + _name + ".asset"));
            _owned.Add(menuPath);
            var menu = MenuThemeUtility.CreateMenu(_name, theme);
            Assert.That(menu.name, Is.EqualTo(_name));
            Assert.That(menu.Screens, Is.Empty);
            Assert.That(menu.InitialScreenId, Is.Empty);
            Assert.That(menu.PauseScreenId, Is.Empty);
            Assert.That(menu.PauseOpened, Is.Null);
            Assert.That(menu.PauseClosed, Is.Null);
            Assert.That(EditorUtility.IsDirty(menu), Is.False);
            AssetDatabase.ImportAsset(themePath, ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset(menuPath, ImportAssetOptions.ForceUpdate);
            Assert.That(AssetDatabase.LoadAssetAtPath<MenuAsset>(menuPath).Theme.ThemeId, Is.EqualTo(themeId));
        }

        /// <summary>New Themes retain independent preference identities and no existing Theme edits are saved by Menu creation.</summary>
        [Test]
        public void CreationPreservesDirtyThemeAndUsesDistinctPreferenceIdentities()
        {
            var theme = Theme(_name);
            var other = Theme(_name + " Other");
            Assert.That(other.ThemeId, Is.Not.EqualTo(theme.ThemeId));
            string path = AssetDatabase.GetAssetPath(theme);
            byte[] before = File.ReadAllBytes(path);
            using (var serialized = new SerializedObject(theme))
            {
                serialized.FindProperty("_themeId").stringValue = "unsaved-authoring-id";
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorUtility.SetDirty(theme);
            _owned.Add(MenuThemeUtility.MenuFolder + "/" + _name + ".asset");
            var menu = MenuThemeUtility.CreateMenu(_name, theme);
            Assert.That(menu.Theme, Is.SameAs(theme));
            Assert.That(EditorUtility.IsDirty(theme), Is.True);
            Assert.That(File.ReadAllBytes(path), Is.EqualTo(before));
        }

        /// <summary>Unsafe filenames are rejected before any asset or folder creation.</summary>
        /// <param name="name">Caller-supplied string input selecting the name for this operation.</param>
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("Leading ")]
        [TestCase("../Outside")]
        [TestCase("Sub/Menu")]
        [TestCase("Sub\\Menu")]
        [TestCase("My.asset")]
        [TestCase("Bad:Name")]
        [TestCase("Bad\nName")]
        [TestCase("CON")]
        [TestCase("com1")]
        [TestCase("LPT9")]
        public void InvalidNamesNeverCreateAssets(string name)
        {
            var before = AssetDatabase.FindAssets("", new[] { MenuThemeUtility.MenuFolder });
            Assert.That(MenuThemeUtility.CanCreateTheme(name, out _, out string reason), Is.False);
            Assert.That(reason, Is.Not.Empty);
            Assert.That(MenuThemeUtility.CanCreateMenu(name, null, out _, out _), Is.False);
            Assert.Throws<InvalidOperationException>(() => MenuThemeUtility.CreateTheme(name));
            Assert.That(AssetDatabase.FindAssets("", new[] { MenuThemeUtility.MenuFolder }), Is.EquivalentTo(before));
        }

        /// <summary>A repeated name never replaces an existing asset or its Unity identity.</summary>
        [Test]
        public void DuplicateNamesAreRejectedForThemesAndMenus()
        {
            var theme = Theme(_name);
            string path = AssetDatabase.GetAssetPath(theme);
            string guid = AssetDatabase.AssetPathToGUID(path);
            byte[] before = File.ReadAllBytes(path);
            Assert.That(MenuThemeUtility.CanCreateTheme(_name, out _, out _), Is.False);
            Assert.Throws<InvalidOperationException>(() => MenuThemeUtility.CreateTheme(_name));
            Assert.That(AssetDatabase.AssetPathToGUID(path), Is.EqualTo(guid));
            Assert.That(File.ReadAllBytes(path), Is.EqualTo(before));
            _owned.Add(MenuThemeUtility.MenuFolder + "/" + _name + ".asset");
            var menu = MenuThemeUtility.CreateMenu(_name, theme);
            byte[] menuBefore = File.ReadAllBytes(AssetDatabase.GetAssetPath(menu));
            Assert.Throws<InvalidOperationException>(() => MenuThemeUtility.CreateMenu(_name, theme));
            Assert.That(File.ReadAllBytes(AssetDatabase.GetAssetPath(menu)), Is.EqualTo(menuBefore));
        }

        /// <summary>Transient references cannot leave a newly created Menu with a lost Theme.</summary>
        [Test]
        public void MenuRequiresASavedThemeAndBoundedName()
        {
            var transient = ScriptableObject.CreateInstance<UiTheme>();
            try
            {
                Assert.That(MenuThemeUtility.CanCreateMenu(_name, null, out _, out _), Is.False);
                Assert.Throws<InvalidOperationException>(() => MenuThemeUtility.CreateMenu(_name, transient));
                Assert.That(MenuThemeUtility.CanCreateTheme(new string('a', 81), out _, out _), Is.False);
            }
            finally { UnityEngine.Object.DestroyImmediate(transient); }
        }

        /// <summary>Headless UI construction exercises prepared names, Theme selection and the new Menu's screen-authoring handoff.</summary>
        [Test]
        public void WindowCreatesAndSelectsNamedAssetsForScreenAuthoring()
        {
            var previousSelection = Selection.activeObject;
            var window = ScriptableObject.CreateInstance<UserInterfaceWindow>();
            try
            {
                // A headless window has no native panel to dispatch text-input events. Seed its serialized form state.
                typeof(UserInterfaceWindow).GetField("_themeName", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(window, _name);
                typeof(UserInterfaceWindow).GetField("_menuName", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(window, _name);
                Invoke(window, "CreateGUI");
                var root = window.rootVisualElement;
                Assert.That(root.Q<TextField>("theme-name").value, Is.EqualTo(_name));
                _owned.Add(MenuThemeUtility.ThemeFolder + "/" + _name + ".asset");
                Invoke(window, "CreateNamedTheme");
                CommitDraft(window);
                var theme = root.Q<ObjectField>("menu-theme").value as UiTheme;
                Assert.That(theme, Is.Not.Null);
                Assert.That(root.Q<Button>("create-theme").enabledSelf, Is.False, "A second click cannot overwrite the Theme.");
                Assert.That(root.Q<Button>("create-menu").enabledSelf, Is.True);
                _owned.Add(MenuThemeUtility.MenuFolder + "/" + _name + ".asset");
                Invoke(window, "CreateNamedMenu");
                CommitDraft(window);
                var menu = root.Q<ObjectField>("screen-menu").value as MenuAsset;
                Assert.That(menu, Is.Not.Null);
                Assert.That(menu.Theme, Is.SameAs(theme));
                Assert.That(root.Q<HelpBox>("asset-result").text, Does.StartWith("Complete:"));
                var screen = MenuScreenUtility.CreateAndAdd(menu, "main", "Main", false);
                _owned.Add(AssetDatabase.GetAssetPath(screen));
                Assert.That(menu.Screens.Single(), Is.SameAs(screen));
                Assert.That(menu.InitialScreenId, Is.Empty, "The author chooses which screen opens initially.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(window);
                Selection.activeObject = previousSelection;
            }
        }

        /// <summary>Creates a theme and tracks its asset path for cleanup.</summary>
        /// <param name="name">The name used to find or create the specific fixture item.</param>
        /// <returns>The fixture theme asset.</returns>
        private UiTheme Theme(string name)
        {
            _owned.Add(MenuThemeUtility.ThemeFolder + "/" + name + ".asset");
            return MenuThemeUtility.CreateTheme(name);
        }

        /// <summary>Calls a private workflow method on the isolated authoring window.</summary>
        /// <param name="window">The disposable User Interface window under test.</param>
        /// <param name="method">The exact private fixture method name.</param>
        private static void Invoke(UserInterfaceWindow window, string method)
            => typeof(UserInterfaceWindow).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(window, null);

        /// <summary>Submits the current draft through the isolated window&#x27;s actual creation route.</summary>
        /// <param name="window">The disposable User Interface window under test.</param>
        private static void CommitDraft(UserInterfaceWindow window)
        {
            var view = typeof(UserInterfaceWindow).GetField("_draftView", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(window);
            var draft = (UiCreationDraft)view.GetType().GetField("_draft", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(view);
            Assert.That(EditorUtility.IsPersistent(draft.Primary), Is.False);
            var created = draft.CreateAssets();
            typeof(UserInterfaceWindow).GetMethod("CompleteDraft", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(window, new object[] { created });
        }
    }
}
