// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Events;

namespace Geurts.GameForge.UserInterface.Tests
{
    /// <summary>Exercises Control Value behavior with isolated inputs and owned fixture cleanup.</summary>
    public sealed class ControlValueTests
    {
        /// <summary>Asserts non Finite Channel Values Fail Without Changing Runtime Or Default using isolated fixture state.</summary>
        /// <param name="invalid">Caller-supplied float input selecting the invalid for this operation.</param>
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        [TestCase(float.NegativeInfinity)]
        public void NonFiniteChannelValuesFailWithoutChangingRuntimeOrDefault(float invalid)
        {
            var value = ScriptableObject.CreateInstance<UiFloatValue>();
            try
            {
                value.ConfigureDefault(.25f); value.SetValue(.75f);
                int calls = 0; value.ValueChanged += _ => calls++; value.UserChanged += _ => calls++;
                Assert.Throws<ArgumentOutOfRangeException>(() => value.ConfigureDefault(invalid));
                Assert.Throws<ArgumentOutOfRangeException>(() => value.SetValue(invalid));
                Assert.Throws<ArgumentOutOfRangeException>(() => value.SubmitValue(invalid));
                Assert.That(value.DefaultValue, Is.EqualTo(.25f)); Assert.That(value.Value, Is.EqualTo(.75f));
                Assert.That(calls, Is.Zero);
            }
            finally { UnityEngine.Object.DestroyImmediate(value); }
        }

        /// <summary>Asserts invalid Authored Slider Rejects View using isolated fixture state.</summary>
        /// <param name="minimum">Caller-supplied float input selecting the minimum for this operation.</param>
        /// <param name="maximum">Caller-supplied float input selecting the maximum for this operation.</param>
        /// <param name="initial">Caller-supplied float input selecting the initial for this operation.</param>
        [TestCase(float.NaN, 1, 0)]
        [TestCase(0, float.PositiveInfinity, 0)]
        [TestCase(1, 1, 1)]
        [TestCase(2, 1, 1)]
        [TestCase(0, 1, float.NaN)]
        [TestCase(0, 1, 2)]
        public void InvalidAuthoredSliderRejectsView(float minimum, float maximum, float initial)
        {
            var screen = ScriptableObject.CreateInstance<ScreenAsset>();
            try
            {
                screen.ConfigureControls("test", null, null, null, true, new[]
                { new UiControlBinding { Kind = UI_CONTROL_KIND.SLIDER, ElementName = "slider", SliderMinimum = minimum, SliderMaximum = maximum, SliderDefault = initial } });
                var error = Assert.Throws<InvalidOperationException>(() => screen.ToDefinition().Create());
                Assert.That(error.Message, Does.Contain("Slider slider").And.Contain("finite"));
            }
            finally { UnityEngine.Object.DestroyImmediate(screen); }
        }

        /// <summary>Asserts existing Wrong Type Is Rejected Instead Of Generating Duplicate Name using isolated fixture state.</summary>
        [Test]
        public void ExistingWrongTypeIsRejectedInsteadOfGeneratingDuplicateName()
        {
            var screen = ScriptableObject.CreateInstance<ScreenAsset>();
            try
            {
                screen.ConfigureControls("test", null, null, null, true, new[]
                { new UiControlBinding { Kind = UI_CONTROL_KIND.TOGGLE, ElementName = "menu-title" } });
                var error = Assert.Throws<InvalidOperationException>(() => screen.ToDefinition().Create());
                Assert.That(error.Message, Does.Contain("menu-title").And.Contain("Toggle").And.Contain("Label"));
            }
            finally { UnityEngine.Object.DestroyImmediate(screen); }
        }

