// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using Geurts.GameForge.God;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Geurts.GameForge.UserInterface
{
    /// <summary>Stable semantic color roles shared by built-in and consumer-authored UI.</summary>
    public enum UI_COLOR_ROLE { SURFACE, PANEL, CONTROL, TEXT, MUTED, ACCENT, ON_ACCENT, BORDER, FOCUS, WARNING, ERROR }

    /// <summary>Stable text roles; a null developer font retains the existing stylesheet and panel font cascade.</summary>
    public enum UI_FONT_ROLE { HEADING, BODY, BUTTON }

    /// <summary>A developer-approved, stable-id color choice. Player preferences store only its id.</summary>
    [Serializable]
    public sealed class UiColorChoice
    {
        [SerializeField, Required, Tooltip("Stable saved identity. Do not reuse an old identity for a different choice.")]
        private string _id;
        [SerializeField, Required, Tooltip("The readable choice shown in Appearance.")]
        private string _label;
        [SerializeField, Tooltip("The exact color approved for this role.")]
        private Color _color = Color.white;
        public string Id => _id;
        public string Label => _label;
        public Color Color => _color;

        /// <summary>Creates a developer-approved color choice without touching preferences.</summary>
        public UiColorChoice(string id, string label, Color color) { _id = id; _label = label; _color = color; }
    }

    /// <summary>A developer-approved font asset; fonts are never found from the operating system.</summary>
    [Serializable]
    public sealed class UiFontChoice
    {
        [SerializeField, Required, Tooltip("Stable saved identity. Keep this unchanged when renaming its label.")]
        private string _id;
        [SerializeField, Required, Tooltip("The readable font choice shown in Appearance.")]
        private string _label;
        [SerializeField, Required, Tooltip("An imported font asset approved for this role and included in the build.")]
        private Font _font;
        public string Id => _id;
        public string Label => _label;
        public Font Font => _font;

        /// <summary>Creates a developer-approved font choice without enumerating or loading other fonts.</summary>
        public UiFontChoice(string id, string label, Font font) { _id = id; _label = label; _font = font; }
    }

    /// <summary>Developer defaults and the closed list of player choices for one color role.</summary>
    [Serializable]
    public sealed class UiColorRole
    {
        [SerializeField, Tooltip("Semantic role used by all participating UI trees.")]
        private UI_COLOR_ROLE _role;
        [SerializeField, Tooltip("Developer default. Selecting Default always follows this current value.")]
        private Color _defaultColor;
        [SerializeField, Tooltip("Allow the player to select only from the approved choices below.")]
        private bool _playerSelectable;
        [SerializeField, ShowIf(nameof(_playerSelectable)), ListDrawerSettings(ShowFoldout = true, DefaultExpandedState = true), Tooltip("Exactly the additional choices approved for this role. Default is always available.")]
        private UiColorChoice[] _choices = Array.Empty<UiColorChoice>();
        public UI_COLOR_ROLE Role => _role;
        public Color DefaultColor => _defaultColor;
        public bool PlayerSelectable => _playerSelectable;
        public IReadOnlyList<UiColorChoice> Choices => _choices ?? Array.Empty<UiColorChoice>();

        /// <summary>Defines a color role for authoring or an isolated test. Player selection never calls this constructor.</summary>
        public UiColorRole(UI_COLOR_ROLE role, Color defaultColor, bool playerSelectable = false, params UiColorChoice[] choices)
        { _role = role; _defaultColor = defaultColor; _playerSelectable = playerSelectable; _choices = choices ?? Array.Empty<UiColorChoice>(); }
    }

    /// <summary>Developer font default and the closed list of approved assets for one text role.</summary>
    [Serializable]
    public sealed class UiFontRole
    {
        [SerializeField, Tooltip("Semantic text role used by all participating UI trees.")]
        private UI_FONT_ROLE _role;
        [SerializeField, Tooltip("Developer font asset. Leave empty to use the existing stylesheet and panel font cascade.")]
        private Font _defaultFont;
        [SerializeField, Tooltip("Allow the player to select only from the approved font assets below.")]
        private bool _playerSelectable;
        [SerializeField, ShowIf(nameof(_playerSelectable)), ListDrawerSettings(ShowFoldout = true, DefaultExpandedState = true), Tooltip("Exactly the additional fonts approved for this role. Default is always available.")]
        private UiFontChoice[] _choices = Array.Empty<UiFontChoice>();
        public UI_FONT_ROLE Role => _role;
        public Font DefaultFont => _defaultFont;
        public bool PlayerSelectable => _playerSelectable;
        public IReadOnlyList<UiFontChoice> Choices => _choices ?? Array.Empty<UiFontChoice>();

        /// <summary>Defines a font role for authoring or an isolated test.</summary>
        public UiFontRole(UI_FONT_ROLE role, Font defaultFont = null, bool playerSelectable = false, params UiFontChoice[] choices)
        { _role = role; _defaultFont = defaultFont; _playerSelectable = playerSelectable; _choices = choices ?? Array.Empty<UiFontChoice>(); }
    }

    /// <summary>Shared developer-authored appearance. Runtime player choices never mutate this asset.</summary>
    [CreateAssetMenu(menuName = "Geurts Game Forge/User Interface/Theme", fileName = "DATA_UserInterface_SharedTheme")]
    public sealed class UiTheme : UiAuthoringAsset
    {
        [ForgeSection("Identity"), BoxGroup("Identity/Values", false), SerializeField, Required, Tooltip("Stable preference scope. Use a unique id per theme; changing it intentionally starts fresh player choices.")]
        private string _themeId = Guid.NewGuid().ToString("N");
        [ForgeSection("Colors"), BoxGroup("Colors/Values", false), SerializeField, ListDrawerSettings(ShowFoldout = true, DefaultExpandedState = true), Tooltip("One entry per semantic color role. Duplicates are invalid and use safe framework defaults.")]
        private UiColorRole[] _colors = CreateDefaultColors();
        [ForgeSection("Fonts"), BoxGroup("Fonts/Values", false), SerializeField, ListDrawerSettings(ShowFoldout = true, DefaultExpandedState = true), Tooltip("One entry for Heading, Body and Button. Imported Font assets remain developer-owned.")]
        private UiFontRole[] _fonts = { new UiFontRole(UI_FONT_ROLE.HEADING), new UiFontRole(UI_FONT_ROLE.BODY), new UiFontRole(UI_FONT_ROLE.BUTTON) };

        [ForgeSection("Sprite skin"), BoxGroup("Sprite skin/Values", false), SerializeField, Tooltip("Optional shared game-owned artwork. Drag Sprite assets into the state slots; empty slots retain existing styles. Borders use the sprite's Sprite Editor slicing.")]
        private UiSpriteSkin _spriteSkin = new UiSpriteSkin();

        /// <summary>Optional artwork shared by every menu attached to this theme; player choices never mutate it.</summary>
        public UiSpriteSkin SpriteSkin => _spriteSkin;

        /// <summary>Replaces optional typed sprite configuration and refreshes attached views without changing colours, fonts or preferences.</summary>
        public void ConfigureSpriteSkin(UiSpriteSkin spriteSkin)
        {
            _spriteSkin = spriteSkin;
            NotifyChanged();
        }

        public string ThemeId => _themeId;
        public IReadOnlyList<UiColorRole> Colors => _colors ?? Array.Empty<UiColorRole>();
        public IReadOnlyList<UiFontRole> Fonts => _fonts ?? Array.Empty<UiFontRole>();
        [ShowInInspector, ReadOnly, ForgeSection("Validation"), BoxGroup("Validation/Values", false)]
        public string ValidationSummary => string.Join("\n", ValidateConfiguration());

        /// <summary>Replaces authored theme data explicitly and notifies open UI. Never use for player preferences.</summary>
        /// <param name="themeId">Stable preference scope.</param>
        /// <param name="colors">Developer color role definitions.</param>
        /// <param name="fonts">Developer font role definitions.</param>
        public void Configure(string themeId, UiColorRole[] colors, UiFontRole[] fonts)
        {
            if (!ValidId(themeId)) throw new ArgumentException("Use a nonempty stable theme id with letters, digits, dots, underscores or hyphens.", nameof(themeId));
            _themeId = themeId;
            _colors = colors == null ? Array.Empty<UiColorRole>() : (UiColorRole[])colors.Clone();
            _fonts = fonts == null ? Array.Empty<UiFontRole>() : (UiFontRole[])fonts.Clone();
            NotifyChanged();
        }

        /// <summary>Returns the unique authored color role, or null when missing/ambiguous.</summary>
        /// <param name="role">Caller-supplied UI_COLOR_ROLE input selecting the role for this operation.</param>
        /// <returns>The UiColorRole result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public UiColorRole FindColor(UI_COLOR_ROLE role)
        {
            UiColorRole match = null;
            if (_colors == null) return null;
            foreach (var item in _colors) if (item != null && item.Role == role) { if (match != null) return null; match = item; }
            return match;
        }

        /// <summary>Returns the unique authored font role, or null when missing/ambiguous.</summary>
        /// <param name="role">Caller-supplied UI_FONT_ROLE input selecting the role for this operation.</param>
        /// <returns>The UiFontRole result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public UiFontRole FindFont(UI_FONT_ROLE role)
        {
            UiFontRole match = null;
            if (_fonts == null) return null;
            foreach (var item in _fonts) if (item != null && item.Role == role) { if (match != null) return null; match = item; }
            return match;
        }

        /// <summary>Reports actionable configuration problems without changing authored data.</summary>
        /// <returns>The IReadOnlyList&lt;string&gt; result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public IReadOnlyList<string> ValidateConfiguration()
        {
            var errors = new List<string>();
            if (!ValidId(_themeId)) errors.Add("Set a stable, nonempty Theme Id using letters, digits, dots, underscores or hyphens.");
            foreach (UI_COLOR_ROLE role in Enum.GetValues(typeof(UI_COLOR_ROLE)))
            {
                var definition = FindColor(role);
                if (definition == null) { errors.Add("Provide exactly one color definition for " + role + "."); continue; }
                var ids = new HashSet<string>(StringComparer.Ordinal);
                var labels = new HashSet<string>(StringComparer.Ordinal);
                if (!Finite(definition.DefaultColor)) errors.Add(role + ": default color must be finite.");
                foreach (var choice in definition.Choices)
                    if (choice == null || !ValidId(choice.Id) || !ids.Add(choice.Id) || string.IsNullOrWhiteSpace(choice.Label) || choice.Label == "Default" || !labels.Add(choice.Label) || !Finite(choice.Color))
                        errors.Add(role + ": choices need unique stable ids, unique nonempty labels and finite colors.");
            }
            foreach (UI_FONT_ROLE role in Enum.GetValues(typeof(UI_FONT_ROLE)))
            {
                var definition = FindFont(role);
                if (definition == null) { errors.Add("Provide exactly one font definition for " + role + "."); continue; }
                var ids = new HashSet<string>(StringComparer.Ordinal);
                var labels = new HashSet<string>(StringComparer.Ordinal);
                foreach (var choice in definition.Choices)
                    if (choice == null || !ValidId(choice.Id) || !ids.Add(choice.Id) || string.IsNullOrWhiteSpace(choice.Label) || choice.Label == "Default" || !labels.Add(choice.Label) || !choice.Font)
                        errors.Add(role + ": choices need unique stable ids, unique nonempty labels and an imported Font asset.");
            }
            return errors;
        }

        /// <summary>Validates the existing identifier format used for theme and choice persistence.</summary>
        /// <param name="value">The identifier to check.</param>
        /// <returns>Whether the identifier is nonempty and uses the supported bounded format.</returns>
        internal static bool ValidId(string value)
        {
            if (string.IsNullOrWhiteSpace(value) || value.Length > 96) return false;
            foreach (char character in value) if (!(character >= 'a' && character <= 'z') && !(character >= 'A' && character <= 'Z') && !(character >= '0' && character <= '9') && character != '.' && character != '_' && character != '-') return false;
            return true;
        }

        /// <summary>Checks all developer-authored color channels for finite values.</summary>
        /// <param name="color">The candidate default or selectable color.</param>
        /// <returns>Whether the color contains only finite components.</returns>
        internal static bool Finite(Color color) => Finite(color.r) && Finite(color.g) && Finite(color.b) && Finite(color.a);
        /// <summary>Checks one authored color channel for a finite numeric value.</summary>
        /// <param name="value">The channel value to check.</param>
        /// <returns>Whether the channel is neither infinite nor undefined.</returns>
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        /// <summary>Resolves the built-in color for a known semantic role.</summary>
        /// <param name="role">The semantic color role.</param>
        /// <returns>The framework default when no valid authored default is available.</returns>
        internal static Color DefaultColor(UI_COLOR_ROLE role)
        {
            switch (role)
            {
                case UI_COLOR_ROLE.SURFACE: return new Color32(24, 29, 38, 255);
                case UI_COLOR_ROLE.PANEL: return new Color32(36, 43, 56, 255);
                case UI_COLOR_ROLE.CONTROL: return new Color32(49, 59, 75, 255);
                case UI_COLOR_ROLE.TEXT: return new Color32(242, 245, 250, 255);
                case UI_COLOR_ROLE.MUTED: return new Color32(189, 199, 216, 255);
                case UI_COLOR_ROLE.ACCENT: return new Color32(151, 194, 247, 255);
                case UI_COLOR_ROLE.ON_ACCENT: return new Color32(18, 32, 51, 255);
                case UI_COLOR_ROLE.BORDER: return new Color32(109, 127, 151, 255);
                case UI_COLOR_ROLE.FOCUS: return new Color32(255, 225, 131, 255);
                case UI_COLOR_ROLE.WARNING: return new Color32(255, 226, 146, 255);
                case UI_COLOR_ROLE.ERROR: return new Color32(255, 159, 159, 255);
                default: throw new ArgumentOutOfRangeException(nameof(role));
            }
        }

        /// <summary>Creates the framework defaults for every semantic color role.</summary>
        /// <returns>One independently configurable default definition per color role.</returns>
        private static UiColorRole[] CreateDefaultColors()
        {
            var roles = (UI_COLOR_ROLE[])Enum.GetValues(typeof(UI_COLOR_ROLE));
            var result = new UiColorRole[roles.Length];
            for (int i = 0; i < roles.Length; i++) result[i] = new UiColorRole(roles[i], DefaultColor(roles[i]));
            return result;
        }
    }
}
