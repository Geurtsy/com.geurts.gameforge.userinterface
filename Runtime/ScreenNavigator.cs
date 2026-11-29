// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Geurts.GameForge.UserInterface
{
    /// <summary>
    /// Owns screen history and modal pop-ups inside one UI Toolkit container. Use on Unity's main thread.
    /// Native controls retain their mouse and keyboard behavior; modal Tab navigation stays within the top pop-up.
    /// </summary>
    public sealed class ScreenNavigator : IDisposable
    {
        private readonly Dictionary<string, ScreenDefinition> _definitions = new Dictionary<string, ScreenDefinition>(StringComparer.Ordinal);
        private readonly List<Entry> _screens = new List<Entry>();
        private readonly List<Entry> _popups = new List<Entry>();
        private readonly VisualElement _root;
        private readonly VisualElement _screensRoot;
        private readonly VisualElement _popupsRoot;
        private readonly int _maximumDepth;
        private VisualElement _panelRoot;
        private VisualElement _returnFocus;
        private IVisualElementScheduledItem _focusWork;
        private int _focusGeneration;
        private int _focusEventGeneration;
        private bool _transitioning;
        private bool _disposeRequested;
        private bool _redirectingFocus;

        /// <summary>Raised after a committed change. Reentrant mutations throw; subscriber failures do not roll back a committed change.</summary>
        public event Action Changed;

        /// <summary>The top pop-up identity, otherwise the current screen identity, or null when empty.</summary>
        public string CurrentId => Top?.Definition.Id;

        /// <summary>The current consumer-created visual tree, or null when empty. The navigator owns its lifetime.</summary>
        public VisualElement CurrentView => Top?.Content;

        /// <summary>The number of open screens, including hidden history entries.</summary>
        public int ScreenCount => _screens.Count;

        /// <summary>The number of open modal pop-ups.</summary>
        public int PopupCount => _popups.Count;

        /// <summary>Whether a screen or popup identity is present, including hidden history.</summary>
        /// <param name="id">Stable identity selecting the requested owner, definition or authored route; existing saved identities are retained.</param>
        /// <returns>True when the requested condition or operation succeeds; otherwise false according to the owning operation&apos;s status.</returns>
        public bool Contains(string id)
        {
            foreach (var entry in _screens) if (entry.Definition.Id == id) return true;
            foreach (var entry in _popups) if (entry.Definition.Id == id) return true;
            return false;
        }

        /// <summary>Whether owned trees and subscriptions have been released.</summary>
        public bool IsDisposed { get; private set; }
        internal bool HasAttachedPanel => _root.panel != null;

        // A source-asset preview refresh recreates views, but must retain screen history and popup layers.
        // This snapshot is transient and deliberately contains no visual trees or serialized state.
        /// <summary>Captures screen and pop-up identifiers in stack order for transient view recreation.</summary>
        /// <returns>The ordered navigation history without its visual elements.</returns>
        internal NavigationSnapshot CaptureSnapshot()
        {
            CheckReady();
            var screens = new string[_screens.Count];
            var popups = new string[_popups.Count];
            for (int index = 0; index < screens.Length; index++) screens[index] = _screens[index].Definition.Id;
            for (int index = 0; index < popups.Length; index++) popups[index] = _popups[index].Definition.Id;
            return new NavigationSnapshot(screens, popups);
        }

        /// <summary>Carries the screen and pop-up identities required to recreate a preview navigation stack.</summary>
        internal sealed class NavigationSnapshot
        {
            internal readonly string[] Screens;
            internal readonly string[] Popups;
            /// <summary>Retains the ordered identifier arrays for a navigation snapshot.</summary>
            /// <param name="screens">Screen identities from oldest to newest.</param>
            /// <param name="popups">Modal identities from oldest to newest.</param>
            internal NavigationSnapshot(string[] screens, string[] popups) { Screens = screens; Popups = popups; }
        }

        private Entry Top => _popups.Count > 0 ? _popups[_popups.Count - 1] : _screens.Count > 0 ? _screens[_screens.Count - 1] : null;

        /// <summary>Adds an owned visual subtree without removing or restyling the container's existing children.</summary>
        /// <param name="container">Consumer-owned UI Toolkit container.</param>
        /// <param name="maximumDepth">Maximum combined screen and pop-up count; must be positive.</param>
        public ScreenNavigator(VisualElement container, int maximumDepth = 32)
        {
            if (container == null) throw new ArgumentNullException(nameof(container));
            if (maximumDepth < 1) throw new ArgumentOutOfRangeException(nameof(maximumDepth));
            _maximumDepth = maximumDepth;
            _root = new VisualElement { name = "geurts-ui-navigation", pickingMode = PickingMode.Ignore };
            _root.AddToClassList("geurts-ui-navigation");
            _root.style.flexGrow = 1;
            _screensRoot = new VisualElement { name = "geurts-ui-screens", pickingMode = PickingMode.Ignore };
            _screensRoot.style.flexGrow = 1;
            _popupsRoot = new VisualElement { name = "geurts-ui-popups", pickingMode = PickingMode.Ignore };
            FillOverlay(_popupsRoot);
            _root.Add(_screensRoot);
            _root.Add(_popupsRoot);
            _root.RegisterCallback<NavigationCancelEvent>(OnCancel);
            _root.RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
            _root.RegisterCallback<AttachToPanelEvent>(OnAttached);
            _root.RegisterCallback<DetachFromPanelEvent>(OnDetached);
            container.Add(_root);
            HookPanel();
        }

        /// <summary>Registers a definition without creating its visual tree. Duplicate identities throw.</summary>
        /// <param name="definition">Definition to register.</param>
        public void Register(ScreenDefinition definition)
        {
            CheckReady();
            if (definition == null) throw new ArgumentNullException(nameof(definition));
            if (_definitions.ContainsKey(definition.Id)) throw new ArgumentException($"Screen '{definition.Id}' is already registered.", nameof(definition));
            _definitions.Add(definition.Id, definition);
        }

        /// <summary>Removes an unused definition. Close or clear all instances of this identity before unregistering it.</summary>
        /// <param name="id">Registered case-sensitive identity.</param>
        /// <returns>Whether a definition was removed.</returns>
        public bool Unregister(string id)
        {
            CheckReady();
            if (id == null || !_definitions.ContainsKey(id)) return false;
            foreach (Entry entry in _screens)
                if (entry.Definition.Id == id) throw new InvalidOperationException($"Screen '{id}' still has an open view.");
            foreach (Entry entry in _popups)
                if (entry.Definition.Id == id) throw new InvalidOperationException($"Screen '{id}' still has an open view.");
            return _definitions.Remove(id);
        }

        // Optional providers can disappear below an unrelated popup. Retire only their own views and definition.
        /// <summary>Withdraws every view of one provider-owned definition and restores focus when the top view changes.</summary>
        /// <param name="id">The registered screen or pop-up identity.</param>
        internal void Withdraw(string id)
        {
            CheckReady();
            if (id == null || !_definitions.ContainsKey(id)) return;
            _transitioning = true;
            try
            {
                Entry previous = Top;
                var retired = new List<Entry>();
                foreach (var stack in new[] { _popups, _screens })
                    for (int index = stack.Count - 1; index >= 0; index--)
                    {
                        var entry = stack[index];
                        if (entry.Definition.Id != id) continue;
                        stack.RemoveAt(index); entry.Wrapper.RemoveFromHierarchy(); retired.Add(entry);
                    }
                _definitions.Remove(id);
                RefreshVisibility();
                if (!ReferenceEquals(previous, Top))
                {
                    CancelFocusWork();
                    if (Top == null) RestoreOutsideFocus(); else FocusTop(true);
                }
                List<Exception> failures = null;
                foreach (var entry in retired) ReleaseEntry(entry, ref failures);
                if (retired.Count > 0) NotifyChanged(ref failures);
                ThrowFailures(failures);
            }
            finally { EndTransition(); }
        }

        /// <summary>Pushes a new screen and hides the previous screen. The factory runs before any existing view changes.</summary>
        /// <param name="id">Registered case-sensitive identity.</param>
        /// <returns>False for an unknown identity, a full stack, or an open pop-up. Invalid factory output throws.</returns>
        public bool Open(string id) => OpenInternal(id, false);

        /// <summary>
        /// Replaces all screen history and pop-ups with one screen. The factory is validated before existing views change.
        /// This explicit operation can replace nondismissible views and works at the depth limit.
        /// </summary>
        /// <param name="id">Registered case-sensitive identity.</param>
        /// <returns>False for an unknown identity. A failing factory leaves existing views intact.</returns>
        public bool Replace(string id) => OpenInternal(id, false, true);

        /// <summary>Pushes a modal pop-up, preserving the visible underlying view and its focus for restoration.</summary>
        /// <param name="id">Registered case-sensitive identity.</param>
        /// <returns>False for an unknown identity or full stack. A pop-up may also open above an empty screen stack.</returns>
        public bool OpenPopup(string id) => OpenInternal(id, true);

        /// <summary>Closes the top view when it is dismissible. A nondismissible pop-up blocks navigation to underlying screens.</summary>
        /// <returns>Whether a view was closed.</returns>
        public bool Back() => CloseInternal(true);

        /// <summary>Programmatically closes the top view, including a nondismissible view.</summary>
        /// <returns>Whether a view was closed.</returns>
        public bool Close() => CloseInternal(false);

        /// <summary>Closes all views and restores the focus held before the first view opened. Definitions remain registered.</summary>
        public void Clear()
        {
            CheckReady();
            if (Top == null) return;
            _transitioning = true;
            try
            {
                List<Exception> failures = ClearEntries();
                RestoreOutsideFocus();
                NotifyChanged(ref failures);
                ThrowFailures(failures);
            }
            finally { EndTransition(); }
        }

        /// <summary>Releases owned subscriptions and removes only the owned subtree. Repeated calls are harmless.</summary>
        public void Dispose()
        {
            if (IsDisposed) return;
            if (_transitioning)
            {
                _disposeRequested = true;
                return;
            }
            IsDisposed = true;
            UnhookPanel();
            List<Exception> failures = ClearEntries();
            _root.UnregisterCallback<NavigationCancelEvent>(OnCancel);
            _root.UnregisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
            _root.UnregisterCallback<AttachToPanelEvent>(OnAttached);
            _root.UnregisterCallback<DetachFromPanelEvent>(OnDetached);
            if (!_root.resourcesReleased) _root.RemoveFromHierarchy();
            _definitions.Clear();
            Changed = null;
            RestoreOutsideFocus();
            ThrowFailures(failures);
        }

        /// <summary>Validates a fresh view and commits its push, modal open or history replacement.</summary>
        /// <param name="id">The registered identity to open.</param>
        /// <param name="popup">Whether the new view is modal.</param>
        /// <param name="replace">Whether to replace existing navigation entries.</param>
        /// <returns>Whether the requested transition was admitted and completed.</returns>
        private bool OpenInternal(string id, bool popup, bool replace = false)
        {
            CheckReady();
            if (id == null || !_definitions.TryGetValue(id, out ScreenDefinition definition)) return false;
            if (!replace && (ScreenCount + PopupCount >= _maximumDepth || (!popup && PopupCount > 0))) return false;
            _transitioning = true;
            try
            {
                VisualElement content = definition.Create();
                if (content == null || content.parent != null || content.panel != null || ReferenceEquals(content, _root) || content.Contains(_root))
                    throw new InvalidOperationException($"Screen '{id}' must create a fresh, unattached visual element.");
                Entry previous = Top;
                VisualElement focused = _root.focusController?.focusedElement as VisualElement;
                if (previous == null) _returnFocus = focused;
                else if (IsWithin(previous.Wrapper, focused)) previous.SavedFocus = focused;
                var wrapper = new VisualElement { name = popup ? "geurts-ui-popup" : "geurts-ui-screen", focusable = true, tabIndex = -1 };
                wrapper.AddToClassList(popup ? "geurts-ui-popup" : "geurts-ui-screen");
                if (popup) FillOverlay(wrapper);
                else wrapper.style.flexGrow = 1;
                wrapper.Add(content);
                var entry = new Entry(definition, wrapper, content);
                List<Entry> retired = null;
                if (replace)
                {
                    retired = new List<Entry>(_popups.Count + _screens.Count);
                    for (int i = _popups.Count - 1; i >= 0; i--) retired.Add(_popups[i]);
                    for (int i = _screens.Count - 1; i >= 0; i--) retired.Add(_screens[i]);
                    CancelFocusWork();
                    _popups.Clear();
                    _screens.Clear();
                    _popupsRoot.Clear();
                    _screensRoot.Clear();
                }
                (popup ? _popups : _screens).Add(entry);
                (popup ? _popupsRoot : _screensRoot).Add(wrapper);
                RefreshVisibility();
                FocusTop(false);
                List<Exception> failures = null;
                if (retired != null)
                    foreach (Entry oldEntry in retired) ReleaseEntry(oldEntry, ref failures);
                NotifyChanged(ref failures);
                ThrowFailures(failures);
                return true;
            }
            finally { EndTransition(); }
        }

        /// <summary>Closes the top view and restores focus, respecting the caller's dismissibility requirement.</summary>
        /// <param name="requireDismissible">Whether a nondismissible view should receive an exit request first.</param>
        /// <returns>Whether the top view was closed.</returns>
        private bool CloseInternal(bool requireDismissible)
        {
            CheckReady();
            Entry entry = Top;
            if (entry == null) return false;
            if (requireDismissible && !entry.Definition.Dismissible) { entry.Definition.RequestDismiss?.Invoke(); return false; }
            _transitioning = true;
            try
            {
                CancelFocusWork();
                List<Entry> stack = _popups.Count > 0 ? _popups : _screens;
                stack.RemoveAt(stack.Count - 1);
                entry.Wrapper.RemoveFromHierarchy();
                RefreshVisibility();
                if (Top == null) RestoreOutsideFocus();
                else FocusTop(true);
                List<Exception> failures = null;
                ReleaseEntry(entry, ref failures);
                NotifyChanged(ref failures);
                ThrowFailures(failures);
                return true;
            }
            finally { EndTransition(); }
        }

        /// <summary>Rejects navigation mutations during an active transition or after disposal.</summary>
        private void CheckReady()
        {
            if (IsDisposed) throw new ObjectDisposedException(nameof(ScreenNavigator));
            if (_transitioning) throw new InvalidOperationException("Screen navigation cannot be mutated during a factory, focus callback, or Changed callback.");
        }

        /// <summary>Leaves the mutation guard and settles any disposal requested during a transition.</summary>
        private void EndTransition()
        {
            _transitioning = false;
            if (_disposeRequested) Dispose();
        }

        /// <summary>Shows the newest screen and enables input only for the topmost screen or modal.</summary>
        private void RefreshVisibility()
        {
            Entry top = Top;
            for (int i = 0; i < _screens.Count; i++)
            {
                Entry screen = _screens[i];
                screen.Wrapper.style.display = i == _screens.Count - 1 ? DisplayStyle.Flex : DisplayStyle.None;
                screen.Wrapper.SetEnabled(ReferenceEquals(screen, top));
            }
            foreach (Entry popup in _popups) popup.Wrapper.SetEnabled(ReferenceEquals(popup, top));
        }

        /// <summary>Detaches owned stacks and releases their callbacks in reverse order.</summary>
        /// <returns>The callback failures collected during cleanup, when present.</returns>
        private List<Exception> ClearEntries()
        {
            CancelFocusWork();
            Entry[] popups = _popups.ToArray();
            Entry[] screens = _screens.ToArray();
            _popups.Clear();
            _screens.Clear();
            // Panel Renderer releases the old tree before notifying us of a native reload.
            // Its hierarchy is already gone, but each consumer binding still needs cleanup.
            if (!_popupsRoot.resourcesReleased) _popupsRoot.Clear();
            if (!_screensRoot.resourcesReleased) _screensRoot.Clear();
            List<Exception> failures = null;
            for (int i = popups.Length - 1; i >= 0; i--) ReleaseEntry(popups[i], ref failures);
            for (int i = screens.Length - 1; i >= 0; i--) ReleaseEntry(screens[i], ref failures);
            return failures;
        }

        /// <summary>Releases a navigation entry's consumer binding while retaining any callback error for reporting.</summary>
        /// <param name="entry">The detached view entry.</param>
        /// <param name="failures">The accumulated consumer callback failures.</param>
        private static void ReleaseEntry(Entry entry, ref List<Exception> failures)
        {
            try { entry.Definition.Release?.Invoke(entry.Content); }
            catch (Exception exception) { (failures ??= new List<Exception>()).Add(exception); }
        }

        /// <summary>Notifies observers after a committed transition and accumulates callback failures.</summary>
        /// <param name="failures">The accumulated consumer callback failures.</param>
        private void NotifyChanged(ref List<Exception> failures)
        {
            if (Changed == null) return;
            foreach (Action callback in Changed.GetInvocationList())
            {
                if (_disposeRequested) break;
                try { callback(); }
                catch (Exception exception) { (failures ??= new List<Exception>()).Add(exception); }
            }
        }

        /// <summary>Reports collected callback failures after navigation has settled.</summary>
        /// <param name="failures">The collected failures, when present.</param>
        private static void ThrowFailures(List<Exception> failures)
        {
            if (failures != null) throw new AggregateException("UI navigation completed, but one or more consumer callbacks failed.", failures);
        }

        /// <summary>Stretches an overlay element across the navigator's content area.</summary>
        /// <param name="element">The overlay or modal wrapper.</param>
        private static void FillOverlay(VisualElement element)
        {
            element.style.position = Position.Absolute;
            element.style.left = 0;
            element.style.top = 0;
            element.style.right = 0;
            element.style.bottom = 0;
        }

        /// <summary>Routes native Cancel to the active navigation stack and contains that input within the view.</summary>
        /// <param name="evt">The UI Toolkit cancel event.</param>
        private void OnCancel(NavigationCancelEvent evt)
        {
            if (_transitioning || IsDisposed || Top == null) return;
            // Even a nondismissible top view consumes cancel, so it cannot dismiss a surrounding UI.
            try { Back(); }
            finally { evt.StopPropagation(); }
        }

        /// <summary>Wraps Tab focus inside the top modal using the native focus ring.</summary>
        /// <param name="evt">The keyboard event reported for the active control.</param>
        private void OnKeyDown(KeyDownEvent evt)
        {
            if (_transitioning || IsDisposed || PopupCount == 0 || evt.keyCode != KeyCode.Tab || evt.ctrlKey || evt.altKey || evt.commandKey) return;
            Entry top = Top;
            // Keyboard events retain the actual focused leaf. focusedElement is retargeted to the
            // outer composite (for example Slider), which cannot identify its inline text input.
            var focused = evt.target as VisualElement;
            if (!IsWithin(top.Wrapper, focused)) focused = null;
            var direction = evt.shiftKey ? VisualElementFocusChangeDirection.left : VisualElementFocusChangeDirection.right;
            var next = top.FocusRing.GetNextFocusable(focused, direction) as VisualElement;
            // A delegating composite at the boundary can end the native sequence; restart it to wrap.
            next ??= top.FocusRing.GetNextFocusable(null, direction) as VisualElement;
            (next ?? top.Wrapper).Focus();
            evt.StopImmediatePropagation();
        }

        /// <summary>Connects the current panel and restores the top view's focus after attachment.</summary>
        /// <param name="evt">The panel attachment event.</param>
        private void OnAttached(AttachToPanelEvent evt)
        {
            if (!ReferenceEquals(evt.target, _root) || IsDisposed) return;
            HookPanel();
            FocusTop(true);
        }

        /// <summary>Cancels delayed focus work and disconnects the former panel.</summary>
        /// <param name="evt">The panel detachment event.</param>
        private void OnDetached(DetachFromPanelEvent evt)
        {
            if (!ReferenceEquals(evt.target, _root)) return;
            CancelFocusWork();
            UnhookPanel();
        }

        /// <summary>Connects one focus listener to the current panel and releases the previous listener.</summary>
        private void HookPanel()
        {
            VisualElement panelRoot = _root.panel?.visualTree;
            if (ReferenceEquals(panelRoot, _panelRoot)) return;
            UnhookPanel();
            _panelRoot = panelRoot;
            _panelRoot?.RegisterCallback<FocusEvent>(OnPanelFocus, TrickleDown.TrickleDown);
        }

        /// <summary>Removes the navigator's focus listener from the retained panel root.</summary>
        private void UnhookPanel()
        {
            _panelRoot?.UnregisterCallback<FocusEvent>(OnPanelFocus, TrickleDown.TrickleDown);
            _panelRoot = null;
        }

        // Track owned focus without taking focus from another document or independent UI container.
        /// <summary>Tracks owned focus and redirects focus within an active modal when appropriate.</summary>
        /// <param name="evt">The panel-level focus notification.</param>
        private void OnPanelFocus(FocusEvent evt)
        {
            _focusEventGeneration++;
            if (_transitioning || _redirectingFocus || IsDisposed || Top == null) return;
            if (IsWithin(Top.Wrapper, evt.target as VisualElement))
            {
                Top.SavedFocus = evt.target as VisualElement;
                return;
            }
            if (PopupCount == 0 || !IsWithin(_root, evt.target as VisualElement)) return;
            _redirectingFocus = true;
            try { FocusTop(true); }
            finally { _redirectingFocus = false; }
        }

        /// <summary>Focuses the top view immediately and retries briefly if its native controls are still settling.</summary>
        /// <param name="restore">Whether to prefer usable saved focus from the view.</param>
        private void FocusTop(bool restore)
        {
            CancelFocusWork();
            Entry entry = Top;
            if (entry == null || _root.panel == null) return;
            int generation = _focusGeneration;
            int focusEventsBefore = _focusEventGeneration;
            VisualElement target = FindFocus(entry, restore);
            target.Focus();
            if (generation != _focusGeneration || IsDisposed || !ReferenceEquals(Top, entry)) return;
            VisualElement waitingFocus = _root.focusController?.focusedElement as VisualElement;
            if (IsWithin(entry.Content, waitingFocus)) return;
            if (!ReferenceEquals(waitingFocus, entry.Wrapper) && focusEventsBefore != _focusEventGeneration) return;
            // The native focus ring excludes descendants until style/layout is ready. Retry a bounded
            // number of panel updates, giving up if another control or independent UI takes focus.
            int attempts = 0;
            _focusWork = _root.schedule.Execute(() =>
            {
                if (generation != _focusGeneration) return;
                VisualElement current = _root.focusController?.focusedElement as VisualElement;
                if (IsDisposed || !ReferenceEquals(Top, entry) ||
                    (!ReferenceEquals(current, waitingFocus) && !ReferenceEquals(current, entry.Wrapper)))
                {
                    CancelFocusWork();
                    return;
                }
                focusEventsBefore = _focusEventGeneration;
                FindFocus(entry, restore).Focus();
                // Focus callbacks can open another view, dispose this navigator or choose independent UI.
                // An obsolete retry must never cancel work started by such a callback.
                if (generation != _focusGeneration || IsDisposed || !ReferenceEquals(Top, entry)) return;
                var nextFocus = _root.focusController?.focusedElement as VisualElement;
                if (IsWithin(entry.Content, nextFocus) ||
                    (!ReferenceEquals(nextFocus, entry.Wrapper) &&
                        (!ReferenceEquals(nextFocus, current) || focusEventsBefore != _focusEventGeneration)) || ++attempts >= 4)
                    CancelFocusWork();
                else waitingFocus = nextFocus;
            }).Every(1);
        }

        /// <summary>Selects saved focus, configured initial focus or a native focus-ring fallback.</summary>
        /// <param name="entry">The active navigation entry.</param>
        /// <param name="restore">Whether saved focus may take precedence.</param>
        /// <returns>The supported focus target in the active view.</returns>
        private VisualElement FindFocus(Entry entry, bool restore)
        {
            if (restore && IsWithin(entry.Content, entry.SavedFocus) && CanFocus(entry.SavedFocus)) return entry.SavedFocus;
            if (!string.IsNullOrEmpty(entry.Definition.InitialFocus))
            {
                VisualElement initial = entry.Content.name == entry.Definition.InitialFocus ? entry.Content : entry.Content.Q(entry.Definition.InitialFocus);
                if (CanFocus(initial)) return initial;
            }
            return entry.FocusRing.GetNextFocusable(null, VisualElementFocusChangeDirection.right) as VisualElement ?? entry.Wrapper;
        }

        /// <summary>Checks that a visual element remains usable as a focus target.</summary>
        /// <param name="element">The candidate focus target.</param>
        /// <returns>Whether the element is present, focusable, enabled and visible.</returns>
        private static bool CanFocus(VisualElement element) => element != null && !element.resourcesReleased && element.canGrabFocus && element.enabledInHierarchy && element.resolvedStyle.display != DisplayStyle.None && element.resolvedStyle.visibility != Visibility.Hidden;

        /// <summary>Checks whether an element is the given root or belongs to its hierarchy.</summary>
        /// <param name="root">The visual subtree root.</param>
        /// <param name="element">The candidate descendant.</param>
        /// <returns>Whether the candidate belongs to the subtree.</returns>
        private static bool IsWithin(VisualElement root, VisualElement element) => element != null && (ReferenceEquals(root, element) || root.Contains(element));

        /// <summary>Restores the preceding external focus when the original target remains usable.</summary>
        private void RestoreOutsideFocus()
        {
            VisualElement target = _returnFocus;
            _returnFocus = null;
            if (target != null && !IsWithin(_root, target) && target.panel != null && CanFocus(target)) target.Focus();
        }

        /// <summary>Invalidates delayed focus retries and releases the current scheduled operation.</summary>
        private void CancelFocusWork()
        {
            _focusGeneration++;
            _focusWork?.Pause();
            _focusWork = null;
        }

        /// <summary>Owns the live hierarchy, native focus ring and saved focus for one open navigation view.</summary>
        private sealed class Entry
        {
            internal readonly ScreenDefinition Definition;
            internal readonly VisualElement Wrapper;
            internal readonly VisualElement Content;
            internal readonly VisualElementFocusRing FocusRing;
            internal VisualElement SavedFocus;

            /// <summary>Captures a new entry's definition, visual elements and focus ring.</summary>
            /// <param name="definition">The registered screen definition.</param>
            /// <param name="wrapper">The navigator-owned root of this view.</param>
            /// <param name="content">The consumer-created content.</param>
            internal Entry(ScreenDefinition definition, VisualElement wrapper, VisualElement content)
            {
                Definition = definition;
                Wrapper = wrapper;
                Content = content;
                FocusRing = new VisualElementFocusRing(wrapper);
            }
        }
    }
}
