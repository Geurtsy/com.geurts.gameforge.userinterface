// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Geurts.GameForge.God.Editor;
using Geurts.GameForge.UserInterface.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Geurts.GameForge.UserInterface.Tests
{
    public sealed class UiSourceComplianceTests
    {
        [Test]
        public void SourceControlFailuresMatchActualRuntimeAdmissionAndRetainValues()
        {
            var screen = ScriptableObject.CreateInstance<ScreenAsset>();
            using (var navigator = new ScreenNavigator(new VisualElement()))
            try
            {
                var binding = new UiControlBinding { Kind = UI_CONTROL_KIND.SLIDER, ElementName = "amount", SliderMinimum = 2, SliderMaximum = 1, SliderDefault = 3 };
                screen.ConfigureControls("source_rules", null, null, null, true, new[] { binding });
                string before = EditorJsonUtility.ToJson(screen);
                var findings = UiSourceRules.Screen(screen);
                Assert.That(findings.Count, Is.EqualTo(2));
                Assert.That(Assert.Throws<InvalidOperationException>(() => screen.ToDefinition(navigator).Create()).Message, Is.EqualTo(findings[0].Message));
                Assert.That(EditorJsonUtility.ToJson(screen), Is.EqualTo(before));
                binding.SliderMinimum = 0; binding.SliderMaximum = 1;
                Assert.That(UiSourceRules.Screen(screen).Single().Message, Does.Contain("default"));
                binding.SliderDefault = .5f;
                Assert.That(UiSourceRules.Screen(screen), Is.Empty);
                var definition = screen.ToDefinition(navigator); var view = definition.Create(); definition.Release(view);
                binding.Kind = UI_CONTROL_KIND.DROPDOWN; binding.DropdownChoices = new[] { "one", "one" }; binding.DropdownDefault = "other";
                findings = UiSourceRules.Screen(screen);
                Assert.That(findings.Count, Is.EqualTo(2));
                Assert.That(Assert.Throws<InvalidOperationException>(() => screen.ToDefinition(navigator).Create()).Message, Is.EqualTo(findings[0].Message));
                binding.DropdownChoices = new[] { "one", "two" }; binding.DropdownDefault = "two";
                Assert.That(UiSourceRules.Screen(screen), Is.Empty);
                definition = screen.ToDefinition(navigator); view = definition.Create(); definition.Release(view);
            }
            finally { Object.DestroyImmediate(screen); }
        }

        [Test]
        public void CollapsedSelectionCacheIncludesIndependentSourcesAndExplicitOperationEvidence()
        {
            var first = ScriptableObject.CreateInstance<ScreenAsset>(); var second = ScriptableObject.CreateInstance<MenuAsset>();
            try
            {
                first.name = "DATA_UserInterface_BadScreen"; second.name = "DATA_UserInterface_BadMenu";
                first.ConfigureControls("source_rules", null, null, null, true, new[] { new UiControlBinding { ElementName = "slider", Kind = UI_CONTROL_KIND.SLIDER, SliderMinimum = 1, SliderMaximum = 0 } });
                using (var cache = new ForgeAuthoringValidation(() => new[] { UiAuthoringRules.Source(first), UiAuthoringRules.Source(second), UiAuthoringRules.OperationEvidence(first) }))
                {
                    Assert.That(cache.Summary("Controls").FindingCount, Is.GreaterThan(0));
                    Assert.That(cache.Summary("Shared appearance").FindingCount, Is.EqualTo(1));
                    Assert.That(cache.Results.Select(result => result.Owner).Any(owner => owner.Contains(first.name)), Is.True);
                    Assert.That(cache.Results.Select(result => result.Owner).Any(owner => owner.Contains(second.name)), Is.True);
                    Assert.That(cache.Summary().Clean, Is.False);
                    Assert.That(cache.Summary().UncheckedObjects, Is.EqualTo(1));
                    first.Controls[0].SliderMinimum = 0; first.Controls[0].SliderMaximum = 1; cache.Invalidate();
                    Assert.That(cache.Summary("Controls").FindingCount, Is.Zero);
                    Assert.That(cache.Summary("Shared appearance").FindingCount, Is.EqualTo(1));
                }
            }
            finally { Object.DestroyImmediate(first); Object.DestroyImmediate(second); }
        }

        [Test]
        public void ActualGodPreferenceProviderFindsInvalidDepthWithoutNormalizingInspection()
        {
            var preferences = new UserInterfacePreferences { MaximumDepth = 0 };
            var result = ForgeSettingsValidationRegistry.Evaluate(preferences, "UI preferences");
            Assert.That(result.State, Is.EqualTo(FORGE_AUTHORING_STATE.CHECKED));
            Assert.That(result.Findings.Single().Section, Is.EqualTo("Navigation"));
            Assert.That(preferences.MaximumDepth, Is.Zero);
            preferences.MaximumDepth = 128;
            Assert.That(ForgeSettingsValidationRegistry.Evaluate(preferences, "UI preferences").Findings, Is.Empty);
        }

        [Test]
        public void DraftPreflightDoesNotInitializeReferencedLiveChannelOrCreateFiles()
        {
            string suffix = Guid.NewGuid().ToString("N"); string sourceFolder = "Assets/UiSourceRules" + suffix;
            string destination = "Assets/_Project/UI/UiSourceRules" + suffix;
            var channel = ScriptableObject.CreateInstance<UiFloatValue>();
            try
            {
                AssetDatabase.CreateFolder("Assets", "UiSourceRules" + suffix);
                AssetDatabase.CreateAsset(channel, sourceFolder + "/DATA_UserInterface_Channel.asset");
                // Inspect session initialization directly without invoking the public Value getter, which intentionally initializes it.
                var state = typeof(UiFloatValue).GetField("_state", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(channel);
                var initialized = state.GetType().GetField("_initialized", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(initialized.GetValue(state), Is.False);
                byte[] before = File.ReadAllBytes(sourceFolder + "/DATA_UserInterface_Channel.asset");
                using (var draft = MenuTemplateUtility.Prepare(destination))
                {
                    var screen = ((MenuAsset)draft.Primary).Screens.Single(asset => asset.Controls.Any(binding => binding.Kind == UI_CONTROL_KIND.SLIDER && binding.SliderValue));
                    screen.Controls.First(binding => binding.Kind == UI_CONTROL_KIND.SLIDER).SliderValue = channel;
                    Assert.That(draft.CanCreate(out string reason), Is.True, reason);
                    Assert.That(initialized.GetValue(state), Is.False, "Routine availability must not construct runtime bindings or initialize shared session state.");
                    Assert.That(UiAuthoringRules.Source(screen).Findings, Is.Empty);
                    Assert.That(initialized.GetValue(state), Is.False);
                    Assert.That(Directory.Exists(destination), Is.False);
                    Assert.That(File.ReadAllBytes(sourceFolder + "/DATA_UserInterface_Channel.asset"), Is.EqualTo(before));
                }
            }
            finally { AssetDatabase.DeleteAsset(sourceFolder); if (channel) Object.DestroyImmediate(channel); }
        }

        [Test]
        public void ExplicitLayoutAdmissionRejectsNativeTypeMismatchBeforeWritingAndWithoutBindingChannels()
        {
            string suffix = Guid.NewGuid().ToString("N"); string sourceFolder = "Assets/UiLayoutRules" + suffix;
            string destination = "Assets/_Project/UI/UiLayoutRules" + suffix;
            var channel = ScriptableObject.CreateInstance<UiFloatValue>();
            try
            {
                AssetDatabase.CreateFolder("Assets", "UiLayoutRules" + suffix);
                AssetDatabase.CreateAsset(channel, sourceFolder + "/DATA_UserInterface_Channel.asset");
                string layoutPath = sourceFolder + "/UXML_UserInterface_WrongControl.uxml";
                File.WriteAllText(layoutPath, "<ui:UXML xmlns:ui=\"UnityEngine.UIElements\"><ui:Label name=\"volume\" /></ui:UXML>");
                AssetDatabase.ImportAsset(layoutPath, ImportAssetOptions.ForceSynchronousImport);
                var layout = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(layoutPath);
                Assert.That(layout, Is.Not.Null);
                using (var draft = MenuTemplateUtility.Prepare(destination))
                {
                    var screen = ((MenuAsset)draft.Primary).Screens[0];
                    screen.ConfigureControls(screen.Id, layout, null, null, true, new[] { new UiControlBinding { Kind = UI_CONTROL_KIND.SLIDER, ElementName = "volume", SliderValue = channel } });
                    Assert.That(draft.CanCreate(out string reason), Is.True, reason);
                    Assert.That(UiAuthoringRules.OperationEvidence(screen).State, Is.EqualTo(FORGE_AUTHORING_STATE.NOT_CHECKED));
                    var errors = screen.ValidateLayoutTree(layout.CloneTree());
                    Assert.That(errors.Single(), Does.Contain("must be a Slider"));
                    Assert.That(Assert.Catch<InvalidOperationException>(() => draft.CreateAssets()).Message, Does.Contain("must be a Slider"));
                    Assert.That(Directory.Exists(destination), Is.False);
                    var state = typeof(UiFloatValue).GetField("_state", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(channel);
                    Assert.That(state.GetType().GetField("_initialized", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(state), Is.False);
                }
            }
            finally { AssetDatabase.DeleteAsset(sourceFolder); if (channel) Object.DestroyImmediate(channel); }
        }
    }
}
