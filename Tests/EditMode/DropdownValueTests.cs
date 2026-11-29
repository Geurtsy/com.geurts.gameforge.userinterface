// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Events;

namespace Geurts.GameForge.UserInterface.Tests
{
    /// <summary>Exercises Dropdown Value behavior with isolated inputs and owned fixture cleanup.</summary>
    public sealed class DropdownValueTests
    {
        /// <summary>Invalid authoring fails before an incomplete dropdown view can be used.</summary>
        /// <param name="kind">Caller-supplied int input selecting the kind for this operation.</param>
        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        public void InvalidChoicesRejectTheViewClearly(int kind)
        {
            string[][] choices = { null, Array.Empty<string>(), new[] { " " }, new[] { "High", "High" }, new[] { "High", null } };
            var screen = ScriptableObject.CreateInstance<ScreenAsset>();
            try
            {
                screen.ConfigureControls("dropdown", null, null, null, true, new[] { Dropdown(choices[kind], "High") });
                Assert.That(Assert.Throws<InvalidOperationException>(() => screen.ToDefinition().Create()).Message, Does.Contain("nonempty, unique choices"));
            }
            finally { UnityEngine.Object.DestroyImmediate(screen); }
        }

        /// <summary>Local defaults use exact authored choice identities.</summary>
        [Test]
        public void LocalDefaultMustMatchChoiceExactly()
        {
            var screen = ScriptableObject.CreateInstance<ScreenAsset>();
            try
            {
                screen.ConfigureControls("dropdown", null, null, null, true, new[] { Dropdown(new[] { "High", "Low" }, "high") });
                Assert.That(Assert.Throws<InvalidOperationException>(() => screen.ToDefinition().Create()).Message, Does.Contain("default included"));
            }
            finally { UnityEngine.Object.DestroyImmediate(screen); }
        }

        /// <summary>Conflicting existing element types produce an actionable failure.</summary>
        [Test]
        public void ExistingWrongControlTypeFailsInsteadOfAddingDuplicate()
        {
            var screen = ScriptableObject.CreateInstance<ScreenAsset>();
            try
            {
                var binding = Dropdown(new[] { "High" }, "High"); binding.ElementName = "menu-title";
                screen.ConfigureControls("dropdown", null, null, null, true, new[] { binding });
                Assert.That(Assert.Throws<InvalidOperationException>(() => screen.ToDefinition().Create()).Message, Does.Contain("DropdownField").And.Contain("Label"));
            }
            finally { UnityEngine.Object.DestroyImmediate(screen); }
        }

