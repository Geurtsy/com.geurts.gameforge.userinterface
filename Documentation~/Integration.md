# Integration and Codex workflow — 0.2.0

## Ownership

`UserInterfaceBrick` follows God's `IBrick` lifecycle and declares only God as a Geurts dependency. `UserInterfaceService` owns navigators and per-theme appearance services. `UserInterfaceHost` binds a game-owned UIDocument and Menu asset to the running brick; disabling/destroying a host releases its callbacks, navigation and input lease. Stopping the brick releases all owned UI. The package does not bootstrap other bricks, load scenes, alter time scale or write a second settings format.

Appearance choices use a fresh God `BrickSettingsStore` envelope for each save, preserving other stored fields and the enabled flag. The explicit player root stays under `Application.persistentDataPath/GeurtsGameForge` even in Editor Play. Developer brick options retain God's normal settings root.

## APIs

| Surface | Use |
| --- | --- |
| `MenuTemplateUtility.Create(folder)` | Editor-only create-only complete authoring set |
| `MenuAsset.Configure`, `ConfigurePauseActions` | Explicit source configuration; caller owns Editor dirty marking |
| `ScreenAsset.Configure`, `ConfigurePresentation` | Explicit screen/button/layout authoring |
| `UiTheme.Configure`, `ValidateConfiguration` | Theme definition and current validation |
| `UserInterfaceHost.Ready`, `Released`, `Navigator` | Observe host ownership without global singletons |
| `UserInterfaceHost.OpenSettings`, `OpenAppearance`, `Resume`, `ReturnToMain` | Common menu navigation through the existing host navigator |
| `ScreenNavigator.Register(ScreenDefinition)` | Factory, initial focus, dismissal policy and release callback |
| `ScreenAsset.ToDefinition(navigator, appearance, quitApplication)` | Per-definition quit callback for safe tests or platform-specific integration; the existing overload uses `Application.Quit` |
| `Open`, `OpenPopup`, `Replace`, `Back`, `Close`, `Clear` | Transient navigation; return false for rejected operations |
| `UiControls.BindButton/BindToggle/BindSlider` | Explicit callbacks with disposable ownership |
| `UiAction.Invoke`, `UiActionListener` | Game-owned actions with source-asset/scene-target separation |
| `UiAppearanceService.Attach` | Apply shared roles; dispose on view release |
| `SetColorChoice`, `SetFontChoice`, `Reset` | Save immediately; return success, expose `LastError` on failure |
| `UiAuthoringPersistence.GetStatus` | Editor-only pending/saved/failed authoring state |

Screen factories must return a new unparented VisualElement. Release callbacks must dispose per-view resources. Mutations during another navigation mutation are rejected. Maximum depth bounds combined screens/popups. External document children remain owned by the game.

Settings is an ordinary popup with id `settings`, so Back preserves the calling screen, pause state and existing input suspension lease. `SettingsDemoPanel` binds only its own native controls while attached; it has no settings store and does not initialize optional bricks. Its values are deliberately discarded with the view. Appearance retains its independent immediate-save contract.

Quit does not stop Editor Play or close the Unity Editor. Tests can inject a callback into one Screen definition without changing global application behavior. A real player termination check must run in a separate process; a callback test alone does not establish process exit.

## Files and repeatable automation

Read this README and the project's current validated Geurts documentation first. The package is ordinary C#, asmdefs, UXML, USS and ScriptableObject assets. APIs and deterministic template generation support Codex without a live connector or special runtime AI package.

For Editor automation, use Unity APIs or SerializedObject to author assets. `ApplyModifiedProperties` marks serialized changes; for direct method/property mutation, use `Undo.RecordObject`, `EditorUtility.SetDirty`, then `UiAuthoringPersistence.MarkChanged` if immediate automatic source-save status is needed. Do not edit Unity YAML or call global `AssetDatabase.SaveAssets` to force this package's persistence. Runtime player preference APIs do not require Editor code.

Before installing into a live project, validate in a separate God+UI fixture with licensed dependencies supplied locally. Run the EditMode/PlayMode suites using the namespace filter `Geurts.GameForge.UserInterface`. Reproduce native runtime input, restart and stripping gates as described in [Validation](Validation.md). Keep generated validation tools, screenshots and licensed assets out of the distributable package.
