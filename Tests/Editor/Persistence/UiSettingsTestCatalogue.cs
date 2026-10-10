// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System.Collections.Generic;
using Geurts.GameForge.God;
using UnityEngine;
namespace Geurts.GameForge.UserInterface.Tests
{
    /// <summary>Exercises Ui Settings Test Catalogue behavior with isolated inputs and owned fixture cleanup.</summary>
    public sealed class UiSettingsTestCatalogue : ScriptableObject, IForgeSettingsCatalogue
    {
        /// <summary>Returns the provider&apos;s current setting descriptors without applying player values.</summary>
        /// <returns>The IReadOnlyList&lt;ForgeSettingDescriptor&gt; result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public IReadOnlyList<ForgeSettingDescriptor> DescribeSettings() => new[] { new ForgeSettingDescriptor("game.test.value", "game.test", "Value", "A test value", ForgeSettingValue.Float(1)) };
    }
}