        /// <summary>Failed construction and native-object destruction release the owned managed subscription.</summary>
        /// <param name="destroyChannel">Caller-supplied bool input selecting the destroy channel for this operation.</param>
        [TestCase(false)]
        [TestCase(true)]
        public void FactoryFailureAndDestroyedChannelReleaseOwnedSubscriptions(bool destroyChannel)
        {
            var value = ScriptableObject.CreateInstance<UiStringValue>(); value.ConfigureDefault("High");
            var screen = ScriptableObject.CreateInstance<ScreenAsset>();
            try
            {
                var binding = Dropdown(new[] { "High", "Low" }, "High"); binding.DropdownValue = value;
                screen.ConfigureControls("dropdown", null, null, null, true, destroyChannel ? new[] { binding } : new[] { binding, binding });
                var state = typeof(UiStringValue).GetField("_state", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(value);
                var callbacks = state.GetType().GetField("ValueChanged", BindingFlags.Instance | BindingFlags.NonPublic);
                var definition = screen.ToDefinition();
                if (destroyChannel)
                {
                    var view = definition.Create(); Assert.That(callbacks.GetValue(state), Is.Not.Null);
                    UnityEngine.Object.DestroyImmediate(value); definition.Release(view);
                }
                else Assert.Throws<InvalidOperationException>(() => definition.Create());
                Assert.That(callbacks.GetValue(state), Is.Null);
            }
            finally { UnityEngine.Object.DestroyImmediate(screen); if (value) UnityEngine.Object.DestroyImmediate(value); }
        }

        /// <summary>Only actual user changes notify game listeners; invalid calls preserve current state.</summary>
        [Test]
        public void StringHydrationAndResetAreSilentAndNullChangesAreRejected()
        {
            var value = ScriptableObject.CreateInstance<UiStringValue>();
            try
            {
                value.ConfigureDefault("High"); int syncs = 0, users = 0;
                value.ValueChanged += _ => syncs++; value.UserChanged += _ => users++;
                value.SetValue("Low"); value.SubmitValue("Low");
                Assert.That(syncs, Is.EqualTo(1)); Assert.That(users, Is.Zero);
                value.SubmitValue("Medium"); value.ResetValue();
                Assert.That(value.Value, Is.EqualTo("High")); Assert.That(syncs, Is.EqualTo(3)); Assert.That(users, Is.EqualTo(1));
                Assert.Throws<ArgumentNullException>(() => value.ConfigureDefault(null));
                Assert.Throws<ArgumentNullException>(() => value.SetValue(null));
                Assert.Throws<ArgumentNullException>(() => value.SubmitValue(null));
                Assert.That(value.DefaultValue, Is.EqualTo("High")); Assert.That(value.Value, Is.EqualTo("High"));
            }
            finally { UnityEngine.Object.DestroyImmediate(value); }
        }

        /// <summary>A retained channel resets before new listeners subscribe in the next Play session.</summary>
        [Test]
        public void NewSessionResetsStringStateBeforeTheFirstSubscription()
        {
            var value = ScriptableObject.CreateInstance<UiStringValue>();
            try
            {
                value.ConfigureDefault("High"); value.SetValue("Low"); int oldCalls = 0, calls = 0;
                value.UserChanged += _ => oldCalls++;
                typeof(UiStringValue).Assembly.GetType("Geurts.GameForge.UserInterface.UiValueSession")
                    .GetMethod("BeginSession", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
                value.UserChanged += _ => calls++;
                Assert.That(value.Value, Is.EqualTo("High")); value.SubmitValue("Medium");
                Assert.That(calls, Is.EqualTo(1)); Assert.That(oldCalls, Is.Zero);
            }
            finally { UnityEngine.Object.DestroyImmediate(value); }
        }

        /// <summary>A captured callback cannot outlive a listener rebind or disable operation.</summary>
        [Test]
        public void RebindingStringListenerRejectsCapturedOldCallbacks()
        {
            var first = ScriptableObject.CreateInstance<UiStringValue>();
            var second = ScriptableObject.CreateInstance<UiStringValue>();
            var owner = new GameObject("String listener rebind");
            try
            {
                var listener = owner.AddComponent<UiStringValueListener>();
                first.UserChanged += _ => listener.Configure(second);
                int calls = 0;
                ((UnityEvent<string>)typeof(UiStringValueListener).GetField("_onUserChanged", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(listener)).AddListener(_ => calls++);
                listener.Configure(first); first.SubmitValue("old"); Assert.That(calls, Is.Zero);
                second.SubmitValue("current"); Assert.That(calls, Is.EqualTo(1));
                listener.enabled = false; second.SubmitValue("disabled"); Assert.That(calls, Is.EqualTo(1));
            }
            finally { UnityEngine.Object.DestroyImmediate(owner); UnityEngine.Object.DestroyImmediate(first); UnityEngine.Object.DestroyImmediate(second); }
        }

        /// <summary>Creates a dropdown binding with explicit choices and an authored starting selection.</summary>
        /// <param name="choices">The supported choices presented by the control.</param>
        /// <param name="initial">The initial dropdown selection.</param>
        /// <returns>The dropdown control definition for the fixture.</returns>
        private static UiControlBinding Dropdown(string[] choices, string initial) => new UiControlBinding
        { Kind = UI_CONTROL_KIND.DROPDOWN, ElementName = "quality", DropdownChoices = choices, DropdownDefault = initial };
    }
}
