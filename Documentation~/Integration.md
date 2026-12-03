# Integration and Codex workflow — 0.15.11
## Ownership
The Settings presenter supports stacked editable binding-conflict dialogs and InputBindingList rows from Settings 0.9.0. Setup, current/selected labels, cancellation and ownership are documented in [Auto Settings Menu](AutoSettingsMenu.md#help-key-mapping-and-conflict-popups).


`UserInterfaceBrick` follows God's `IBrick` lifecycle and declares only God as a Geurts dependency. `UserInterfaceService` owns navigators and per-theme appearance services. `UserInterfaceHost` binds a game-owned Panel Renderer and Menu asset to the running brick; disabling/destroying a host releases its callbacks, navigation and input lease. Stopping the brick releases all owned UI. God 0.49.0 registry notifications reconnect enabled hosts and optional Settings screens after registry startup or replacement. The screens use the current Settings provider's state and keep the existing eligibility, apply, and cancellation boundaries. Manually placed Settings controls also follow registry and provider notifications. A missing definition can appear later in the open view when Settings publishes it. The package does not bootstrap other bricks, load scenes, alter time scale or write a second settings format.

UI pause-shortcut admission and initial panel-recipient retries inspect God's `DeveloperConsoleBridge.CurrentConsole`. God's ordinary bootstrap uses the configured console with its vendor persistence singleton disabled; `QuantumConsole.Instance` does not represent that configuration. While this console is active, UI does not queue the pause popup or acquire the initial panel recipient. Explicit game navigation remains available. Physical input and focus acceptance are separate from scripted callback checks.

Panel Renderer root access uses Unity's versioned `RegisterUIReloadCallback`/`UnregisterUIReloadCallback`. A native UI reload rebuilds owned navigation through the existing snapshot-preserving authoring path and does not repeat pause actions. Callbacks are owned by the enabled host and removed on disable. Registering again without a changed root/version does not add duplicate views. Scripts creating hosts at runtime must add/configure their `PanelRenderer` before enabling the host; Inspector-added hosts and generated templates add it automatically.

An existing `UIDocument` remains a compatibility surface when no Panel Renderer is present. The package never silently rewrites existing scenes/prefabs. `UiPanelUpgradeUtility.CanUpgrade` and `Upgrade` in the Editor assembly expose the explicit standalone-host conversion used by the Inspector. Conversion replaces only the rendering component, preserves its supported settings and host references, records Undo, and never saves the scene or prefab. Nested UI Documents and serialized bindings to the legacy component require a coordinated owner-specific conversion. Refer to [Unity's migration guidance](https://docs.unity.com/en-us/engine/6000.6/manual/uitoolkits/uielements/uie-support-for-runtime-ui/uie-render-runtime-ui/uie-create-ui-document-component).

Appearance choices use a fresh God `BrickSettingsStore` envelope for each save, preserving other stored fields and the enabled flag. The explicit player root stays under `Application.persistentDataPath/GeurtsGameForge` even in Editor Play. Developer brick options retain God's normal settings root.

## Help: shared appearance

Assign a developer-owned Theme to the Menu used by each UI host. Configure color roles and imported font assets in the Theme Inspector. Enable player selection only for the roles that should appear in the Appearance popup. For example, approve an alternate Accent color for a theme shared by main and pause menus. A player choice saves immediately and reaches open views.

For custom trees, obtain the existing `UiAppearanceService` for the same Theme, attach the root, then dispose the returned token with the view. Call `Apply` after adding native controls. Effective roles follow the current authored defaults and approvals. If a choice is missing or ambiguous, check the role's unique identity, label and asset assignment. An unassigned font follows the existing panel and stylesheet cascade.

The [release validation](AIUsabilityValidation.json) records persistence, fallback and navigation checks along with the measured appearance pass.

## APIs

| Surface | Use |
| --- | --- |
| `MenuTemplateUtility.Prepare`, `MenuThemeUtility.PrepareTheme/PrepareMenu`, `MenuScreenUtility.Prepare`, `SettingsTemplateUtility.Prepare` | Editable in-memory drafts; no files or folders until final creation |
| `UiCreationDraft.Primary`, `Assets`, `CanCreate`, `CreateAssets`, `Dispose` | Edit/validate/save a draft set or cancel; owned temporary objects are distinct from persistent external references |
| `MenuTemplateUtility.Create(folder)` | Editor-only create-only complete authoring set |
| `MenuThemeUtility.CanCreateTheme/CanCreateMenu`, `CreateTheme/CreateMenu` | Editor-only named assets in the project UI/Theme folders; read-only preflight, no overwrite, targeted saving |
| `SettingsTemplateUtility.Create(assetPath)` | Editor-only ordered Settings Screen; requires an unused asset path in an existing project UI folder |
| `MenuAsset.Configure`, `ConfigurePauseActions` | Explicit source configuration; caller owns Editor dirty marking |
| `ScreenAsset.ConfigureControls`, `Controls`, `ConfigurePresentation` | Ordered heading/button/toggle/slider/dropdown authoring; `Configure` and `UiButtonBinding` remain compatible |
| `UiTheme.SpriteSkin`, `ConfigureSpriteSkin`, `UiSpriteStates`, `UiScrollbarSprites`, `UiSpriteSkin` | Typed optional artwork; [shared binding, fallback and ownership](Authoring.md#help-shared-sprite-skin) |
| `UiTheme.Configure`, `ValidateConfiguration` | Theme definition and current validation |
| `UserInterfaceHost.Ready`, `Released`, `Navigator` | Observe host ownership without global singletons |
| `UserInterfaceHost.OpenSettings`, `OpenAppearance`, `Resume`, `ReturnToMain` | Common menu navigation through the existing host navigator |
| `ScreenNavigator.Register(ScreenDefinition)` | Factory, initial focus, dismissal policy and release callback |
| `ScreenAsset.ToDefinition(navigator, appearance, quitApplication)` | Per-definition quit callback for safe tests or platform-specific integration; the existing overload uses `Application.Quit` |
| `Open`, `OpenPopup`, `Replace`, `Back`, `Close`, `Clear` | Transient navigation; return false for rejected operations |
| `UiControls.BindButton/BindToggle/BindSlider/BindDropdown` | Explicit callbacks with disposable ownership |
| `UiAction.Invoke`, `UiActionListener` | Game-owned actions with source-asset/scene-target separation |
| `UiBoolValue`, `UiFloatValue`, `UiStringValue` | Authored defaults and transient shared values; `ConfigureDefault` changes authoring data |
| `SetValue`, `ValueChanged` | Silent game-to-UI synchronization, with no user callback |
| `SubmitValue`, `UserChanged` | UI-to-game typed callback on a changed value |
| `ResetValue`, `DefaultValue`, `Value` | Silent default reset and read-only authored/current values |
| `UiBoolValueListener`, `UiFloatValueListener`, `UiStringValueListener` | Scene UnityEvents receiving dynamic bool/float/string values |
| `UiAppearanceService.Attach` | Apply shared roles; dispose on view release |
| `SetColorChoice`, `SetFontChoice`, `Reset` | Save immediately; return success, expose `LastError` on failure |
| `UiAuthoringPersistence.GetStatus` | Editor-only pending/saved/failed authoring state |

Screen factories must return a new unparented VisualElement. Release callbacks must dispose per-view resources. Mutations during another navigation mutation are rejected. Maximum depth bounds combined screens/popups. External document children remain owned by the game.

## Settings and arbitrary game connections

Assign the same value asset to a Screen control and its scene listener. The listener's UnityEvent can call any compatible public method on the selected component, such as `SetMusicVolume(float)`, `SetHintsEnabled(bool)` or `SetQuality(string)`. UI Foundations does not select those methods or call audio/display/persistence APIs itself. A heading is a Label and has no callback.

For code-based integration, retain subscriptions for the lifetime of the consumer:

```csharp
// Read the game's saved setting before showing the menu. This does not apply it again.
musicVolume.SetValue(settings.MusicVolume);
musicVolume.UserChanged += ApplyMusicVolume;

// In the owner's teardown:
musicVolume.UserChanged -= ApplyMusicVolume;
```

`ApplyMusicVolume(float value)` belongs to the game and decides whether to apply, validate and save the setting. If the game adjusts a submitted value, call `SetValue(acceptedValue)` to refresh the controls without a callback loop. `ValueChanged` is the display synchronization event; `UserChanged` and the serialized UnityEvents are the outbound game hooks. Identical values are ignored. Floats must be finite. Slider ranges constrain the displayed value and subsequent user input, without mutating an external out-of-range value on hydration.

Channel current values are nonserialized and reset for a new Play/application session, including when domain reload is disabled. Opening or closing a view does not reset them. Defaults remain authoring data and use the existing automatic source-save workflow. No setting is persisted unless its game-owned consumer does so.

Dropdowns require distinct, nonempty authored choices and a matching local default. A shared string value absent from a dropdown's choices displays the first choice without changing the shared value or invoking callbacks. String channels reject null; empty strings remain valid channel data even though dropdown choices cannot be empty.

Settings is an ordinary popup with id `settings`, so Back preserves the calling screen, pause state and existing input suspension lease. New templates use a Screen with no custom layout and eight ordered control rows. The `RESET_LOCAL_CONTROLS` button action silently restores captured defaults for unchanneled toggles, sliders and dropdowns in that view. It skips shared value assets and does not invoke a Game Action. Defaults are captured after authored values are applied, remain stable across detach/reattach, and are recaptured for a newly created view. Appearance retains its independent immediate-save contract.

The legacy `SettingsDemoPanel` and packaged `SettingsDemo.uxml` remain supported for existing menus. The create-only Settings utility and UI Foundations window action make a separate Screen asset; callers explicitly assign it into the existing Menu's screen list. No existing Menu references or UXML files are migrated automatically.

Quit does not stop Editor Play or close the Unity Editor. Tests can inject a callback into one Screen definition without changing global application behavior. A real player termination check must run in a separate process; a callback test alone does not establish process exit.

## Files and repeatable automation

Read this README and the project's current validated Geurts documentation first. The package is ordinary C#, asmdefs, UXML, USS and ScriptableObject assets. APIs and deterministic template generation support Codex without a live connector or special runtime AI package.

For Editor automation, use Unity APIs or SerializedObject to author assets. `ApplyModifiedProperties` marks serialized changes; for direct method/property mutation, use `Undo.RecordObject`, `EditorUtility.SetDirty`, then `UiAuthoringPersistence.MarkChanged` if immediate automatic source-save status is needed. Do not edit Unity YAML or call global `AssetDatabase.SaveAssets` to force this package's persistence. Runtime player preference APIs do not require Editor code.

For a changed integration, use a separate God+UI fixture with licensed dependencies supplied locally. Apply the active Commandments [Automation Technique](https://github.com/Geurtsy/GeurtsGameForge_Commandments/blob/main/GeurtsTechniques/GeurtsGameForgeAutomationTechnique.md#proportionate-testing) to select the smallest check that covers the affected behavior and any required compile or delivery gate. Keep generated validation tools and licensed assets out of the distributable package.

<!-- GEURTS-RELEASE-CONTEXT:BEGIN -->
```json
{
  "packageId": "com.geurts.gameforge.userinterface",
  "packageVersion": "0.15.11",
  "dependencies": {
    "com.geurts.gameforge.god": "0.49.0",
    "com.unity.inputsystem": "1.20.0",
    "com.unity.ugui": "2.0.0",
    "com.unity.modules.uielements": "1.0.0"
  }
}
```
<!-- GEURTS-RELEASE-CONTEXT:END -->
