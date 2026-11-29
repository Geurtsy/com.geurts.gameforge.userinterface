// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.IO;
using Geurts.GameForge.God;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Geurts.GameForge.UserInterface.Tests
{
    /// <summary>Exercises Appearance behavior with isolated inputs and owned fixture cleanup.</summary>
    public sealed class AppearanceTests
    {
        private string _directory;
        private BrickSettingsStore _store;
        private UiTheme _theme;
        private UiAppearanceService _service;

        /// <summary>Creates isolated fixture inputs and captures state needed for restoration after this test.</summary>
        [SetUp]
        public void SetUp()
        {
            _directory = Path.Combine(Path.GetTempPath(), "ForgeUiAppearance-" + Guid.NewGuid().ToString("N"));
            _store = new BrickSettingsStore(_directory);
            _theme = ScriptableObject.CreateInstance<UiTheme>();
            Configure(Color.blue, true, new UiColorChoice("approved-red", "Red", Color.red));
            _service = new UiAppearanceService(_theme, _store);
        }

        /// <summary>Restores retained fixture state and removes only resources created by this test.</summary>
        [TearDown]
        public void TearDown()
        {
            _service?.Dispose();
            if (_theme) UnityEngine.Object.DestroyImmediate(_theme);
            if (Directory.Exists(_directory)) Directory.Delete(_directory, true);
            else if (File.Exists(_directory)) File.Delete(_directory);
        }

        /// <summary>Asserts choice Saves Immediately And Preserves Envelope And Developer Asset using isolated fixture state.</summary>
        [Test]
        public void ChoiceSavesImmediatelyAndPreservesEnvelopeAndDeveloperAsset()
        {
            var envelope = new UserInterfacePreferences { MaximumDepth = 73, LogNavigation = true };
            envelope.Appearance.Themes.Add(new UiThemeSelection { ThemeId = "other-theme" });
            _store.Save(UserInterfaceBrick.PackageId, envelope);
            _store.SetEnabled(UserInterfaceBrick.PackageId, false);
            string themeBefore = JsonUtility.ToJson(_theme);

            Assert.That(_service.SetColorChoice(UI_COLOR_ROLE.ACCENT, "approved-red"), Is.True);

            var saved = _store.Load<UserInterfacePreferences>(UserInterfaceBrick.PackageId);
            Assert.That(saved.MaximumDepth, Is.EqualTo(73));
            Assert.That(saved.LogNavigation, Is.True);
            Assert.That(_store.Read(UserInterfaceBrick.PackageId).enabled, Is.False);
            Assert.That(saved.Appearance.Themes.Exists(item => item.ThemeId == "other-theme"), Is.True);
            using (var restored = new UiAppearanceService(_theme, _store))
                Assert.That(restored.GetColor(UI_COLOR_ROLE.ACCENT), Is.EqualTo(Color.red));
            Assert.That(JsonUtility.ToJson(_theme), Is.EqualTo(themeBefore));
        }

        /// <summary>Asserts reset Saves Removal And Future Developer Defaults Apply using isolated fixture state.</summary>
        [Test]
        public void ResetSavesRemovalAndFutureDeveloperDefaultsApply()
        {
            Assert.That(_service.SetColorChoice(UI_COLOR_ROLE.ACCENT, "approved-red"), Is.True);
            Assert.That(_service.Reset(), Is.True);
            var saved = _store.Load<UserInterfacePreferences>(UserInterfaceBrick.PackageId);
            Assert.That(saved.Appearance.Themes.Exists(item => item.ThemeId == "test-theme"), Is.False);
            Configure(Color.green, true, new UiColorChoice("approved-red", "Red", Color.red));
            Assert.That(_service.GetColor(UI_COLOR_ROLE.ACCENT), Is.EqualTo(Color.green));
            using (var restored = new UiAppearanceService(_theme, _store))
                Assert.That(restored.GetColor(UI_COLOR_ROLE.ACCENT), Is.EqualTo(Color.green));
        }

        /// <summary>Asserts no Override Tracks Developer Changes Across Attached And New Trees using isolated fixture state.</summary>
        [Test]
        public void NoOverrideTracksDeveloperChangesAcrossAttachedAndNewTrees()
        {
            var first = new VisualElement(); first.AddToClassList("ggf-accent");
            using (var attachment = _service.Attach(first))
            {
                Configure(Color.cyan, true, new UiColorChoice("approved-red", "Red", Color.red));
                Assert.That(first.style.backgroundColor.value, Is.EqualTo(Color.cyan));
                var second = new VisualElement(); second.AddToClassList("ggf-accent");
                _service.Apply(second);
                Assert.That(second.style.backgroundColor.value, Is.EqualTo(Color.cyan));
            }
            Configure(Color.yellow, true);
            Assert.That(first.style.backgroundColor.value, Is.EqualTo(Color.cyan), "Disposed views must not retain a subscription.");
            Assert.That(Directory.Exists(_directory), Is.False, "Developer changes must not silently write player preferences.");
        }

        /// <summary>Asserts restore Rejects Removed Unknown Duplicate And Disabled Role Choices using isolated fixture state.</summary>
        [Test]
        public void RestoreRejectsRemovedUnknownDuplicateAndDisabledRoleChoices()
        {
            var prefs = new UserInterfacePreferences();
            prefs.Appearance.Themes.Add(new UiThemeSelection
            {
                ThemeId = "test-theme",
                Colors = new List<UiColorSelection>
                {
                    new UiColorSelection { Role = UI_COLOR_ROLE.ACCENT, ChoiceId = "removed" },
                    new UiColorSelection { Role = UI_COLOR_ROLE.TEXT, ChoiceId = "approved-red" },
                    new UiColorSelection { Role = (UI_COLOR_ROLE)999, ChoiceId = "approved-red" }
                }
            });
            Assert.Throws<System.IO.InvalidDataException>(() => _store.Save(UserInterfaceBrick.PackageId, prefs));
            Assert.That(Directory.Exists(_directory), Is.False, "Unknown role values must fail before any file is created.");
            prefs.Appearance.Themes[0].Colors.RemoveAt(2);
            _store.Save(UserInterfaceBrick.PackageId, prefs);
            using (var restored = new UiAppearanceService(_theme, _store))
            {
                Assert.That(restored.GetColorChoice(UI_COLOR_ROLE.ACCENT), Is.Empty);
                Assert.That(restored.GetColorChoice(UI_COLOR_ROLE.TEXT), Is.Empty);
                Assert.That(restored.GetColor(UI_COLOR_ROLE.ACCENT), Is.EqualTo(Color.blue));
            }
            prefs.Appearance.Themes[0].Colors = new List<UiColorSelection>
            {
                new UiColorSelection { Role = UI_COLOR_ROLE.ACCENT, ChoiceId = "approved-red" },
                new UiColorSelection { Role = UI_COLOR_ROLE.ACCENT, ChoiceId = "approved-red" }
            };
            _store.Save(UserInterfaceBrick.PackageId, prefs);
            using (var restored = new UiAppearanceService(_theme, _store)) Assert.That(restored.GetColorChoice(UI_COLOR_ROLE.ACCENT), Is.Empty);
        }

        /// <summary>Asserts revoking Permission Or Removing Option Immediately Falls Back Without Asset Mutation using isolated fixture state.</summary>
        [Test]
        public void RevokingPermissionOrRemovingOptionImmediatelyFallsBackWithoutAssetMutation()
        {
            Assert.That(_service.SetColorChoice(UI_COLOR_ROLE.ACCENT, "approved-red"), Is.True);
            Configure(Color.blue, false, new UiColorChoice("approved-red", "Red", Color.red));
            Assert.That(_service.GetColor(UI_COLOR_ROLE.ACCENT), Is.EqualTo(Color.blue));
            Assert.That(_service.SetColorChoice(UI_COLOR_ROLE.ACCENT, "approved-red"), Is.False);
            Configure(Color.green, true);
            Assert.That(_service.GetColor(UI_COLOR_ROLE.ACCENT), Is.EqualTo(Color.green));
            using (var restored = new UiAppearanceService(_theme, _store)) Assert.That(restored.GetColor(UI_COLOR_ROLE.ACCENT), Is.EqualTo(Color.green));
        }

        /// <summary>Asserts approved Font Saves Only Its Id And Removed Asset Falls Back using isolated fixture state.</summary>
        [Test]
        public void ApprovedFontSavesOnlyItsIdAndRemovedAssetFallsBack()
        {
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _theme.Configure("test-theme", new[] { new UiColorRole(UI_COLOR_ROLE.ACCENT, Color.blue) },
                new[] { new UiFontRole(UI_FONT_ROLE.HEADING, null, true, new UiFontChoice("approved-font", "Alternate", font)) });
            Assert.That(_service.SetFontChoice(UI_FONT_ROLE.HEADING, "approved-font"), Is.True);
            Assert.That(_service.GetFont(UI_FONT_ROLE.HEADING), Is.SameAs(font));
            StringAssert.Contains("approved-font", _store.Read(UserInterfaceBrick.PackageId).json);
            StringAssert.DoesNotContain("instanceID", _store.Read(UserInterfaceBrick.PackageId).json);
            _theme.Configure("test-theme", Array.Empty<UiColorRole>(), new[] { new UiFontRole(UI_FONT_ROLE.HEADING, null, true) });
            Assert.That(_service.GetFont(UI_FONT_ROLE.HEADING), Is.Null);
        }

        /// <summary>Asserts player Store Uses Persistent Data Rather Than Editor Project Settings using isolated fixture state.</summary>
        [Test]
        public void PlayerStoreUsesPersistentDataRatherThanEditorProjectSettings()
        {
            Assert.That(UiAppearanceService.CreatePlayerStore().Root,
                Is.EqualTo(Path.GetFullPath(Path.Combine(Application.persistentDataPath, "GeurtsGameForge"))));
        }

        /// <summary>Asserts appearance Only Offers Approved Unique Labels And No Apply Action using isolated fixture state.</summary>
        [Test]
        public void AppearanceOnlyOffersApprovedUniqueLabelsAndNoApplyAction()
        {
            Configure(Color.blue, true, new UiColorChoice("approved-red", "Red", Color.red), new UiColorChoice("invalid", "Default", Color.cyan));
            using (var view = new AppearanceView(_service, () => { }))
            {
                CollectionAssert.AreEqual(new[] { "Default", "Red" }, view.Root.Q<DropdownField>("appearance-color-accent").choices);
                Assert.That(view.Root.Q<Button>("appearance-apply"), Is.Null);
                Assert.That(view.Root.Q<DropdownField>("appearance-font-body"), Is.Null);
            }
        }

        /// <summary>Asserts duplicate Display Labels Cannot Select An Ambiguous Choice using isolated fixture state.</summary>
        [Test]
        public void DuplicateDisplayLabelsCannotSelectAnAmbiguousChoice()
        {
            Configure(Color.blue, true, new UiColorChoice("red-a", "Red", Color.red), new UiColorChoice("red-b", "Red", Color.magenta));
            using (var view = new AppearanceView(_service, () => { }))
                CollectionAssert.AreEqual(new[] { "Default" }, view.Root.Q<DropdownField>("appearance-color-accent").choices);
            Assert.That(_service.SetColorChoice(UI_COLOR_ROLE.ACCENT, "red-a"), Is.False);
            Assert.That(_service.SetColorChoice(UI_COLOR_ROLE.ACCENT, "red-b"), Is.False);
            Assert.That(_service.GetColor(UI_COLOR_ROLE.ACCENT), Is.EqualTo(Color.blue));
        }

        /// <summary>Asserts native Dropdown Surface And Glyphs Track Theme Without Overriding Item States using isolated fixture state.</summary>
        [Test]
        public void NativeDropdownSurfaceAndGlyphsTrackThemeWithoutOverridingItemStates()
        {
            var field = new DropdownField(new List<string> { "Default", "Alternate" }, 0);
            var menu = new GenericDropdownMenu();
            menu.AddItem("Default", true, () => { });
            menu.AddItem("Alternate", false, () => { });
            menu.AddSeparator(string.Empty);
            // Inspect Unity's actual native menu tree using its public content container, without a window.
            var popup = menu.contentContainer;
            while (popup.parent != null) popup = popup.parent;
            Assert.That(popup.ClassListContains(GenericDropdownMenu.ussClassName), Is.True);
            var inner = popup.Q<ScrollView>(className: GenericDropdownMenu.containerInnerUssClassName);
            var outer = popup.Q<VisualElement>(className: GenericDropdownMenu.containerOuterUssClassName);
            var arrow = field.Q<VisualElement>(className: DropdownField.arrowUssClassName);
            var labels = popup.Query<Label>(className: GenericDropdownMenu.labelUssClassName).ToList();
            var marks = popup.Query<VisualElement>(className: GenericDropdownMenu.checkmarkUssClassName).ToList();
            var items = popup.Query<VisualElement>(className: GenericDropdownMenu.itemUssClassName).ToList();
            Assert.That(inner, Is.Not.Null);
            Assert.That(outer, Is.Not.Null);
            Assert.That(arrow, Is.Not.Null);
            Assert.That(labels.Count, Is.EqualTo(2));
            Assert.That(marks.Count, Is.EqualTo(2));
            Assert.That(items.Count, Is.EqualTo(2));

            using (var fieldAttachment = _service.Attach(field))
            using (var popupAttachment = _service.Attach(popup))
            {
                AssertNativePalette(_service.GetColor(UI_COLOR_ROLE.PANEL), _service.GetColor(UI_COLOR_ROLE.TEXT), _service.GetColor(UI_COLOR_ROLE.BORDER));
                var panel = new Color(0.08f, 0.12f, 0.18f);
                var text = new Color(0.94f, 0.96f, 0.99f);
                var border = new Color(0.4f, 0.55f, 0.7f);
                _theme.Configure("test-theme", new[]
                {
                    new UiColorRole(UI_COLOR_ROLE.PANEL, panel), new UiColorRole(UI_COLOR_ROLE.TEXT, text),
                    new UiColorRole(UI_COLOR_ROLE.BORDER, border)
                }, Array.Empty<UiFontRole>());
                AssertNativePalette(panel, text, border);
            }

            void AssertNativePalette(Color panel, Color text, Color border)
            {
                Assert.That(inner.style.backgroundColor.value, Is.EqualTo(panel));
                Assert.That(outer.style.backgroundColor.value, Is.EqualTo(panel));
                Assert.That(outer.style.borderBottomColor.value, Is.EqualTo(border));
                Assert.That(arrow.style.unityBackgroundImageTintColor.value, Is.EqualTo(text));
                foreach (var label in labels) Assert.That(label.style.color.value, Is.EqualTo(text));
                foreach (var mark in marks) Assert.That(mark.style.unityBackgroundImageTintColor.value, Is.EqualTo(text));
                Assert.That(popup.Q<VisualElement>(className: GenericDropdownMenu.separatorUssClassName).style.backgroundColor.value, Is.EqualTo(border));
                Assert.That(popup.style.backgroundColor.keyword, Is.EqualTo(StyleKeyword.Null), "The full-panel click catcher must remain transparent.");
                foreach (var item in items)
                    Assert.That(item.style.backgroundColor.keyword, Is.EqualTo(StyleKeyword.Null), "Native hover/keyboard selection backgrounds must remain available.");
            }
        }

        /// <summary>Configures the fixture accent role and its approved player color choices.</summary>
        /// <param name="defaultColor">The developer-authored starting color for the accent role.</param>
        /// <param name="playerSelectable">Whether the accent role exposes its approved choices to the player.</param>
        /// <param name="choices">The supported choices presented by the control.</param>
        private void Configure(Color defaultColor, bool playerSelectable, params UiColorChoice[] choices)
        {
            _theme.Configure("test-theme", new[] { new UiColorRole(UI_COLOR_ROLE.ACCENT, defaultColor, playerSelectable, choices) },
                new[] { new UiFontRole(UI_FONT_ROLE.HEADING), new UiFontRole(UI_FONT_ROLE.BODY), new UiFontRole(UI_FONT_ROLE.BUTTON) });
        }

    }
}
