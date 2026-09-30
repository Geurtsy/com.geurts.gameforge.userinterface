// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using UnityEngine.UIElements;

namespace Geurts.GameForge.UserInterface
{
    /// <summary>Defines a reusable screen factory without choosing a game's actions or visual style.</summary>
    public sealed class ScreenDefinition
    {
        /// <summary>The case-sensitive registration identity.</summary>
        public string Id { get; }

        /// <summary>Creates a fresh, unattached visual tree for each opening.</summary>
        public Func<VisualElement> Create { get; }

        /// <summary>The optional element name to focus on opening; absent or unavailable targets use the first focusable control.</summary>
        public string InitialFocus { get; }

        /// <summary>Whether user back/cancel navigation can dismiss this view.</summary>
        public bool Dismissible { get; }
        /// <summary>Optional owner request when Back targets a nondismissible view, for dirty-edit confirmation.</summary>
        public Action RequestDismiss { get; set; }

        /// <summary>Optional cleanup for the factory's bindings and resources, called once when an opened view is released.</summary>
        public Action<VisualElement> Release { get; }

        /// <summary>Creates a definition. Registration does not invoke the factory or modify any visual tree.</summary>
        /// <param name="id">A nonblank, case-sensitive identity.</param>
        /// <param name="create">Factory returning a fresh, unattached visual element.</param>
        /// <param name="initialFocus">Optional name of the initial focus target.</param>
        /// <param name="dismissible">Allows Back to close the view, including a root screen.</param>
        /// <param name="release">Optional cleanup for each successfully opened view. A throwing factory owns its own partial cleanup.</param>
        public ScreenDefinition(string id, Func<VisualElement> create, string initialFocus = null, bool dismissible = true, Action<VisualElement> release = null)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("A screen identity is required.", nameof(id));
            Id = id;
            Create = create ?? throw new ArgumentNullException(nameof(create));
            InitialFocus = initialFocus;
            Dismissible = dismissible;
            Release = release;
        }
    }
}
