// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using UnityEngine;

namespace Geurts.GameForge.UserInterface.Tests
{
    /// <summary>Test-owned source asset used to verify real Unity serialization and exact save boundaries.</summary>
    public sealed class UiPersistenceTestAsset : UiAuthoringAsset
    {
        [SerializeField, Tooltip("Test-authored value written through Unity serialization.")]
        private string _value;
        [SerializeField, Tooltip("Reference used to test rejection of temporary or scene-only targets.")]
        private UnityEngine.Object _reference;

        public string Value { get => _value; set => _value = value; }
        public UnityEngine.Object Reference { get => _reference; set => _reference = value; }

        /// <summary>Invokes the inherited validation notification to test its thread-safe queue.</summary>
        public void RequestValidation() { base.OnValidate(); }
    }
}
