// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System.Collections.Generic;
using Geurts.GameForge.God;
using UnityEngine;
namespace Geurts.GameForge.UserInterface.Tests
{
    public sealed class UiSettingsTestCatalogue : ScriptableObject, IForgeSettingsCatalogue
    {
        public IReadOnlyList<ForgeSettingDescriptor> DescribeSettings() => new[] { new ForgeSettingDescriptor("game.test.value", "game.test", "Value", "A test value", ForgeSettingValue.Float(1)) };
    }
}