// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Geurts.GameForge.God.Editor;
using Geurts.GameForge.UserInterface.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UIElements;

namespace Geurts.GameForge.UserInterface.Tests
{
    /// <summary>Checks compatible serialized control authoring and the boundary between saved defaults and session values.</summary>
    public sealed class ControlAuthoringTests
    {
        private string _folder;

        /// <summary>Creates a uniquely owned child of the validation project's existing UI folder.</summary>
        [SetUp]
        public void SetUp()
        {
            Assert.That(AssetDatabase.IsValidFolder("Assets/_Project/UI"), Is.True, "The validation project must provide its standard UI asset folder.");
            string name = "ControlAuthoringTests_" + Guid.NewGuid().ToString("N");
            _folder = "Assets/_Project/UI/" + name;
            Assert.That(AssetDatabase.CreateFolder("Assets/_Project/UI", name), Is.Not.Empty);
        }

        /// <summary>Removes only the assets created by this test case.</summary>
        [TearDown]
        public void TearDown() { if (!string.IsNullOrEmpty(_folder)) AssetDatabase.DeleteAsset(_folder); }

        /// <summary>Loads the old inline button JSON shape without a Kind field, then saves and reimports through Unity's asset APIs.</summary>
        [Test]
        public void LegacyButtonJsonKeepsFieldsReferencesAndBehaviorAfterSaveAndClone()
        {
            var action = Asset<UiAction>("LegacyAction");
            var screen = Asset<ScreenAsset>("LegacyScreen");
            string reference = JsonUtility.ToJson(new ActionReference { GameAction = action });
            string legacy = "{\"_id\":\"legacy\",\"_initialFocus\":\"legacy-action\",\"_dismissible\":true,\"_buttons\":[" +
                "{\"ElementName\":\"legacy-action\",\"Caption\":\"Legacy caption\",\"Primary\":true,\"Action\":7," +
                "\"TargetScreen\":\"unchanged-target\"," + reference.Substring(1, reference.Length - 2) + "}]}";
            // This fixture is the runtime serializer's old inline field shape, without an Editor object wrapper.
            JsonUtility.FromJsonOverwrite(legacy, screen);
            Assert.That(screen.Id, Is.EqualTo("legacy"), "The legacy fixture must deserialize before testing asset persistence.");
            Assert.That(screen.Controls, Has.Length.EqualTo(1), "The old _buttons field must load without a Kind field or migration.");
            Assert.That(screen.Controls[0].GameAction, Is.SameAs(action), "The legacy reference must resolve before the asset is saved.");
            screen = SaveAndReload(screen);
            var binding = screen.Controls.Single();
            Assert.That(binding.Kind, Is.EqualTo(UI_CONTROL_KIND.BUTTON));
            Assert.That(binding.ElementName, Is.EqualTo("legacy-action"));
            Assert.That(binding.Caption, Is.EqualTo("Legacy caption"));
            Assert.That(binding.Primary, Is.True);
            Assert.That(binding.Action, Is.EqualTo(UI_BUTTON_ACTION.INVOKE_ACTION));
            Assert.That(binding.TargetScreen, Is.EqualTo("unchanged-target"));
            Assert.That(binding.GameAction, Is.SameAs(action));
            var clone = UnityEngine.Object.Instantiate(screen);
            try
            {
                Assert.That(clone.Controls.Single().GameAction, Is.SameAs(action));
                using (var navigator = new ScreenNavigator(new VisualElement()))
                {
                    navigator.Register(clone.ToDefinition(navigator));
                    Assert.That(navigator.Open("legacy"), Is.True);
                    Assert.That(navigator.CurrentView.Q<Button>("legacy-action").text, Is.EqualTo("Legacy caption"));
                    var controls = navigator.CurrentView.Q("menu-actions");
                    Assert.That(controls.Q<Toggle>(), Is.Null);
                    Assert.That(controls.Q<Slider>(), Is.Null);
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(clone); }
        }

        /// <summary>The old Configure signature remains usable and normalizes covariant button arrays before mixed authoring.</summary>
        [Test]
        public void LegacyConfigureNormalizesArraysAndMixedControlsRoundTrip()
        {
            var screen = Asset<ScreenAsset>("MixedScreen");
            var toggle = Asset<UiBoolValue>("Toggle");
            var slider = Asset<UiFloatValue>("Slider");
            var legacy = new[] { new UiButtonBinding { ElementName = "back", Caption = "Back", Action = UI_BUTTON_ACTION.BACK } };
            screen.Configure("mixed", null, null, "back", true, legacy);
            Assert.That(screen.Controls.GetType(), Is.EqualTo(typeof(UiControlBinding[])), "A retained UiButtonBinding[] would reject new base entries at runtime.");
            var copy = screen.Controls;
            copy[0] = new UiControlBinding { Kind = UI_CONTROL_KIND.HEADING, ElementName = "unused" };
            Assert.That(screen.Controls[0].ElementName, Is.EqualTo("back"), "The collection accessor must not expose the owned array.");
            screen.ConfigureControls("mixed", null, null, "toggle", true, new[]
            {
                new UiControlBinding { Kind = UI_CONTROL_KIND.HEADING, ElementName = "heading", Caption = "General" },
                new UiControlBinding { Kind = UI_CONTROL_KIND.TOGGLE, ElementName = "toggle", Caption = "Enabled", ToggleDefault = true, ToggleValue = toggle },
                new UiControlBinding { Kind = UI_CONTROL_KIND.SLIDER, ElementName = "slider", Caption = "Amount", SliderMinimum = -2, SliderMaximum = 3, SliderDefault = 0.75f, SliderShowInputField = false, SliderValue = slider },
                legacy[0]
            });
            screen = SaveAndReload(screen);
            var saved = screen.Controls;
            Assert.That(saved.Select(control => control.Kind), Is.EqualTo(new[] { UI_CONTROL_KIND.HEADING, UI_CONTROL_KIND.TOGGLE, UI_CONTROL_KIND.SLIDER, UI_CONTROL_KIND.BUTTON }));
            Assert.That(saved[0].Caption, Is.EqualTo("General"));
            Assert.That(saved[1].ToggleValue, Is.SameAs(toggle));
            Assert.That(saved[1].ToggleDefault, Is.True);
            Assert.That(saved[2].SliderValue, Is.SameAs(slider));
            Assert.That(saved[2].SliderMinimum, Is.EqualTo(-2));
            Assert.That(saved[2].SliderMaximum, Is.EqualTo(3));
            Assert.That(saved[2].SliderDefault, Is.EqualTo(0.75f));
            Assert.That(saved[2].SliderShowInputField, Is.False);
            Assert.That(saved[3].Action, Is.EqualTo(UI_BUTTON_ACTION.BACK));
        }

        /// <summary>Persistent typed callbacks and defaults survive asset serialization; live changes cannot overwrite their source or clone defaults.</summary>
        [Test]
        public void ValueAssetsSaveDefaultsAndCallbacksButNeverRuntimeValues()
        {
            var boolean = Asset<UiBoolValue>("Boolean");
            var booleanTarget = Asset<UiBoolValue>("BooleanTarget");
            var number = Asset<UiFloatValue>("Number");
            var numberTarget = Asset<UiFloatValue>("NumberTarget");
            boolean.ConfigureDefault(true); booleanTarget.ConfigureDefault(true);
            number.ConfigureDefault(0.75f); numberTarget.ConfigureDefault(0.5f);
            UnityEventTools.AddPersistentListener(Callback<bool>(boolean), booleanTarget.SetValue);
            UnityEventTools.AddPersistentListener(Callback<float>(number), numberTarget.SetValue);
            Callback<bool>(boolean).SetPersistentListenerState(0, UnityEventCallState.EditorAndRuntime);
            Callback<float>(number).SetPersistentListenerState(0, UnityEventCallState.EditorAndRuntime);
            boolean = SaveAndReload(boolean); number = SaveAndReload(number);
            booleanTarget = SaveAndReload(booleanTarget); numberTarget = SaveAndReload(numberTarget);
            Assert.That(Callback<bool>(boolean).GetPersistentTarget(0), Is.SameAs(booleanTarget));
            Assert.That(Callback<float>(number).GetPersistentTarget(0), Is.SameAs(numberTarget));
            var sources = new UiAuthoringAsset[] { boolean, number, booleanTarget, numberTarget };
            var bytes = sources.Select(source => File.ReadAllBytes(AssetDatabase.GetAssetPath(source))).ToArray();
            var json = sources.Select(source => EditorJsonUtility.ToJson(source)).ToArray();
            boolean.SubmitValue(false); number.SubmitValue(0.2f);
            Assert.That(booleanTarget.Value, Is.False);
            Assert.That(numberTarget.Value, Is.EqualTo(0.2f));
            Assert.That(boolean.DefaultValue, Is.True);
            Assert.That(number.DefaultValue, Is.EqualTo(0.75f));
            for (int index = 0; index < sources.Length; index++)
            {
                Assert.That(EditorUtility.IsDirty(sources[index]), Is.False);
                Assert.That(EditorJsonUtility.ToJson(sources[index]), Is.EqualTo(json[index]));
                Assert.That(UiAuthoringPersistence.Save(sources[index]), Is.True);
                Assert.That(File.ReadAllBytes(AssetDatabase.GetAssetPath(sources[index])), Is.EqualTo(bytes[index]));
            }
            var booleanClone = UnityEngine.Object.Instantiate(boolean);
            var numberClone = UnityEngine.Object.Instantiate(number);
            try
            {
                Assert.That(booleanClone.DefaultValue, Is.True);
                Assert.That(booleanClone.Value, Is.True);
                Assert.That(numberClone.DefaultValue, Is.EqualTo(0.75f));
                Assert.That(numberClone.Value, Is.EqualTo(0.75f));
                numberClone.SetValue(0.9f);
                Assert.That(number.Value, Is.EqualTo(0.2f), "An instantiated value asset must not share live state with its source.");
            }
            finally { UnityEngine.Object.DestroyImmediate(booleanClone); UnityEngine.Object.DestroyImmediate(numberClone); }
        }

        /// <summary>All added asset and scene-listener Inspectors use the shared themed authoring bases without opening a window.</summary>
        [Test]
        public void NewControlsAndListenersUseSharedThemedInspectors()
        {
            foreach (var asset in new UiAuthoringAsset[] { Asset<ScreenAsset>("InspectorScreen"), Asset<UiBoolValue>("InspectorBoolean"), Asset<UiFloatValue>("InspectorFloat") })
            {
                var editor = UnityEditor.Editor.CreateEditor(asset);
                try { Assert.That(editor, Is.InstanceOf<UiAuthoringEditor>()); }
                finally { UnityEngine.Object.DestroyImmediate(editor); }
            }
            var owner = new GameObject("Control authoring Inspector test") { hideFlags = HideFlags.HideAndDontSave };
            owner.SetActive(false);
            try
            {
                foreach (var listener in new Component[] { owner.AddComponent<UiActionListener>(), owner.AddComponent<UiBoolValueListener>(), owner.AddComponent<UiFloatValueListener>() })
                {
                    var editor = UnityEditor.Editor.CreateEditor(listener);
                    try { Assert.That(editor, Is.InstanceOf<ForgeThemedEditor>()); }
                    finally { UnityEngine.Object.DestroyImmediate(editor); }
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(owner); }
        }

        /// <summary>Creates and saves a fixture authoring asset under the owned test folder.</summary>
        /// <typeparam name="T">The fixture object or callback value type selected by the test.</typeparam>
        /// <param name="name">The name used to find or create the specific fixture item.</param>
        /// <returns>The saved typed asset.</returns>
        private T Asset<T>(string name) where T : UiAuthoringAsset
        {
            var asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, _folder + "/" + name + ".asset");
            return asset;
        }

        /// <summary>Saves and reloads the original asset to test its serialized authoring state.</summary>
        /// <typeparam name="T">The fixture object or callback value type selected by the test.</typeparam>
        /// <param name="asset">The typed fixture or draft asset.</param>
        /// <returns>The reloaded typed asset.</returns>
        private static T SaveAndReload<T>(T asset) where T : UiAuthoringAsset
        {
            string path = AssetDatabase.GetAssetPath(asset);
            EditorUtility.SetDirty(asset);
            Assert.That(UiAuthoringPersistence.Save(asset), Is.True);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<T>(path);
        }

        /// <summary>Reads the fixture callback used to observe user-initiated edits.</summary>
        /// <typeparam name="T">The fixture object or callback value type selected by the test.</typeparam>
        /// <param name="asset">The owned UI source whose saved or validation state is being observed.</param>
        /// <returns>The typed serialized callback.</returns>
        private static UnityEvent<T> Callback<T>(UiAuthoringAsset asset)
            => (UnityEvent<T>)asset.GetType().GetField("_onUserChanged", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(asset);

        /// <summary>Stores an authored action reference for the serialization fixture.</summary>
        [Serializable]
        private sealed class ActionReference { public UiAction GameAction; }
    }
}
