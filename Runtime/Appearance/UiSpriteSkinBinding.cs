// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Geurts.GameForge.UserInterface
{
    /// <summary>Owns reversible sprite overrides and event state for one appearance attachment.</summary>
    internal sealed class UiSpriteSkinBinding : IDisposable
    {
        private readonly VisualElement _root;
        private Func<UiSpriteSkin> _skin;
        private bool _disposed;
        private readonly Dictionary<VisualElement, OriginalStyle> _originals = new Dictionary<VisualElement, OriginalStyle>();
        private readonly HashSet<VisualElement> _visited = new HashSet<VisualElement>();
        private readonly List<VisualElement> _removed = new List<VisualElement>();
        private VisualElement _hovered;
        private VisualElement _pressed;
        private IVisualElementScheduledItem _refresh;

        /// <summary>Captures only this subtree's interaction; it never handles or stops the native action.</summary>
        internal UiSpriteSkinBinding(VisualElement root, Func<UiSpriteSkin> skin)
        {
            _root = root; _skin = skin;
            root.RegisterCallback<PointerOverEvent>(PointerOver, TrickleDown.TrickleDown);
            root.RegisterCallback<PointerOutEvent>(PointerOut, TrickleDown.TrickleDown);
            root.RegisterCallback<PointerDownEvent>(PointerDown, TrickleDown.TrickleDown);
            root.RegisterCallback<PointerUpEvent>(PointerUp, TrickleDown.TrickleDown);
            root.RegisterCallback<PointerCancelEvent>(PointerCancelled, TrickleDown.TrickleDown);
            root.RegisterCallback<PointerCaptureOutEvent>(CaptureReleased, TrickleDown.TrickleDown);
            root.RegisterCallback<KeyDownEvent>(KeyDown, TrickleDown.TrickleDown);
            root.RegisterCallback<KeyUpEvent>(KeyUp, TrickleDown.TrickleDown);
            root.RegisterCallback<FocusInEvent>(FocusIn, TrickleDown.TrickleDown);
            root.RegisterCallback<FocusOutEvent>(FocusOut, TrickleDown.TrickleDown);
            root.RegisterCallback<DetachFromPanelEvent>(Detached);
        }

        /// <summary>Refreshes current artwork and restores overrides that no longer have an assigned sprite.</summary>
        internal void Apply()
        {
            if (_disposed) return;
            var skin = _skin();
            if ((skin == null || !skin.HasArtwork) && _originals.Count == 0)
            { _refresh?.Pause(); _refresh = null; return; }
            _visited.Clear();
            if (skin != null && skin.HasArtwork)
            {
                Visit(_root, skin);
                // UI Toolkit exposes no enabled-state/hierarchy notification for arbitrary descendants.
                // A panel-owned 100ms refresh covers SetEnabled and added controls without per-frame work.
                if (_refresh == null) _refresh = _root.schedule.Execute(Apply).Every(100);
            }
            else { _refresh?.Pause(); _refresh = null; }
            _removed.Clear();
            foreach (var pair in _originals)
                if (!_visited.Contains(pair.Key)) { pair.Value.Restore(pair.Key); _removed.Add(pair.Key); }
            foreach (var element in _removed) _originals.Remove(element);
        }

        /// <summary>Applies only assigned roles, retaining original inline values for eventual restoration.</summary>
        private void Visit(VisualElement element, UiSpriteSkin skin)
        {
            var states = FindStates(element, skin, out var interaction);
            bool pressed = Contains(interaction, _pressed);
            bool hovered = Contains(interaction, _hovered);
            bool focused = Contains(interaction, element.panel?.focusController?.focusedElement as VisualElement);
            var sprite = states?.Resolve(interaction.enabledInHierarchy, pressed, hovered, focused);
            if (sprite)
            {
                _visited.Add(element);
                if (!_originals.ContainsKey(element)) _originals.Add(element, new OriginalStyle(element));
                element.style.backgroundImage = new StyleBackground(sprite);
                element.style.unityBackgroundImageTintColor = states.TintWithThemeColor ? element.resolvedStyle.backgroundColor : Color.white;
                // Explicit sprite border values override native control USS slice values while skinned.
                Vector4 border = sprite.border;
                element.style.unitySliceLeft = Mathf.RoundToInt(border.x);
                element.style.unitySliceBottom = Mathf.RoundToInt(border.y);
                element.style.unitySliceRight = Mathf.RoundToInt(border.z);
                element.style.unitySliceTop = Mathf.RoundToInt(border.w);
                element.style.unitySliceScale = 1;
            }
            for (int index = 0; index < element.hierarchy.childCount; index++) Visit(element.hierarchy[index], skin);
        }

        /// <summary>Maps native scrollbar parts before generic buttons; custom layouts may opt out per subtree.</summary>
        private UiSpriteStates FindStates(VisualElement element, UiSpriteSkin skin, out VisualElement interaction)
        {
            interaction = element;
            Scroller scroller = null;
            for (var ancestor = element; ancestor != null; ancestor = ancestor.parent)
            {
                if (ancestor.ClassListContains("ggf-no-skin")) return null;
                if (scroller == null && ancestor is Scroller found) scroller = found;
                if (ancestor == _root) break;
            }
            if (scroller != null)
            {
                var scrollbar = scroller.direction == SliderDirection.Horizontal ? skin.HorizontalScrollbar : skin.VerticalScrollbar;
                if (scrollbar == null) return null;
                if (element == scroller.lowButton) return scrollbar.BackwardButton;
                if (element == scroller.highButton) return scrollbar.ForwardButton;
                if (element.ClassListContains("unity-base-slider__tracker")) { interaction = scroller.slider; return scrollbar.Track; }
                if (element.ClassListContains("unity-base-slider__dragger")) { interaction = scroller.slider; return scrollbar.Thumb; }
                return null;
            }
            if (element is Button || element.ClassListContains("ggf-button")) return skin.Buttons;
            if (element.ClassListContains("ggf-border") && (skin.Borders?.HasArtwork ?? false)) return skin.Borders;
            if (element.ClassListContains("ggf-panel")) return skin.Panels;
            return null;
        }

        /// <summary>Checks descendant state without querying names or asset paths.</summary>
        private static bool Contains(VisualElement owner, VisualElement value) => value != null && (owner == value || owner.Contains(value));
        /// <summary>Records the deepest pointer target and refreshes ancestor artwork.</summary>
        private void PointerOver(PointerOverEvent change) { _hovered = change.target as VisualElement; Apply(); }
        /// <summary>Clears pointer hover after leaving its current target.</summary>
        private void PointerOut(PointerOutEvent change) { if (_hovered == change.target) _hovered = null; Apply(); }
        /// <summary>Shows a primary-pointer press while leaving native activation untouched.</summary>
        private void PointerDown(PointerDownEvent change) { if (change.button == 0) { _pressed = change.target as VisualElement; Apply(); } }
        /// <summary>Releases a primary-pointer press.</summary>
        private void PointerUp(PointerUpEvent change) { if (change.button == 0) { _pressed = null; Apply(); } }
        /// <summary>Clears an interrupted pointer gesture.</summary>
        private void PointerCancelled(PointerCancelEvent change) { _pressed = null; Apply(); }
        /// <summary>Clears drag state when the native control releases pointer capture.</summary>
        private void CaptureReleased(PointerCaptureOutEvent change) { _pressed = null; Apply(); }
        /// <summary>Shows a held standard keyboard activation.</summary>
        private void KeyDown(KeyDownEvent change) { if (change.keyCode == KeyCode.Space || change.keyCode == KeyCode.Return || change.keyCode == KeyCode.KeypadEnter) { _pressed = change.target as VisualElement; Apply(); } }
        /// <summary>Releases standard keyboard activation.</summary>
        private void KeyUp(KeyUpEvent change) { if (change.keyCode == KeyCode.Space || change.keyCode == KeyCode.Return || change.keyCode == KeyCode.KeypadEnter) { _pressed = null; Apply(); } }
        /// <summary>Refreshes focus artwork after native focus changes.</summary>
        private void FocusIn(FocusInEvent change) { Apply(); }
        /// <summary>Prevents a held activation from surviving focus loss.</summary>
        private void FocusOut(FocusOutEvent change) { _pressed = null; Apply(); }
        /// <summary>Clears transient interaction on subtree removal; the panel scheduler pauses while detached.</summary>
        private void Detached(DetachFromPanelEvent change) { if (change.target == _root) { _hovered = null; _pressed = null; } }

        /// <summary>Restores original inline artwork/slicing and removes every callback and scheduled refresh.</summary>
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _refresh?.Pause(); _refresh = null;
            _root.UnregisterCallback<PointerOverEvent>(PointerOver, TrickleDown.TrickleDown);
            _root.UnregisterCallback<PointerOutEvent>(PointerOut, TrickleDown.TrickleDown);
            _root.UnregisterCallback<PointerDownEvent>(PointerDown, TrickleDown.TrickleDown);
            _root.UnregisterCallback<PointerUpEvent>(PointerUp, TrickleDown.TrickleDown);
            _root.UnregisterCallback<PointerCancelEvent>(PointerCancelled, TrickleDown.TrickleDown);
            _root.UnregisterCallback<PointerCaptureOutEvent>(CaptureReleased, TrickleDown.TrickleDown);
            _root.UnregisterCallback<KeyDownEvent>(KeyDown, TrickleDown.TrickleDown);
            _root.UnregisterCallback<KeyUpEvent>(KeyUp, TrickleDown.TrickleDown);
            _root.UnregisterCallback<FocusInEvent>(FocusIn, TrickleDown.TrickleDown);
            _root.UnregisterCallback<FocusOutEvent>(FocusOut, TrickleDown.TrickleDown);
            _root.UnregisterCallback<DetachFromPanelEvent>(Detached);
            foreach (var pair in _originals) pair.Value.Restore(pair.Key);
            _originals.Clear(); _visited.Clear(); _removed.Clear(); _hovered = null; _pressed = null;
            _skin = null;
        }

        /// <summary>Captures only properties owned by sprite skinning so colour/font and layout updates survive cleanup.</summary>
        private sealed class OriginalStyle
        {
            private readonly StyleBackground _image;
            private readonly StyleColor _tint;
            private readonly StyleInt _left, _right, _top, _bottom;
            private readonly StyleFloat _scale;
            /// <summary>Retains inline values, including unset keywords that defer to the stylesheet cascade.</summary>
            internal OriginalStyle(VisualElement element)
            { var style = element.style; _image = style.backgroundImage; _tint = style.unityBackgroundImageTintColor; _left = style.unitySliceLeft; _right = style.unitySliceRight; _top = style.unitySliceTop; _bottom = style.unitySliceBottom; _scale = style.unitySliceScale; }
            /// <summary>Releases sprite ownership without clearing unrelated semantic appearance or layout.</summary>
            internal void Restore(VisualElement element)
            { var style = element.style; style.backgroundImage = _image; style.unityBackgroundImageTintColor = _tint; style.unitySliceLeft = _left; style.unitySliceRight = _right; style.unitySliceTop = _top; style.unitySliceBottom = _bottom; style.unitySliceScale = _scale; }
        }
    }
}
