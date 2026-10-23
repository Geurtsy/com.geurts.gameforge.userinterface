// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using Geurts.GameForge.UserInterface;
using UnityEngine.UIElements;
namespace Geurts.GameForge.Examples
{
    /// <summary>Connects a game action to owned runtime menu views and releases callbacks when their views close.</summary>
    public sealed class GameMenuConnection : IDisposable
    {
        /// <summary>Owns the added screen subtree, leaving the supplied host's other content intact.</summary>
        public ScreenNavigator Navigator { get; }
        /// <summary>Builds a small two-screen flow. Normal game menus can use the package's no-code assets instead.</summary>
        /// <param name="host">Dedicated container beneath the game-owned rendering host.</param>
        /// <param name="continueAction">Authored action asset also usable by UI bindings and scene listeners.</param>
        public GameMenuConnection(VisualElement host, UiAction continueAction)
        {
            if (host == null || !continueAction) throw new ArgumentException("Assign a host container and action asset.");
            Navigator = new ScreenNavigator(host);
            Action advance = () => Navigator.Open("gameplay_menu");
            Navigator.Register(new ScreenDefinition("main_menu", () =>
            {
                var view = new VisualElement(); view.name = "main_menu";
                var button = new Button(continueAction.Invoke) { name = "continue_button", text = "Continue" };
                view.Add(button); continueAction.Invoked += advance; return view;
            }, release: _ => continueAction.Invoked -= advance));
            Navigator.Register(new ScreenDefinition("gameplay_menu", () => new Label("Game ready") { name = "gameplay_menu" }));
            if (!Navigator.Open("main_menu")) { Navigator.Dispose(); throw new InvalidOperationException("Main menu could not open."); }
        }
        /// <summary>Releases views and action subscriptions once; it does not destroy the caller's rendering host.</summary>
        public void Dispose() => Navigator.Dispose();
    }
}
