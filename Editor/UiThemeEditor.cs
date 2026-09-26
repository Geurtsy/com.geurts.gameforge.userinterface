// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using UnityEditor;

namespace Geurts.GameForge.UserInterface.Editor
{
    [CustomEditor(typeof(UiTheme)), CanEditMultipleObjects]
    internal sealed class UiThemeEditor : UiAuthoringEditor { }
}
