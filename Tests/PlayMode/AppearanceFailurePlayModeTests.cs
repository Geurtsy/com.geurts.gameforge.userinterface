// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections;
using System.IO;
using System.Text.RegularExpressions;
using Geurts.GameForge.God;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Geurts.GameForge.UserInterface.Tests
{
    /// <summary>Verifies the real appearance dropdown on a runtime panel without opening a native Editor window.</summary>
    public sealed class AppearanceFailurePlayModeTests
    {
        /// <summary>A failed save restores the previous choice and visible dropdown value on an attached runtime panel.</summary>
        [UnityTest]
        public IEnumerator SaveFailureKeepsPreviousActiveChoiceAndDropdownValue()
        {
            string obstruction = Path.Combine(Path.GetTempPath(), "ForgeUiAppearanceFailure-" + Guid.NewGuid().ToString("N"));
            var theme = ScriptableObject.CreateInstance<UiTheme>();
            var panel = ScriptableObject.CreateInstance<PanelSettings>();
            var owner = new GameObject("Appearance save failure runtime panel");
            try
            {
                theme.Configure("save-failure", new[] { new UiColorRole(UI_COLOR_ROLE.ACCENT, Color.blue, true, new UiColorChoice("approved-red", "Red", Color.red)) }, Array.Empty<UiFontRole>());
                using (var service = new UiAppearanceService(theme, new BrickSettingsStore(obstruction)))
                using (var view = new AppearanceView(service, () => { }))
                {
                    File.WriteAllText(obstruction, "A file obstructs creation of the owned test settings directory.");
                    var document = owner.AddComponent<UIDocument>(); document.panelSettings = panel;
                    document.rootVisualElement.Add(view.Root);
                    yield return null;
                    var dropdown = view.Root.Q<DropdownField>("appearance-color-accent");
                    Assert.That(dropdown.panel, Is.Not.Null);
                    LogAssert.Expect(LogType.Warning, new Regex("Appearance save failed"));
                    dropdown.value = "Red";
                    Assert.That(service.GetColor(UI_COLOR_ROLE.ACCENT), Is.EqualTo(Color.blue));
                    Assert.That(dropdown.value, Is.EqualTo("Default"));
                    StringAssert.Contains("save failed", view.Root.Q<Label>("appearance-status").text);
                    Assert.That(service.LastError, Is.Not.Empty);
                }
            }
            finally
            {
                UnityEngine.Object.Destroy(owner); UnityEngine.Object.Destroy(panel); UnityEngine.Object.Destroy(theme);
                if (File.Exists(obstruction)) File.Delete(obstruction);
            }
            yield return null;
        }
    }
}
