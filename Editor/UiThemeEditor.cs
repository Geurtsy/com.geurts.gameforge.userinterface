// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using UnityEditor;

namespace Geurts.GameForge.UserInterface.Editor
{
    /// <summary>Provides themed source authoring and local Help for shared colours, fonts and optional sprite artwork.</summary>
    [CustomEditor(typeof(UiTheme)), CanEditMultipleObjects]
    internal sealed class UiThemeEditor : UiAuthoringEditor
    {
        protected override string AuthoringHelp => "Assign this Theme to your Menu. In Sprite skin, expand Buttons, Panels, Borders or either scrollbar and drag game-owned Sprite assets into the state slots. All artwork is optional: missing states use Normal, and no matching sprite retains the existing style. Set nine-slice borders in the Sprite Editor. Original artwork colours are preserved unless Tint With Theme Color is enabled. Borders take precedence over panel artwork on the same element; use a transparent-centre sprite for a frame. Custom layouts can opt a subtree out with ggf-no-skin. Colours, fonts and player choices still use the existing theme roles. Save/Undo uses normal source authoring; no game artwork or consumer package is acquired automatically.";
    }
}
