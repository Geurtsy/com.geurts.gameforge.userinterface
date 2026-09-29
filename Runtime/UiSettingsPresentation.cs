// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Geurts.GameForge.UserInterface
{
    /// <summary>Shared layout treatment; colors and fonts remain owned by the host's existing Appearance service.</summary>
    internal static class UiSettingsPresentation
    {
        internal static IDisposable Attach(VisualElement root, UiAppearanceService appearance)
        {
            root.AddToClassList("ggf-panel"); root.AddToClassList("ggf-border");
            root.RegisterCallback<AttachToPanelEvent>(_ => { if (root.parent != null && root.parent.ClassListContains("geurts-ui-popup")) root.parent.style.opacity = 1; });
            var controls = Resources.Load<StyleSheet>("GeurtsUi/Controls"); if (controls != null) root.styleSheets.Add(controls);
            var layout = Resources.Load<StyleSheet>("GeurtsUi/Settings"); if (layout != null) root.styleSheets.Add(layout);
            Decorate(root); return appearance?.Attach(root);
        }
        internal static void Decorate(VisualElement root)
        { root.Query<Button>().ForEach(button => button.AddToClassList("ggf-button")); }
    }
}
