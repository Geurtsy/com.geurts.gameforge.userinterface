// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Geurts.GameForge.God.Editor;
using Geurts.GameForge.UserInterface.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Geurts.GameForge.UserInterface.Tests
{
    /// <summary>Exercises Ui Source Compliance behavior with isolated inputs and owned fixture cleanup.</summary>
    public sealed class UiSourceComplianceTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.NonPublic | BindingFlags.Instance;
        /// <summary>Reads a private field on an owned fixture object.</summary>
        /// <param name="owner">The object or workflow whose state is being reported.</param>
        /// <param name="name">The name used to find or create the specific fixture item.</param>
        /// <returns>The current field value.</returns>
        private static object Field(object owner, string name) => owner.GetType().GetField(name, PrivateInstance).GetValue(owner);
        /// <summary>Invokes a private fixture entry point with its specified arguments.</summary>
        /// <param name="owner">The object or workflow whose state is being reported.</param>
        /// <param name="name">The name used to find or create the specific fixture item.</param>
        /// <param name="arguments">Arguments supplied to the fixture method.</param>
        private static void Invoke(object owner, string name, params object[] arguments) => owner.GetType().GetMethod(name, PrivateInstance).Invoke(owner, arguments);

        /// <summary>Asserts native Object Change Refreshes Hidden Draft Actions And Inactive Tab Without Polling using isolated fixture state.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator NativeObjectChangeRefreshesHiddenDraftActionsAndInactiveTabWithoutPolling()
        {
            string folder = "Assets/_Project/UI/UiContextRefresh" + Guid.NewGuid().ToString("N");
            var window = ScriptableObject.CreateInstance<UserInterfaceWindow>();
            var draft = MenuTemplateUtility.Prepare(folder);
            window.Show();
            try
            {
                double deadline = EditorApplication.timeSinceStartup + 5;
                while (window.rootVisualElement.Q<Button>("create-theme")?.panel == null && EditorApplication.timeSinceStartup < deadline) yield return null;
                Invoke(window, "StartDraft", draft);
                var commit = window.rootVisualElement.Q<Button>("commit-draft");
                Assert.That(commit.panel, Is.Not.Null); Assert.That(commit.enabledSelf, Is.True);
                var view = Field(window, "_draftView");
                var roots = ((System.Collections.IEnumerable)Field(view, "_sections")).Cast<ForgeAuthoringSection>().Select(section => section.Root).ToArray();
                foreach (var root in roots) root.value = false;
                typeof(UserInterfaceWindow).GetField("_activeTab", PrivateInstance).SetValue(window, 1); Invoke(window, "RefreshTabs");
                string originalSummary = window.rootVisualElement.Q<Button>("ui-workflow-tab-0").text;
                var screen = ((MenuAsset)draft.Primary).Screens.Single(item => item.Id == "controls-example");
                int index = Array.FindIndex(screen.Controls, control => control.Kind == UI_CONTROL_KIND.SLIDER);
                using (var data = new SerializedObject(screen))
                {
                    data.FindProperty("_buttons").GetArrayElementAtIndex(index).FindPropertyRelative("SliderMaximum").floatValue = -1;
                    data.ApplyModifiedProperties();
                }
                deadline = EditorApplication.timeSinceStartup + 5;
                while (commit.enabledSelf && EditorApplication.timeSinceStartup < deadline) yield return null;
                Assert.That(commit.enabledSelf, Is.False, "An actual serialized object-change event refreshes the hidden draft's operation admission.");
                Assert.That(roots.Count(root => root.text.Contains("Error")), Is.EqualTo(1));
                Assert.That(window.rootVisualElement.Q<Button>("ui-workflow-tab-0").text, Is.Not.EqualTo(originalSummary));
                using (var data = new SerializedObject(screen))
                {
                    data.FindProperty("_buttons").GetArrayElementAtIndex(index).FindPropertyRelative("SliderMaximum").floatValue = 1;
                    data.ApplyModifiedProperties();
                }
                deadline = EditorApplication.timeSinceStartup + 5;
                while (!commit.enabledSelf && EditorApplication.timeSinceStartup < deadline) yield return null;
                Assert.That(commit.enabledSelf, Is.True);
                Assert.That(roots.All(root => !root.value && !root.text.Contains("Error")), Is.True);
                Assert.That(Directory.Exists(folder), Is.False);
            }
            finally { window.Close(); draft.Dispose(); }
        }

        /// <summary>Asserts window Retains Draft Values And Pinned Actions Across Tabs And Rebuild using isolated fixture state.</summary>
        [Test]
        public void WindowRetainsDraftValuesAndPinnedActionsAcrossTabsAndRebuild()
        {
            string folder = "Assets/_Project/UI/UiWindowRetention" + Guid.NewGuid().ToString("N");
            var window = ScriptableObject.CreateInstance<UserInterfaceWindow>();
            var draft = MenuTemplateUtility.Prepare(folder);
            var primary = draft.Primary;
            try
            {
                Invoke(window, "CreateGUI"); Invoke(window, "StartDraft", draft);
                var root = window.rootVisualElement;
                var view = root.Q("creation-draft"); var commit = root.Q<Button>("commit-draft");
                var cancel = root.Q<Button>("cancel-draft");
                Assert.That(commit.GetFirstAncestorOfType<ScrollView>(), Is.Null);
                Assert.That(cancel.GetFirstAncestorOfType<Foldout>(), Is.Null);
                primary.name = "DATA_UserInterface_RetainedMenu";
                Invoke(Field(window, "_draftView"), "Refresh");
                typeof(UserInterfaceWindow).GetField("_activeTab", PrivateInstance).SetValue(window, 1);
                Invoke(window, "RefreshTabs");
                Assert.That(root.Q("ui-authoring-view").style.display.value, Is.EqualTo(DisplayStyle.None));
                Assert.That(commit.parent.parent.name, Is.EqualTo("ui-pinned-draft-controls"));
                Assert.That(commit.enabledSelf, Is.True);
                Invoke(window, "CreateGUI");
                Assert.That(root.Q("creation-draft"), Is.SameAs(view));
                Assert.That(root.Q<Button>("commit-draft"), Is.SameAs(commit));
                Assert.That(primary.name, Is.EqualTo("DATA_UserInterface_RetainedMenu"));
                Assert.That(Directory.Exists(folder), Is.False);
            }
            finally { Object.DestroyImmediate(window); draft.Dispose(); }
            Assert.That(!primary, Is.True);
        }

        /// <summary>Asserts closed Draft Findings And Inactive Tab Reflect Only The Invalid Owner using isolated fixture state.</summary>
        [Test]
        public void ClosedDraftFindingsAndInactiveTabReflectOnlyTheInvalidOwner()
        {
            string folder = "Assets/_Project/UI/UiClosedFindings" + Guid.NewGuid().ToString("N");
            var window = ScriptableObject.CreateInstance<UserInterfaceWindow>();
            var draft = MenuTemplateUtility.Prepare(folder);
            try
            {
                Invoke(window, "CreateGUI"); Invoke(window, "StartDraft", draft);
                var screen = ((MenuAsset)draft.Primary).Screens.Single(item => item.Id == "controls-example");
                screen.Controls.Single(item => item.Kind == UI_CONTROL_KIND.SLIDER).SliderMaximum = -1;
                var view = Field(window, "_draftView"); Invoke(view, "Refresh");
                var sections = (System.Collections.IEnumerable)Field(view, "_sections");
                var roots = sections.Cast<ForgeAuthoringSection>().Select(section => section.Root).ToArray();
                foreach (var foldout in roots) foldout.value = false;
                Assert.That(roots.Count(foldout => foldout.text.Contains("Error")), Is.EqualTo(1));
                typeof(UserInterfaceWindow).GetField("_activeTab", PrivateInstance).SetValue(window, 1); Invoke(window, "RefreshTabs");
                Assert.That(window.rootVisualElement.Q<Button>("ui-workflow-tab-0").text, Does.Contain("Error"));
                Assert.That(window.rootVisualElement.Q<Button>("commit-draft").enabledSelf, Is.False);
                screen.Controls.Single(item => item.Kind == UI_CONTROL_KIND.SLIDER).SliderMaximum = 1;
                Invoke(view, "Refresh");
                Assert.That(roots.Any(foldout => foldout.text.Contains("Error")), Is.False);
                Assert.That(roots.All(foldout => !foldout.value), Is.True, "Validation does not reopen sections.");
                Assert.That(Directory.Exists(folder), Is.False);
            }
            finally { Object.DestroyImmediate(window); draft.Dispose(); }
        }

        /// <summary>Asserts embedded Window Suppression Survives Rebuild And Late Gui Does Not Reacquire using isolated fixture state.</summary>
        [Test]
        public void EmbeddedWindowSuppressionSurvivesRebuildAndLateGuiDoesNotReacquire()
        {
            var window = ScriptableObject.CreateInstance<UserInterfaceWindow>();
            try
            {
                window.hideFlags = HideFlags.HideAndDontSave;
                Invoke(window, "CreateGUI");
                Assert.That(window.rootVisualElement.Query<VisualElement>(className: "forge-package-management").ToList(), Is.Empty);
                Invoke(window, "CreateGUI");
                Assert.That(window.rootVisualElement.Query<VisualElement>(className: "forge-package-management").ToList(), Is.Empty);
                Invoke(window, "ReleaseResources"); Invoke(window, "CreateGUI");
                Assert.That(((System.Collections.IDictionary)Field(window, "_validation")).Count, Is.Zero);
                Assert.That(Field(window, "_draftView"), Is.Null);
            }
            finally { Object.DestroyImmediate(window); }
        }

        /// <summary>Asserts template Generated Names Match Registered Kinds And Stable Navigation Ids using isolated fixture state.</summary>
        [Test]
        public void TemplateGeneratedNamesMatchRegisteredKindsAndStableNavigationIds()
        {
            string folder = "Assets/_Project/UI/UiNaming" + Guid.NewGuid().ToString("N");
            using (var draft = MenuTemplateUtility.Prepare(folder))
            {
                foreach (var entry in draft.Assets)
                    Assert.That(entry.Asset.name, Does.Match(@"^(DATA|PANEL)_UserInterface_[A-Z][A-Za-z0-9]*$"));
                var menu = (MenuAsset)draft.Primary;
                Assert.That(menu.InitialScreenId, Is.EqualTo("main"));
                Assert.That(menu.Screens.Select(item => item.Id), Does.Contain("controls-example"));
                Assert.That(draft.CanCreate(out string reason), Is.True, reason);
                Assert.That(Directory.Exists(folder), Is.False);
            }
        }

        /// <summary>Asserts source Control Failures Match Actual Runtime Admission And Retain Values using isolated fixture state.</summary>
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

        /// <summary>Asserts collapsed Selection Cache Includes Independent Sources And Explicit Operation Evidence using isolated fixture state.</summary>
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

        /// <summary>Asserts actual God Preference Provider Finds Invalid Depth Without Normalizing Inspection using isolated fixture state.</summary>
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

        /// <summary>Asserts draft Preflight Does Not Initialize Referenced Live Channel Or Create Files using isolated fixture state.</summary>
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

        /// <summary>Asserts explicit Layout Admission Rejects Native Type Mismatch Before Writing And Without Binding Channels using isolated fixture state.</summary>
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
