// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using UnityEditor;

namespace Geurts.GameForge.UserInterface.Editor
{
    [CustomEditor(typeof(UiTheme)), CanEditMultipleObjects]
    internal sealed class UiThemeEditor : UiAuthoringEditor { }
}
