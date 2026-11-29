// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Geurts.GameForge.UserInterface
{
    /// <summary>Shared layout treatment; colors and fonts remain owned by the host's existing Appearance service.</summary>
    internal static class UiSettingsPresentation
    {
        /// <summary>Styles an owned Settings tree and attaches it to the supplied appearance service.</summary>
        /// <param name="root">The owned Settings tree.</param>
        /// <param name="appearance">The shared Appearance provider, when available.</param>
        /// <returns>The appearance attachment to release with the view, when created.</returns>
        internal static IDisposable Attach(VisualElement root, UiAppearanceService appearance)
        {
            root.AddToClassList("ggf-panel"); root.AddToClassList("ggf-border");
            root.RegisterCallback<AttachToPanelEvent>(_ => { if (root.parent != null && root.parent.ClassListContains("geurts-ui-popup")) root.parent.style.opacity = 1; });
            var controls = Resources.Load<StyleSheet>("GeurtsUi/Controls"); if (controls != null) root.styleSheets.Add(controls);
            var layout = Resources.Load<StyleSheet>("GeurtsUi/Settings"); if (layout != null) root.styleSheets.Add(layout);
            Decorate(root); return appearance?.Attach(root);
        }
        /// <summary>Marks native buttons in this Settings tree for the shared button style.</summary>
        /// <param name="root">The Settings subtree to decorate.</param>
        internal static void Decorate(VisualElement root)
        { root.Query<Button>().ForEach(button => button.AddToClassList("ggf-button")); }
    }
}
