// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;

namespace Geurts.GameForge.UserInterface
{
    /// <summary>Serialized player-only appearance section of the package's shared preferences envelope.</summary>
    [Serializable]
    public sealed class UiAppearancePreferences
    {
        public List<UiThemeSelection> Themes = new List<UiThemeSelection>();
    }

    /// <summary>Approved option identities for one developer theme. It contains no colors, fonts or asset references.</summary>
    [Serializable]
    public sealed class UiThemeSelection
    {
        public string ThemeId;
        public List<UiColorSelection> Colors = new List<UiColorSelection>();
        public List<UiFontSelection> Fonts = new List<UiFontSelection>();
    }

    /// <summary>A saved color role selection, resolved against current developer permissions on every restore.</summary>
    [Serializable]
    public sealed class UiColorSelection
    {
        public UI_COLOR_ROLE Role;
        public string ChoiceId;
    }

    /// <summary>A saved font role selection, resolved only to an approved imported font asset.</summary>
    [Serializable]
    public sealed class UiFontSelection
    {
        public UI_FONT_ROLE Role;
        public string ChoiceId;
    }
}
