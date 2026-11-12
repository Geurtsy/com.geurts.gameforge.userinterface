// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using Geurts.GameForge.God;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Geurts.GameForge.UserInterface
{
    /// <summary>Optional game-owned artwork for one control, with normal-art fallback for missing states.</summary>
    [Serializable]
    public sealed class UiSpriteStates
    {
        [SerializeField, Tooltip("Default artwork. Empty states fall back to this sprite; leave all empty to retain existing styles.")]
        private Sprite _normal;
        [SerializeField, Tooltip("Artwork while the pointer is over the control.")]
        private Sprite _hover;
        [SerializeField, Tooltip("Artwork while the primary pointer or keyboard activation is held.")]
        private Sprite _pressed;
        [SerializeField, Tooltip("Artwork while the control has keyboard/navigation focus.")]
        private Sprite _focused;
        [SerializeField, Tooltip("Artwork while this control or an ancestor is disabled.")]
        private Sprite _disabled;
        [SerializeField, Tooltip("Tint artwork with its existing semantic background colour. Off preserves the sprite's original colours.")]
        private bool _tintWithThemeColor;

        public bool HasArtwork => _normal || _hover || _pressed || _focused || _disabled;
        public bool TintWithThemeColor => _tintWithThemeColor;

        /// <summary>Creates an empty optional state set for Unity serialization and Inspector authoring.</summary>
        public UiSpriteStates() { }

        /// <summary>Defines typed artwork without loading assets or changing their ownership.</summary>
        public UiSpriteStates(Sprite normal, Sprite hover = null, Sprite pressed = null, Sprite focused = null, Sprite disabled = null, bool tintWithThemeColor = false)
        { _normal = normal; _hover = hover; _pressed = pressed; _focused = focused; _disabled = disabled; _tintWithThemeColor = tintWithThemeColor; }

        /// <summary>Resolves disabled, pressed, hover, focus, then normal artwork; missing states use normal.</summary>
        public Sprite Resolve(bool enabled, bool pressed, bool hover, bool focused)
        {
            Sprite selected = !enabled ? _disabled : pressed ? _pressed : hover ? _hover : focused ? _focused : _normal;
            return selected ? selected : _normal;
        }
    }

    /// <summary>Artwork for one native scrollbar orientation; dimensions and scrolling remain layout-owned.</summary>
    [Serializable]
    public sealed class UiScrollbarSprites
    {
        [SerializeField, Tooltip("Track behind the movable thumb.")]
        private UiSpriteStates _track = new UiSpriteStates();
        [SerializeField, Tooltip("Movable scroll thumb, including hover, drag, focus and disabled states.")]
        private UiSpriteStates _thumb = new UiSpriteStates();
        [SerializeField, Tooltip("Left arrow for horizontal scrollbars; up arrow for vertical scrollbars.")]
        private UiSpriteStates _backwardButton = new UiSpriteStates();
        [SerializeField, Tooltip("Right arrow for horizontal scrollbars; down arrow for vertical scrollbars.")]
        private UiSpriteStates _forwardButton = new UiSpriteStates();
        public UiSpriteStates Track => _track;
        public UiSpriteStates Thumb => _thumb;
        public UiSpriteStates BackwardButton => _backwardButton;
        public UiSpriteStates ForwardButton => _forwardButton;
        public bool HasArtwork => (_track?.HasArtwork ?? false) || (_thumb?.HasArtwork ?? false) || (_backwardButton?.HasArtwork ?? false) || (_forwardButton?.HasArtwork ?? false);

        /// <summary>Creates empty optional scrollbar artwork for Inspector authoring.</summary>
        public UiScrollbarSprites() { }
        /// <summary>Connects game-owned artwork to native scrollbar parts without changing layout.</summary>
        public UiScrollbarSprites(UiSpriteStates track, UiSpriteStates thumb, UiSpriteStates backwardButton = null, UiSpriteStates forwardButton = null)
        { _track = track; _thumb = thumb; _backwardButton = backwardButton; _forwardButton = forwardButton; }
    }

    /// <summary>Shared optional sprite skin embedded in a Theme; all references remain authored, game-owned assets.</summary>
    [Serializable]
    public sealed class UiSpriteSkin
    {
        [FoldoutGroup("Buttons"), SerializeField, Tooltip("Artwork for buttons across attached menus, Settings and Appearance views.")]
        private UiSpriteStates _buttons = new UiSpriteStates();
        [FoldoutGroup("Panels"), SerializeField, Tooltip("Panel background or nine-sliced frame, applied to ggf-panel elements.")]
        private UiSpriteStates _panels = new UiSpriteStates();
        [FoldoutGroup("Borders"), SerializeField, Tooltip("Frame artwork on ggf-border elements. Takes precedence over panel artwork on the same element; use a transparent-centre sprite for a frame.")]
        private UiSpriteStates _borders = new UiSpriteStates();
        [FoldoutGroup("Horizontal scrollbar"), SerializeField, Tooltip("Artwork for native horizontal ScrollView and Scroller controls.")]
        private UiScrollbarSprites _horizontalScrollbar = new UiScrollbarSprites();
        [FoldoutGroup("Vertical scrollbar"), SerializeField, Tooltip("Artwork for native vertical ScrollView and Scroller controls.")]
        private UiScrollbarSprites _verticalScrollbar = new UiScrollbarSprites();
        public UiSpriteStates Buttons => _buttons;
        public UiSpriteStates Panels => _panels;
        public UiSpriteStates Borders => _borders;
        public UiScrollbarSprites HorizontalScrollbar => _horizontalScrollbar;
        public UiScrollbarSprites VerticalScrollbar => _verticalScrollbar;
        public bool HasArtwork => (_buttons?.HasArtwork ?? false) || (_panels?.HasArtwork ?? false) || (_borders?.HasArtwork ?? false) || (_horizontalScrollbar?.HasArtwork ?? false) || (_verticalScrollbar?.HasArtwork ?? false);

        /// <summary>Creates an empty optional skin for normal Inspector authoring.</summary>
        public UiSpriteSkin() { }
        /// <summary>Composes typed state definitions for an explicit code extension using the same runtime binding as the Inspector.</summary>
        public UiSpriteSkin(UiSpriteStates buttons, UiSpriteStates panels = null, UiSpriteStates borders = null, UiScrollbarSprites horizontalScrollbar = null, UiScrollbarSprites verticalScrollbar = null)
        { _buttons = buttons; _panels = panels; _borders = borders; _horizontalScrollbar = horizontalScrollbar; _verticalScrollbar = verticalScrollbar; }
    }
}
