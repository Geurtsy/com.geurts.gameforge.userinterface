// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using Geurts.GameForge.UserInterface;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;
namespace Geurts.GameForge.Examples.Tests
{
    /// <summary>Exercises runtime views, authored action dispatch, navigation and callback ownership.</summary>
    public sealed class UiIntegrationRecipeTests
    {
        /// <summary>Verifies view release removes the action callback and preserves unrelated host content.</summary>
        [Test] public void ActionNavigatesAndDisposeReleasesOnlyOwnedViews()
        {
            var action = ScriptableObject.CreateInstance<UiAction>(); var host = new VisualElement(); var retained = new Label("Retained"); host.Add(retained);
            try
            {
                var flow = new GameMenuConnection(host, action);
                Assert.That(flow.Navigator.CurrentId, Is.EqualTo("main_menu"));
                Assert.That(flow.Navigator.CurrentView.Q<Button>("continue_button"), Is.Not.Null);
                action.Invoke(); Assert.That(flow.Navigator.CurrentId, Is.EqualTo("gameplay_menu"));
                Assert.That(flow.Navigator.Back(), Is.True); Assert.That(flow.Navigator.CurrentId, Is.EqualTo("main_menu"));
                flow.Dispose(); flow.Dispose(); Assert.That(flow.Navigator.IsDisposed, Is.True);
                Assert.DoesNotThrow(action.Invoke); Assert.That(host.Contains(retained), Is.True);
                Assert.That(host.childCount, Is.EqualTo(1));
            }
            finally { Object.DestroyImmediate(action); }
        }
    }
}
