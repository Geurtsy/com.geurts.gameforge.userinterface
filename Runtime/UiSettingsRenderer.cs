// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using Geurts.GameForge.God;
using UnityEngine;

namespace Geurts.GameForge.UserInterface
{
    /// <summary>Explicit project-owned structured renderer. Place an authored instance in Resources for build inclusion and discovery.</summary>
    public abstract class UiSettingsRenderer : ScriptableObject
    {
        public abstract string Codec { get; }
        /// <summary>Creates a view whose edits call Stage and whose hydration is silent.</summary>
        /// <param name="definition">Immutable metadata governing the value.</param>
        /// <param name="stage">Callback that stages a proposal without applying its effect.</param>
        /// <returns>The create result described above.</returns>
        public abstract IUiSettingsStructuredView Create(ForgeSettingDescriptor definition, Action<ForgeSettingValue> stage);
    }
}