        /// <summary>Asserts failed View Creation Removes Only Its Own Channel Subscription using isolated fixture state.</summary>
        /// <param name="duplicate">Caller-supplied bool input selecting the duplicate for this operation.</param>
        [TestCase(false)]
        [TestCase(true)]
        public void FailedViewCreationRemovesOnlyItsOwnChannelSubscription(bool duplicate)
        {
            var value = ScriptableObject.CreateInstance<UiBoolValue>();
            var screen = ScriptableObject.CreateInstance<ScreenAsset>();
            try
            {
                int existingCalls = 0;
                value.ValueChanged += _ => existingCalls++;
                screen.ConfigureControls("test", null, null, null, true, new[]
                {
                    new UiControlBinding { Kind = UI_CONTROL_KIND.TOGGLE, ElementName = "toggle", ToggleValue = value },
                    new UiControlBinding { Kind = UI_CONTROL_KIND.SLIDER, ElementName = duplicate ? "toggle" : "invalid", SliderMaximum = float.NaN }
                });
                var error = Assert.Throws<InvalidOperationException>(() => screen.ToDefinition().Create());
                Assert.That(error.Message, Does.Contain(duplicate ? "Duplicate control" : "finite limits"));
                var state = typeof(UiBoolValue).GetField("_state", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(value);
                var callbacks = (Delegate)state.GetType().GetField("ValueChanged", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(state);
                Assert.That(callbacks.GetInvocationList().Length, Is.EqualTo(1));
                value.SetValue(true); Assert.That(existingCalls, Is.EqualTo(1));
            }
            finally { UnityEngine.Object.DestroyImmediate(screen); UnityEngine.Object.DestroyImmediate(value); }
        }

        /// <summary>Asserts authored Defaults Refresh Only Values Not Explicitly Set By The Game using isolated fixture state.</summary>
        [Test]
        public void AuthoredDefaultsRefreshOnlyValuesNotExplicitlySetByTheGame()
        {
            var value = ScriptableObject.CreateInstance<UiFloatValue>();
            try
            {
                int userChanges = 0, syncs = 0;
                value.UserChanged += _ => userChanges++; value.ValueChanged += _ => syncs++;
                value.ConfigureDefault(.2f);
                Assert.That(value.Value, Is.EqualTo(.2f));
                value.SetValue(.8f); value.ConfigureDefault(.4f);
                Assert.That(value.Value, Is.EqualTo(.8f)); Assert.That(value.DefaultValue, Is.EqualTo(.4f));
                value.ResetValue(); Assert.That(value.Value, Is.EqualTo(.4f));
                value.ConfigureDefault(.6f); Assert.That(value.Value, Is.EqualTo(.6f));
                Assert.That(userChanges, Is.Zero); Assert.That(syncs, Is.EqualTo(4));
            }
            finally { UnityEngine.Object.DestroyImmediate(value); }
        }

        /// <summary>Asserts view Release Unsubscribes After The Channel Unity Object Was Destroyed using isolated fixture state.</summary>
        [Test]
        public void ViewReleaseUnsubscribesAfterTheChannelUnityObjectWasDestroyed()
        {
            var value = ScriptableObject.CreateInstance<UiBoolValue>();
            var screen = ScriptableObject.CreateInstance<ScreenAsset>();
            try
            {
                screen.ConfigureControls("test", null, null, null, true, new[]
                { new UiControlBinding { Kind = UI_CONTROL_KIND.TOGGLE, ElementName = "toggle", ToggleValue = value } });
                var definition = screen.ToDefinition();
                var view = definition.Create();
                var state = typeof(UiBoolValue).GetField("_state", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(value);
                var field = state.GetType().GetField("ValueChanged", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(field.GetValue(state), Is.Not.Null);
                UnityEngine.Object.DestroyImmediate(value);
                definition.Release(view);
                Assert.That(field.GetValue(state), Is.Null);
            }
            finally { UnityEngine.Object.DestroyImmediate(screen); if (value) UnityEngine.Object.DestroyImmediate(value); }
        }

        /// <summary>Asserts new Play Generation Resets Retained State Before Registering New Listeners using isolated fixture state.</summary>
        [Test]
        public void NewPlayGenerationResetsRetainedStateBeforeRegisteringNewListeners()
        {
            var boolean = ScriptableObject.CreateInstance<UiBoolValue>();
            var number = ScriptableObject.CreateInstance<UiFloatValue>();
            try
            {
                boolean.ConfigureDefault(false); number.ConfigureDefault(.25f);
                boolean.SetValue(true); number.SetValue(.8f);
                int retiredCalls = 0, currentCalls = 0;
                boolean.ValueChanged += _ => retiredCalls++; number.UserChanged += _ => retiredCalls++;
                var session = typeof(UiBoolValue).Assembly.GetType("Geurts.GameForge.UserInterface.UiValueSession");
                session.GetMethod("BeginSession", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
                // Subscribe before the first Value read, as scene OnEnable normally does.
                boolean.ValueChanged += _ => currentCalls++; number.UserChanged += _ => currentCalls++;
                Assert.That(boolean.Value, Is.False); Assert.That(number.Value, Is.EqualTo(.25f));
                boolean.SetValue(true); number.SubmitValue(.5f);
                Assert.That(retiredCalls, Is.Zero); Assert.That(currentCalls, Is.EqualTo(2));
            }
            finally { UnityEngine.Object.DestroyImmediate(boolean); UnityEngine.Object.DestroyImmediate(number); }
        }

        /// <summary>Asserts rebinding Typed Listeners During Dispatch Rejects Retired Callbacks using isolated fixture state.</summary>
        /// <param name="sameChannel">Caller-supplied bool input selecting the same channel for this operation.</param>
        [TestCase(false)]
        [TestCase(true)]
        public void RebindingTypedListenersDuringDispatchRejectsRetiredCallbacks(bool sameChannel)
        {
            var boolean = ScriptableObject.CreateInstance<UiBoolValue>();
            var nextBoolean = ScriptableObject.CreateInstance<UiBoolValue>();
            var number = ScriptableObject.CreateInstance<UiFloatValue>();
            var nextNumber = ScriptableObject.CreateInstance<UiFloatValue>();
            var owner = new GameObject("Typed listener rebind test");
            try
            {
                var booleanListener = owner.AddComponent<UiBoolValueListener>();
                var numberListener = owner.AddComponent<UiFloatValueListener>();
                bool booleanRebound = false, numberRebound = false;
                boolean.UserChanged += _ =>
                {
                    if (booleanRebound) return;
                    booleanRebound = true; booleanListener.Configure(sameChannel ? boolean : nextBoolean);
                };
                number.UserChanged += _ =>
                {
                    if (numberRebound) return;
                    numberRebound = true; numberListener.Configure(sameChannel ? number : nextNumber);
                };
                int booleanCalls = 0, numberCalls = 0;
                ((UnityEvent<bool>)typeof(UiBoolValueListener).GetField("_onUserChanged", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(booleanListener))
                    .AddListener(_ => booleanCalls++);
                ((UnityEvent<float>)typeof(UiFloatValueListener).GetField("_onUserChanged", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(numberListener))
                    .AddListener(_ => numberCalls++);
                booleanListener.Configure(boolean); numberListener.Configure(number);
                boolean.SubmitValue(true); number.SubmitValue(.25f);
                Assert.That(booleanCalls, Is.Zero); Assert.That(numberCalls, Is.Zero);
                (sameChannel ? boolean : nextBoolean).SubmitValue(!sameChannel);
                (sameChannel ? number : nextNumber).SubmitValue(.5f);
                Assert.That(booleanCalls, Is.EqualTo(1)); Assert.That(numberCalls, Is.EqualTo(1));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(owner);
                UnityEngine.Object.DestroyImmediate(boolean); UnityEngine.Object.DestroyImmediate(nextBoolean);
                UnityEngine.Object.DestroyImmediate(number); UnityEngine.Object.DestroyImmediate(nextNumber);
            }
        }
    }
}
