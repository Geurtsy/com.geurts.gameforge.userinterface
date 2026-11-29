// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Geurts.GameForge.UserInterface.Editor
{
    /// <summary>Explicit, Undo-supported replacement of one existing menu host's legacy UI Document.</summary>
    public static class UiPanelUpgradeUtility
    {
        /// <summary>Checks whether a standalone legacy host can be upgraded without changing its hierarchy.</summary>
        /// <param name="host">The scene or open prefab host to inspect.</param>
        /// <param name="reason">A visible explanation when conversion is unavailable.</param>
        /// <returns>Whether the host meets the local conversion requirements.</returns>
        public static bool CanUpgrade(UserInterfaceHost host, out string reason)
        {
            reason = null;
            if (!host) reason = "Select a User Interface Host.";
            else if (EditorApplication.isPlayingOrWillChangePlaymode) reason = "Exit Play Mode before upgrading the host.";
            else if (EditorUtility.IsPersistent(host) || !host.gameObject.scene.IsValid()) reason = "Open the prefab in Prefab Mode, or select its scene instance.";
            else if (!host.GetComponent<UIDocument>()) reason = "This host has no legacy UI Document to replace.";
            else if (host.GetComponent<PanelRenderer>()) reason = "A Panel Renderer already exists. Resolve the two rendering components before upgrading.";
            if (reason != null) return false;
            var document = host.GetComponent<UIDocument>();
            if (document.GetComponentsInChildren<UIDocument>(true).Length != 1)
                reason = "Nested UI Documents need a coordinated hierarchy conversion. This action replaces one standalone host only.";
            for (var parent = host.transform.parent; parent && reason == null; parent = parent.parent)
                if (parent.GetComponent<UIDocument>()) reason = "This UI Document inherits another document. Convert the hierarchy together.";
            if (float.IsNaN(document.sortingOrder) || document.sortingOrder < short.MinValue || document.sortingOrder > short.MaxValue || document.sortingOrder != Mathf.Round(document.sortingOrder))
                reason = "Panel Renderer requires a whole-number Sort Order from -32768 to 32767. Choose one on the UI Document first.";
            foreach (var component in host.GetComponents<Component>())
            {
                if (!component || component == document) continue;
                foreach (RequireComponent requirement in component.GetType().GetCustomAttributes(typeof(RequireComponent), true))
                    if (RequiresDocument(requirement.m_Type0) || RequiresDocument(requirement.m_Type1) || RequiresDocument(requirement.m_Type2))
                        reason = component.GetType().Name + " requires UI Document. Update that script before upgrading.";
            }
            return reason == null;
        }

        /// <summary>Checks whether a referenced component type requires the legacy UI Document.</summary>
        /// <param name="type">The component type being checked for a UI Document dependency.</param>
        /// <returns>True when the supplied type is a UI Document or derived type.</returns>
        private static bool RequiresDocument(Type type) => type != null && typeof(UIDocument).IsAssignableFrom(type);

        /// <summary>Replaces only the host's UI Document, preserving its configuration and recording one Undo operation. Does not save scenes or assets.</summary>
        /// <param name="host">The eligible scene or open prefab host.</param>
        /// <returns>The configured Panel Renderer.</returns>
        public static PanelRenderer Upgrade(UserInterfaceHost host)
        {
            if (!CanUpgrade(host, out string reason)) throw new InvalidOperationException(reason);
            var document = host.GetComponent<UIDocument>();
            // A serialized reference to the old component cannot be reassigned to a different component type.
            foreach (var component in Resources.FindObjectsOfTypeAll<MonoBehaviour>())
            {
                if (!component || component == document || EditorUtility.IsPersistent(component) || !component.gameObject.scene.IsValid()) continue;
                using (var serialized = new SerializedObject(component))
                {
                    var property = serialized.GetIterator();
                    while (property.Next(true))
                        if (property.propertyType == SerializedPropertyType.ObjectReference && property.objectReferenceValue == document)
                            throw new InvalidOperationException(component.name + " / " + component.GetType().Name + " references this UI Document (" + property.propertyPath + "). Update that binding before upgrading.");
                }
            }
            var panel = document.panelSettings;
            var layout = document.visualTreeAsset;
            int order = (int)document.sortingOrder;
            bool enabled = document.enabled;
            var sizeMode = document.worldSpaceSizeMode;
            var size = document.worldSpaceSize;
            var pivot = document.pivot;
            var pivotSize = document.pivotReferenceSize;
            var position = document.position;
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Upgrade UI host to Panel Renderer");
            try
            {
                Undo.DestroyObjectImmediate(document);
                var renderer = Undo.AddComponent<PanelRenderer>(host.gameObject);
                if (!renderer) throw new InvalidOperationException("Unity could not add a Panel Renderer. The conversion was undone.");
                Undo.RecordObject(renderer, "Configure Panel Renderer");
                renderer.panelSettings = panel;
                renderer.visualTreeAsset = layout;
                renderer.sortingOrder = order;
                renderer.worldSpaceSizeMode = sizeMode;
                renderer.worldSpaceSize = size;
                renderer.pivot = pivot;
                renderer.pivotReferenceSize = pivotSize;
                renderer.position = position;
                renderer.enabled = enabled;
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                EditorUtility.SetDirty(renderer);
                Undo.FlushUndoRecordObjects();
                Undo.CollapseUndoOperations(group);
                return renderer;
            }
            catch
            {
                Undo.RevertAllDownToGroup(group);
                throw;
            }
        }
    }
}
