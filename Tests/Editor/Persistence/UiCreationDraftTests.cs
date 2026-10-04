// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Geurts.GameForge.UserInterface.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Geurts.GameForge.UserInterface.Tests
{
    /// <summary>Checks that editing and cancelling drafts stays separate from creating final project assets.</summary>
    public sealed class UiCreationDraftTests
    {
        private string _folder;

        /// <summary>Chooses an unused test-owned destination without creating it.</summary>
        [SetUp]
        public void SetUp() { _folder = "Assets/_Project/UI/DraftTests_" + Guid.NewGuid().ToString("N"); }

        /// <summary>Deletes only the exact isolated assets owned by the test.</summary>
        [TearDown]
        public void TearDown() { if (AssetDatabase.IsValidFolder(_folder)) AssetDatabase.DeleteAsset(_folder); }

        /// <summary>Preparing and cancelling a complete template writes no assets, metadata, folders or prefab.</summary>
        [Test]
        public void TemplatePreparationAndCancellationWriteNothing()
        {
            ScriptableObject[] objects;
            using (var draft = MenuTemplateUtility.Prepare(_folder))
            {
                objects = draft.Assets.Select(entry => entry.Asset).ToArray();
                Assert.That(objects.Length, Is.EqualTo(19));
                Assert.That(objects.All(UiCreationDraft.IsDraft), Is.True);
                Assert.That(draft.CanCreate(out string reason), Is.True, reason);
                var menu = (MenuAsset)draft.Primary;
                menu.Screens[0].ConfigurePresentation("Edited draft", "Unsaved");
                Assert.That(Directory.Exists(_folder), Is.False);
                Assert.That(File.Exists(_folder + ".meta"), Is.False);
            }
            Assert.That(objects.All(item => !item), Is.True);
            Assert.That(Directory.Exists(_folder), Is.False);
        }

        /// <summary>Edits, renamed files, links to other drafts and host references survive final creation and reimport.</summary>
        [Test]
        public void EditedTemplateGraphPersistsWithLayoutCopiesAndPrefab()
        {
            using (var draft = MenuTemplateUtility.Prepare(_folder))
            {
                var menu = (MenuAsset)draft.Primary;
                menu.name = "Edited Menu";
                menu.Theme.name = "Edited Theme";
                var main = menu.Screens.Single(screen => screen.Id == "main");
                main.name = "Edited Main";
                main.ConfigurePresentation("My title", "My description", 720);
                var channel = draft.Assets.Select(entry => entry.Asset).OfType<UiFloatValue>().Single();
                channel.ConfigureDefault(0.25f);
                var panel = draft.Assets.Select(entry => entry.Asset).OfType<PanelSettings>().Single();
                panel.referenceResolution = new Vector2Int(1600, 900);
                string themeId = menu.Theme.ThemeId;
                Assert.That(draft.CanCreate(out string reason), Is.True, reason);
                Assert.That(draft.CreateAssets(), Is.SameAs(menu));
                Assert.That(draft.Created, Is.True);
                Assert.That(UiCreationDraft.IsDraft(main), Is.False);
                foreach (var entry in draft.Assets) AssetDatabase.ImportAsset(entry.Path, ImportAssetOptions.ForceUpdate);
                var saved = AssetDatabase.LoadAssetAtPath<MenuAsset>(_folder + "/Edited Menu.asset");
                Assert.That(saved.Theme.ThemeId, Is.EqualTo(themeId));
                Assert.That(AssetDatabase.GetAssetPath(saved.Theme), Is.EqualTo(_folder + "/Edited Theme.asset"));
                Assert.That(saved.Screens.Single(screen => screen.Id == "main").Title, Is.EqualTo("My title"));
                Assert.That(AssetDatabase.GetAssetPath(saved.Screens[0].Layout), Is.EqualTo(_folder + "/Layouts/UXML_UserInterface_MainMenu.uxml"));
                Assert.That(AssetDatabase.GetAssetPath(panel.themeStyleSheet), Is.EqualTo(_folder + "/Layouts/TSS_UserInterface_RuntimeTheme.tss"));
                Assert.That(panel.referenceResolution, Is.EqualTo(new Vector2Int(1600, 900)));
                Assert.That(channel.DefaultValue, Is.EqualTo(0.25f));
                var host = AssetDatabase.LoadAssetAtPath<GameObject>(_folder + "/UI_UserInterface_MenuHost.prefab");
                using (var serialized = new SerializedObject(host.GetComponent<UserInterfaceHost>()))
                    Assert.That(serialized.FindProperty("_menu").objectReferenceValue, Is.SameAs(saved));
                Assert.That(draft.CanCreate(out _), Is.False);
                Assert.Throws<InvalidOperationException>(() => draft.CreateAssets());
            }
            Assert.That(AssetDatabase.LoadAssetAtPath<MenuAsset>(_folder + "/Edited Menu.asset"), Is.Not.Null);
        }

        /// <summary>Invalid names, duplicate ids and transient references prevent all writes and can be corrected in the draft.</summary>
        [Test]
        public void InvalidDraftRemainsEditableWithoutPartialCreation()
        {
            using (var draft = MenuTemplateUtility.Prepare(_folder))
            {
                var menu = (MenuAsset)draft.Primary;
                menu.Theme.name = "../escape";
                Assert.That(draft.CanCreate(out _), Is.False);
                Assert.Throws<InvalidOperationException>(() => draft.CreateAssets());
                menu.Theme.name = "Theme";
                string originalId = menu.Screens[1].Id;
                using (var serialized = new SerializedObject(menu.Screens[1]))
                {
                    serialized.FindProperty("_id").stringValue = "main";
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }
                Assert.That(draft.CanCreate(out string duplicate), Is.False);
                Assert.That(duplicate, Does.Contain("unique"));
                using (var serialized = new SerializedObject(menu.Screens[1]))
                {
                    serialized.FindProperty("_id").stringValue = originalId;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }
                var foreign = ScriptableObject.CreateInstance<UiTheme>();
                try
                {
                    var owned = menu.Theme;
                    menu.Configure(foreign, menu.Screens, "main");
                    Assert.That(draft.CanCreate(out string issue), Is.False);
                    Assert.That(issue, Does.Contain("temporary"));
                    menu.Configure(owned, menu.Screens, "main");
                }
                finally { UnityEngine.Object.DestroyImmediate(foreign); }
                Assert.That(draft.CanCreate(out string valid), Is.True, valid);
                Assert.That(Directory.Exists(_folder), Is.False);
            }
        }

        /// <summary>A file collision introduced after preparation is detected before writing any part of the draft set.</summary>
        [Test]
        public void CreationRechecksDestinationsAfterPreparation()
        {
            using (var draft = MenuTemplateUtility.Prepare(_folder))
            {
                AssetDatabase.CreateFolder("Assets/_Project/UI", Path.GetFileName(_folder));
                var existing = ScriptableObject.CreateInstance<UiTheme>();
                AssetDatabase.CreateAsset(existing, _folder + "/DATA_UserInterface_SharedTheme.asset");
                byte[] before = File.ReadAllBytes(_folder + "/DATA_UserInterface_SharedTheme.asset");
                Assert.That(draft.CanCreate(out _), Is.False);
                Assert.Throws<InvalidOperationException>(() => draft.CreateAssets());
                Assert.That(File.ReadAllBytes(_folder + "/DATA_UserInterface_SharedTheme.asset"), Is.EqualTo(before));
                Assert.That(File.Exists(_folder + "/DATA_UserInterface_Menu.asset"), Is.False);
            }
        }

        /// <summary>An additional Screen is fully editable without changing the existing Menu until final creation.</summary>
        [Test]
        public void ScreenDraftDelaysMenuMembershipAndPreservesEditedControls()
        {
            var menu = MenuTemplateUtility.Create(_folder);
            string menuPath = AssetDatabase.GetAssetPath(menu);
            byte[] before = File.ReadAllBytes(menuPath);
            int count = menu.Screens.Length;
            using (var cancelled = MenuScreenUtility.Prepare(menu, "cancelled", "Cancelled"))
            {
                Assert.That(menu.Screens.Length, Is.EqualTo(count));
                Assert.That(File.ReadAllBytes(menuPath), Is.EqualTo(before));
            }
            using (var draft = MenuScreenUtility.Prepare(menu, "help", "Help"))
            {
                var screen = (ScreenAsset)draft.Primary;
                screen.ConfigurePresentation("Edited Help", "Before saving");
                screen.ConfigureControls("help", null, null, "back", true, new[]
                {
                    new UiControlBinding { Kind = UI_CONTROL_KIND.HEADING, ElementName = "title", Caption = "Draft heading" },
                    new UiControlBinding { ElementName = "back", Caption = "Return", Action = UI_BUTTON_ACTION.BACK }
                });
                Assert.That(menu.Screens.Length, Is.EqualTo(count));
                draft.CreateAssets();
                Assert.That(menu.Screens.Last(), Is.SameAs(screen));
                AssetDatabase.ImportAsset(AssetDatabase.GetAssetPath(screen), ImportAssetOptions.ForceUpdate);
                Assert.That(screen.Title, Is.EqualTo("Edited Help"));
                Assert.That(screen.Controls[0].Caption, Is.EqualTo("Draft heading"));
            }
        }

        /// <summary>The Settings demo exposes its existing ordered controls before it has any asset file.</summary>
        [Test]
        public void SettingsDraftSavesEditedDefaults()
        {
            AssetDatabase.CreateFolder("Assets/_Project/UI", Path.GetFileName(_folder));
            using (var draft = SettingsTemplateUtility.Prepare(_folder + "/Settings.asset"))
            {
                var screen = (ScreenAsset)draft.Primary;
                screen.Controls.Single(row => row.ElementName == "demo-master-volume").SliderDefault = 35;
                Assert.That(File.Exists(_folder + "/Settings.asset"), Is.False);
                draft.CreateAssets();
                AssetDatabase.ImportAsset(_folder + "/Settings.asset", ImportAssetOptions.ForceUpdate);
                Assert.That(screen.Controls.Single(row => row.ElementName == "demo-master-volume").SliderDefault, Is.EqualTo(35));
            }
        }

        /// <summary>Closing the headless authoring window discards every owned draft and releases its embedded inspectors.</summary>
        [Test]
        public void WindowClosesUnsavedDraftWithoutCreatingAssets()
        {
            var window = ScriptableObject.CreateInstance<UserInterfaceWindow>();
            var draft = MenuTemplateUtility.Prepare(_folder);
            var primary = draft.Primary;
            var flags = BindingFlags.NonPublic | BindingFlags.Instance;
            try
            {
                typeof(UserInterfaceWindow).GetMethod("CreateGUI", flags).Invoke(window, null);
                typeof(UserInterfaceWindow).GetMethod("StartDraft", flags).Invoke(window, new object[] { draft });
                Assert.That(window.rootVisualElement.Q<Button>("commit-draft").enabledSelf, Is.True);
                Assert.That(window.rootVisualElement.Q("creation-draft"), Is.Not.Null);
            }
            finally { UnityEngine.Object.DestroyImmediate(window); }
            Assert.That(!primary, Is.True);
            Assert.That(Directory.Exists(_folder), Is.False);
        }
    }
}
