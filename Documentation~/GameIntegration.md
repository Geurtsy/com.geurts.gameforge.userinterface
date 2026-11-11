# Practical game integration

Select the latest compatible released package and its exact immutable Git source from the [current Commandments catalogue](https://github.com/Geurtsy/GeurtsGameForge_Commandments/blob/main/GeurtsTechniques/GeurtsBrickCatalogue.json). Install through God or Unity Package Manager, then verify resolved package versions and compilation. Catalogue refresh alone does not install packages. Dependency versions below are minimum requirements, not current installation recommendations.

## Author a menu and connect game policy

1. Follow [menu authoring](Authoring.md) to configure a game-owned PanelRenderer, host, screen/menu definitions and UiAction assets. Configure the PanelRenderer before enabling a runtime-created host; see [host ownership](Integration.md#ownership). Assign scene callbacks through UiActionListener; asset callbacks cannot retain scene references. Use lower_snake_case element and screen IDs.
2. Keep the rendering host in its authored scene or retained bootstrap according to the game's lifetime. Host/game policy owns destination, save and session choices. UI Foundations does not infer those choices.
3. For a custom runtime view, pass a dedicated VisualElement container and an authored UiAction to GameMenuConnection. The Continue button invokes the shared action; the connection opens gameplay_menu. A game can replace the view factory and callback with its actual policy. Use a fresh view per opening and let ScreenNavigator own its subtree.
4. Dispose at scene/host teardown. The release delegate removes the asset callback when the view closes. Never retain closed views or remove siblings belonging to the caller.

Expected result: main_menu opens, the authored action opens gameplay_menu, Back restores the menu, and cleanup removes views and callbacks. The test exercises actual UI Toolkit elements and action dispatch. Physical mouse/keyboard, focus, resolution and visual spacing acceptance remain separate checks. Missing host/action assignments fail before construction; use the package authoring validation for no-code asset errors.

Existing UIDocument setups remain supported when no PanelRenderer is present. Follow the [explicit compatibility conversion](Integration.md#ownership) only when requested; do not rewrite existing scenes or prefabs automatically.

## Checked source and fixture

This standalone example is outside normal package import. For a deliberate custom extension, adapt the source into the game's existing Scripts location, with the owning package assembly reference. For Editor-only workflows use its Editor subfolder. Create only missing folder-template paths; reuse existing ones and keep foreseeable absolute/generated paths below 260 characters. No example installs optional peers, rewrites scenes or invents game policy. Test source belongs only in a disposable test assembly, never in shipped game code.

<!-- GEURTS-EXAMPLE: Tools~/Examples/GameIntegrationRecipe.cs -->
```csharp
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
```

### Reproduce the recipe test (maintainers)

Complete the [account-free Steamworks.NET prerequisite](https://github.com/Geurtsy/GeurtsGameForge_Commandments/blob/main/GeurtsTechniques/GeurtsSteamIntegrationTechnique.md#package-prerequisite-and-installation) as part of fixture project setup; native Steam remains off.

Use a disposable Unity 6000.6.3f1 project with God, this package's exact catalogue Git pin, licensed Odin Inspector/Quantum Console and Test Framework 1.8.0. Add `com.geurts.gameforge.userinterface` to the disposable manifest's `testables`. In an existing test folder under `Assets/_Project/Scripts/Testing/EditMode/`, import exactly [the recipe source](../Tools~/Examples/GameIntegrationRecipe.cs) and [its test](../Tools~/Examples/GameIntegrationRecipeTests.cs); create `Recipe.asmref` containing `{"reference":"Geurts.GameForge.UserInterface.Persistence.Tests"}`. This targets the owner's Editor test assembly, with its actual references and player exclusion. Never overwrite existing scripts or import into a shipped assembly.

Run the installed `Unity.exe` with `-batchmode -nographics -disable-audio -projectPath <ShortFixtureRoot> -runTests -testPlatform EditMode -testFilter Geurts.GameForge.Examples.Tests.UiIntegrationRecipeTests.ActionNavigatesAndDisposeReleasesOnlyOwnedViews -testResults <ShortFixtureRoot>/recipe-results.xml -logFile <ShortFixtureRoot>/recipe.log`. Omit `-quit`; require completed exit code 0 and the named non-skipped passing XML case. This recipe needs no separately authored scenes or project marker. Keep logs/temporary storage under the task's short root. Release-only fingerprints, Git pins and limits are in [AIUsabilityValidation.json](AIUsabilityValidation.json).


<!-- GEURTS-RELEASE-CONTEXT:BEGIN -->
```json
{
  "packageId": "com.geurts.gameforge.userinterface",
  "packageVersion": "0.14.1",
  "dependencies": {
    "com.geurts.gameforge.god": "0.38.3",
    "com.unity.inputsystem": "1.20.0",
    "com.unity.ugui": "2.0.0",
    "com.unity.modules.uielements": "1.0.0"
  }
}
```
<!-- GEURTS-RELEASE-CONTEXT:END -->
