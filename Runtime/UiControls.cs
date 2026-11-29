// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using UnityEngine.UIElements;

namespace Geurts.GameForge.UserInterface
{
    /// <summary>Binds standard UI Toolkit controls to consumer-owned actions without requiring another brick.</summary>
    public static class UiControls
    {
        /// <summary>Binds any standard typed field. Hydration uses SetValueWithoutNotify and never invokes this callback.</summary>
        /// <param name="field">Consumer-owned control.</param>
        /// <param name="action">Explicit user edit callback.</param>
        /// <returns>Owned idempotent subscription.</returns>
        /// <typeparam name="T">Type of the owned value or target required by this operation.</typeparam>
        public static IDisposable BindValue<T>(BaseField<T> field, Action<T> action)
        {
            if (field == null) throw new ArgumentNullException(nameof(field));
            if (action == null) throw new ArgumentNullException(nameof(action));
            EventCallback<ChangeEvent<T>> callback = evt => action(evt.newValue);
            field.RegisterValueChangedCallback(callback);
            return new Subscription(() => field.UnregisterValueChangedCallback(callback));
        }
        /// <summary>Subscribes to a named button. Dispose the returned token to remove only this subscription.</summary>
        /// <param name="root">Tree containing the control.</param>
        /// <param name="name">Required control name.</param>
        /// <param name="action">Consumer-owned action.</param>
        /// <returns>An idempotent subscription token.</returns>
        public static IDisposable BindButton(VisualElement root, string name, Action action)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));
            Button button = Require<Button>(root, name);
            button.clicked += action;
            return new Subscription(() => button.clicked -= action);
        }

        /// <summary>Subscribes to changes of a named toggle; binding does not change its value or invoke the callback.</summary>
        /// <param name="root">Tree containing the control.</param>
        /// <param name="name">Required control name.</param>
        /// <param name="action">Receives the changed value.</param>
        /// <returns>An idempotent subscription token.</returns>
        public static IDisposable BindToggle(VisualElement root, string name, Action<bool> action)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));
            Toggle toggle = Require<Toggle>(root, name);
            EventCallback<ChangeEvent<bool>> callback = evt => action(evt.newValue);
            toggle.RegisterValueChangedCallback(callback);
            return new Subscription(() => toggle.UnregisterValueChangedCallback(callback));
        }

        /// <summary>Subscribes to changes of a named float slider; the consumer owns the meaning and persistence of the value.</summary>
        /// <param name="root">Tree containing the control.</param>
        /// <param name="name">Required control name.</param>
        /// <param name="action">Receives the changed value.</param>
        /// <returns>An idempotent subscription token.</returns>
        public static IDisposable BindSlider(VisualElement root, string name, Action<float> action)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));
            Slider slider = Require<Slider>(root, name);
            EventCallback<ChangeEvent<float>> callback = evt => action(evt.newValue);
            slider.RegisterValueChangedCallback(callback);
            return new Subscription(() => slider.UnregisterValueChangedCallback(callback));
        }

        /// <summary>Subscribes to changes of a named dropdown; the consumer owns valid choices and persistence.</summary>
        /// <param name="root">Tree containing the control.</param>
        /// <param name="name">Required control name.</param>
        /// <param name="action">Receives the changed string value.</param>
        /// <returns>An idempotent subscription token.</returns>
        public static IDisposable BindDropdown(VisualElement root, string name, Action<string> action)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));
            DropdownField dropdown = Require<DropdownField>(root, name);
            EventCallback<ChangeEvent<string>> callback = evt => action(evt.newValue);
            dropdown.RegisterValueChangedCallback(callback);
            return new Subscription(() => dropdown.UnregisterValueChangedCallback(callback));
        }

        /// <summary>Resolves the requested native control or reports a missing or mismatched control.</summary>
        /// <param name="root">The view containing the required control.</param>
        /// <param name="name">The exact element name.</param>
        /// <typeparam name="T">The expected UI Toolkit element type.</typeparam>
        /// <returns>The named control with the expected type.</returns>
        private static T Require<T>(VisualElement root, string name) where T : VisualElement
        {
            if (root == null) throw new ArgumentNullException(nameof(root));
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("A control name is required.", nameof(name));
            T control = root.name == name ? root as T : root.Q<T>(name);
            return control ?? throw new ArgumentException($"No {typeof(T).Name} named '{name}' exists in the supplied tree.", nameof(name));
        }

        /// <summary>Owns one callback subscription and releases it exactly once.</summary>
        private sealed class Subscription : IDisposable
        {
            private Action _release;

            /// <summary>Retains the callback detachment for this control subscription.</summary>
            /// <param name="release">The action that removes the installed callback.</param>
            internal Subscription(Action release) { _release = release; }

            /// <summary>Removes the owned subscription once.</summary>
            public void Dispose()
            {
                Action release = _release;
                _release = null;
                release?.Invoke();
            }
        }
    }
}
