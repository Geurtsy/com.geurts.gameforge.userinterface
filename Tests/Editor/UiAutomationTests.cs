// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System.Linq;
using Geurts.GameForge.God.Editor;
using Geurts.GameForge.UserInterface.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Geurts.GameForge.UserInterface.Tests
{
    /// <summary>Checks that UI automation covers listener source references while keeping native presentation and component state unchanged.</summary>
    public sealed class UiAutomationTests
    {
        /// <summary>Verifies listener Inspection Keeps Exact Source Targets Without Creating Views Or Changing Components.</summary>
        [Test]
        public void ListenerInspectionKeepsExactSourceTargetsWithoutCreatingViewsOrChangingComponents()
        {
            var owner = new GameObject("Listener inspection");
            try
            {
                Object[] listeners = { owner.AddComponent<UiActionListener>(), owner.AddComponent<UiBoolValueListener>(), owner.AddComponent<UiFloatValueListener>(), owner.AddComponent<UiStringValueListener>() };
                var before = listeners.Select(value => EditorJsonUtility.ToJson(value)).ToArray();
                var results = new UiAutomationProvider().Inspect(listeners).ToArray();
                var checkedSources = results.Where(value => value.State == FORGE_AUTHORING_STATE.CHECKED).ToArray();
                Assert.That(checkedSources.Length, Is.EqualTo(4));
                Assert.That(results.Count(value => value.State == FORGE_AUTHORING_STATE.NOT_CHECKED), Is.EqualTo(4));
                Assert.That(checkedSources.SelectMany(value => value.Findings).Select(value => value.Target.PropertyPath), Is.EquivalentTo(new[] { "_action", "_value", "_value", "_value" }));
                Assert.That(listeners.Select(value => EditorJsonUtility.ToJson(value)), Is.EqualTo(before));
            }
            finally { Object.DestroyImmediate(owner); }
        }
    }
}
