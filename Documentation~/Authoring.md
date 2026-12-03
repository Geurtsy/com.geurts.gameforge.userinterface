# Menu authoring — 0.15.10
`MenuTemplateUtility.Create("Assets/_Project/UI/MyMenus")` remains the immediate Editor automation API. The window now prepares the same objects as editable drafts first, then creates project-owned assets and a prefab only after **Create assets**. The destination must be a new folder.

## Help: shared sprite skin

Select the game-owned Theme already assigned to a Menu. Expand **Sprite skin**, then Buttons, Panels, Borders, Horizontal scrollbar or Vertical scrollbar. Drag imported **Sprite (2D and UI)** assets into Normal, Hover, Pressed, Focused and Disabled slots. Sharing that Theme shares its artwork across menus and built-in Settings/Appearance scrolling controls. No code or asset-path entry is required. Source edits use the existing Inspector Undo/save workflow.

All artwork is optional. State priority is disabled, pressed, hover, focused, then normal. An unassigned state uses Normal; if neither is assigned, existing inline/USS artwork remains. With an empty skin the existing colour/font behaviour is retained. Artwork uses its original colours by default; enable **Tint With Theme Color** per part to use its semantic background colour. Fonts, text colours, focus borders, layout, scrollbar dimensions, visibility and scrolling logic remain owned by their existing systems.

Set nine-slice borders on the source Sprite in Unity's Sprite Editor. The binding applies those border values and slice scale 1 while the sprite is active. Panel artwork applies to `ggf-panel`; frame artwork applies to `ggf-border` and takes precedence when both are on one element. Use a transparent-centre sprite for a frame; a single element has one background image, so use nested panel/frame elements for two separate images. Native horizontal/vertical scrollbars have independent Track, Thumb, Backward Button and Forward Button slots. The arrows are left/right and up/down respectively. Ordinary sliders keep their existing appearance.

Custom layouts participate through the same classes and native controls. Add `ggf-no-skin` to any subtree that owns its own artwork. Skinning temporarily owns assigned parts' background image, tint and slicing; unassigned parts keep their existing styles. Do not edit those properties concurrently while the attachment owns them. Removing artwork, opting out or disposing the appearance attachment restores the original inline values/USS cascade. The existing semantic colour/font updates remain applied. Sprites and themes stay game-owned and must outlive attached views; player preferences never save or mutate sprites.

Code extensions compose `UiSpriteStates`, `UiScrollbarSprites`, `UiSpriteSkin` and call `UiTheme.ConfigureSpriteSkin`; retain the token from `UiAppearanceService.Attach(root)` and dispose it when the view closes. `Apply(root)` refreshes colours/fonts and any existing attachment's skin; stateful skinning requires Attach. Existing menu hosts already own those attachments. After adding custom controls, call Apply for immediate appearance; an active skin also refreshes enabled state and dynamic descendants every 100ms while attached to a panel. Pointer/keyboard/focus changes refresh through callbacks. Each pass uses the nearest scrollbar inside the attachment. Adding the ggf-no-skin class restores previously skinned descendants on the next refresh. Gamepad submit uses native activation and focused artwork; there is no invented held gamepad-press state.

If artwork is absent, check the Theme assignment, Sprite import type, relevant part/state and opt-out ancestors. Existing custom USS can still control layout; shared skin wins only on assigned image/tint/slice properties. Removing the assignments resumes that cascade. No asset scans, packages, artwork downloads, live-consumer installs or authored sprite modifications occur. Nonvisual checks verify typed reference serialization, fallback/disabled states, scrollbar mapping and ownership restoration; rendered/device acceptance is not claimed.

## Edit before creation

Every creation action in the UI Foundations window starts with **Prepare**. The **Edit before creation** section lists each draft's filename and final path, with a foldout containing its existing themed Odin Inspector. Theme roles and choices, Menu screen references and initial/pause targets, Screen layout and ordered controls, Action callbacks, value defaults and Panel Settings are editable before any file exists. All 19 ScriptableObjects in the complete template set participate; UXML/style copies and the host prefab are generated only at the final step. External referenced assets are selectable but are not edited or saved by this workflow.

Use **Create assets** to save the edited set. Internal draft references become persistent references to the created assets; layout references point to the new project-owned copies. Creating an additional Screen updates the selected existing Menu only at this final step. **Cancel draft** destroys only unsaved temporary objects. Closing the window, script reload or entering Play also discards drafts. Source-asset automatic Play Mode saving begins after creation; it never turns a draft into a project file. Finish or cancel the active draft before preparing another.

The **Authoring** and **Guidance** tabs retain the current form and draft. Create/Cancel draft actions and operation results remain above the scrolling content, including while Guidance is selected. Each collapsible asset section reports its own cached source and destination findings before opening; the Authoring tab also reports findings while inactive. Correction, Undo and relevant project/object changes refresh summaries without reopening sections or replacing fields. Missing native-operation evidence remains **Not checked**.

Routine source validation and `CanCreate` inspect metadata and references only. They do not create runtime views, read or initialize session channels, subscribe callbacks, write files or log ordinary bad-data findings as exceptions. On explicit **Create assets**, native custom layouts are constructed and checked for required names/types before the first write. A known layout mismatch stays correctable in the draft. These checks do not certify physical input, rendered appearance or game callback behavior.

New suggestions and template outputs use `DATA_UserInterface_Description`, `PANEL_UserInterface_MenuPanelSettings`, `UXML_UserInterface_Description`, `TSS_UserInterface_RuntimeTheme` and `UI_UserInterface_MenuHost.prefab`. Additional-screen filenames derive a PascalCase description from the supplied id; collisions use a numeric suffix without spaces. Long ids use a bounded description with a deterministic suffix while retaining the complete navigation id. Existing authored names, GUIDs and explicitly supplied custom API filenames remain supported; creation never renames existing content. Packaged resource/template source paths and navigation targets such as `main`, `pause`, `settings`, `controls-example` and `confirm-quit` retain their existing lookup contracts. Asset and metadata destination paths must fit within 259 characters.

Draft edits support ordinary Inspector Undo. Invalid filenames, duplicate destinations, invalid Theme roles/choices, malformed controls, duplicate Menu screen ids, missing initial/pause targets and references to scene or foreign temporary objects block creation with a visible explanation. Fix the draft and try again. Destinations and the selected Menu are rechecked immediately before writing. A write failure preserves any files already created and closes that draft to further creation attempts; inspect the reported paths and prepare a new draft with unused names. Nothing overwrites or deletes an existing asset.

Codex uses the same draft API without a live connector:

```csharp
using (UiCreationDraft draft = MenuTemplateUtility.Prepare("Assets/_Project/UI/MyMenus"))
{
    var menu = (MenuAsset)draft.Primary;
    menu.Screens[0].ConfigurePresentation("Welcome", "Choose an option");
    // draft.Assets exposes each editable ScriptableObject and its destination.
    if (draft.CanCreate(out string reason)) draft.CreateAssets();
    // Disposing without creation cancels; disposing after creation keeps the saved assets.
}
```

Use `MenuThemeUtility.PrepareTheme/PrepareMenu`, `MenuScreenUtility.Prepare`, and `SettingsTemplateUtility.Prepare` for smaller drafts. Existing `Create`/`CreateTheme`/`CreateMenu`/`CreateAndAdd` methods remain immediate APIs and use the same creation implementation. The caller owns the draft lifetime; keep it on the Editor main thread and dispose it after success or cancellation.

## Create a named Menu and Theme

Open **Tools > Geurts Game Forge > UI Foundations > Create a Menu and Theme**. Enter a Theme name and click **Prepare Theme**, edit the draft and click **Create assets**. The new Theme is selected in the Menu theme field; alternatively, choose any existing saved Theme there. Enter a Menu name and click **Prepare Menu**, edit its draft and click **Create assets**. Each action previews its exact destination and reports completion or a specific failure. Names become filenames, support spaces and are limited to 80 characters. Empty names, leading/trailing spaces, extensions, paths, control characters, reserved operating-system names and existing files are rejected without overwriting anything.

- Menu: `Assets/_Project/UI/<Menu name>.asset`.
- Theme: `Assets/_Project/UI/Themes/<Theme name>.asset`.

These explicit asset-creation actions add only their missing UI parent folders, parent-first through Unity's asset APIs. They do not run general project-folder setup. Existing folders and files are preserved; linked destinations, file/folder conflicts and orphan metadata are rejected. A failed creation retains any successfully created folders or asset and reports the error. Correct the issue and prepare a new draft at an unused destination. Creation is available only in Edit Mode outside compilation/importing. Asset names stay exactly as entered, so choose another name if a destination already exists.

New Themes use the brick's semantic color defaults and Heading, Body and Button font roles, with no player-selectable options until you enable them. Each new Theme has its own stable preference identity, independent of its filename. Creating a Menu only references its selected Theme; it does not save or change that Theme, even if it has unsaved Inspector edits.

New Menus start with an empty screen list and empty initial/pause targets. The window selects the new Menu in **Add screens to a menu**. Add your screens there, set the Menu's Initial Screen Id to the first screen's id, configure optional pause navigation, then assign the Menu to an existing UI host. Use the complete template generator when you also want sample screens and a host prefab. Creation does not edit scenes or add game behavior. Newly created standalone assets remain available; normal asset deletion is explicit rather than an Undo side effect.

Codex can use the same Editor API:

```csharp
UiTheme theme = MenuThemeUtility.CreateTheme("DATA_UserInterface_GameTheme");
MenuAsset menu = MenuThemeUtility.CreateMenu("DATA_UserInterface_GameMenu", theme);
```

`CanCreateTheme(name, out path, out reason)` and `CanCreateMenu(name, theme, out path, out reason)` are read-only preflight checks. Both creation methods recheck prerequisites. These methods are in `Geurts.GameForge.UserInterface.Editor` and save only the new asset.

## Add screens to an existing menu

In **Tools > Geurts Game Forge > UI Foundations**, use **Add screens to a menu**. Select your Menu asset, enter the visible screen name and a unique screen id, choose whether to include a Back button, then click **Prepare screen**. Edit its ordered controls and other fields in the draft, then click **Create assets**. IDs are case-sensitive, use letters, numbers, hyphens or underscores, and are limited to 80 characters; `appearance` is reserved. Missing, temporary, read-only and vendor menus are unavailable with an explanation. Creation runs in Edit Mode.

The new Screen asset has no UXML and uses the existing Ordered controls Inspector. It is appended to the selected menu's Screens list and inherits that menu's shared theme. It is saved in the menu's existing `Screens` subfolder, or alongside the menu if that subfolder does not exist. Existing filenames are preserved by choosing a unique path. The action saves only the new screen and the selected menu, including that menu's current authored edits. Other menus, screens, scenes, prefabs and settings remain unchanged.

Creation does not choose where the screen is opened. Add an **Open Screen** or **Open Popup** button to the desired caller and set **Target Screen** to the new id. Initial and pause screen settings stay unchanged. Undo removes the added menu entry but keeps the screen asset for reuse; Redo reconnects it. Subsequent Undo/Redo edits follow normal Edit Mode saving. Creation failures keep any successfully created asset and show the error; if the menu save fails, its pending reference can be retried in the Inspector or undone.

Codex and Editor automation use the same API:

```csharp
if (MenuScreenUtility.CanCreate(menu, "credits", "Credits", out string reason))
{
    ScreenAsset credits = MenuScreenUtility.CreateAndAdd(menu, "credits", "Credits", includeBackButton: true);
}
```

These APIs are in `Geurts.GameForge.UserInterface.Editor`. They require a writable standalone project-owned Menu asset. `CanCreate` is read-only; `CreateAndAdd` rechecks eligibility and saves only the two affected assets. Existing Screen inspectors provide meaningful Odin authoring and automatic Play Mode persistence after creation.

## Ordered menu controls

The Menu asset lists screens by reference and selects initial/pause ids. Each Screen asset has an id, title, description, maximum width, alignment, vertical/horizontal control layout, initial focus, dismissibility and one ordered **Controls** list. Add a row, select its kind, give it a unique element name and caption, then drag rows into the desired order. Existing button rows retain their configuration after upgrading.

| Kind | Configure | Connection |
| --- | --- | --- |
| Heading | Section text | Noninteractive; uses the shared Heading font |
| Button | Caption, Primary appearance and navigation/action | `UiAction` with `UiActionListener` |
| Toggle | Caption and default on/off value | Optional `UiBoolValue` with `UiBoolValueListener` |
| Slider | Caption, minimum, maximum, default and input-field visibility | Optional `UiFloatValue` with `UiFloatValueListener` |
| Dropdown | Caption, ordered choices and default choice | Optional `UiStringValue` with `UiStringValueListener` |

Headings can appear anywhere among the interactive controls and occupy a full row in horizontal layouts. They do not receive keyboard focus or invoke callbacks. Each button optionally replaces its caption, chooses an action and can invoke a game action asset after successful navigation. Enable Primary to use the shared Accent/On Accent colors; the starter Start, Resume and Confirm buttons demonstrate this.

## Connect controls to your game

Create a Boolean, Float or String Value asset from **Create > Geurts Game Forge > UI Foundations**, then assign it to the corresponding control row. On the game object that owns the behaviour, add the matching value listener, assign the same value asset, and connect its **On User Changed** UnityEvent to your component. Select the dynamic bool, float or string callback so it receives the actual value. Button connections continue to use `UiActionListener`.

The value asset's default is authoring data. Its current value is runtime state shared by every control using that asset. Reopening a screen reads the current value. A control with no value asset has only its own view-local default and no external hook. Slider limits must be finite and minimum must be less than maximum. Values supplied by a game outside those limits are clamped for display without rewriting the game's value merely because the menu opens.

Use `SetValue(value)` to initialize a value from your settings system or refresh it after an external change. This refreshes connected controls without invoking user-change callbacks. User interaction calls `SubmitValue(value)`, which invokes typed callbacks only when the value changes. `ResetValue()` silently restores the authored default; it does not apply a game's settings. Runtime changes never dirty or save the asset. Game code owns applying settings and saving them across application runs.

Dropdown choices must be nonempty, distinct strings. A view-local default must be one of those choices. An unavailable channel value displays the first choice without modifying the channel or firing a callback. The game owns reconciling unavailable choices. String channels reject null; empty strings are allowed as game state but are not selectable choices.

Configure scene listeners before Play, like existing button action listeners. Value assets can also contain persistent callbacks to project assets; scene references belong on scene listeners. Shared value assets and callbacks support unrelated game behaviours without a required Settings, Audio or Save/Load package. New templates include a **Controls Example** for shared value hooks and a **Settings demo** for view-local values; creating them never replaces existing menus.

## Button actions

Actions: open a screen, open a modal popup, replace the whole stack, Back, close the top view, close all views, Appearance, invoke a game action, Quit Application, Open Settings, Resume, Return to Main or Reset Local Controls. Existing serialized action numbers remain unchanged. Back respects dismissibility; explicit Close does not. Replacement validates the new view before releasing the old stack. Popups block the underlying view and contain keyboard Tab/Shift+Tab. Closing restores focus where possible. Escape cancels the top dismissible view; with no view open it opens the configured pause popup.

Open Settings opens the `settings` screen as a popup. Resume closes the nearest `pause` view and any views above it, preserving earlier screens; it does nothing if Pause is absent. Return to Main replaces the stack with `main`; it changes UI only. Use the existing target-based actions for other screen ids. Neither operation changes time scale, loads a scene nor starts gameplay.

Quit Application invokes an optional game hook before calling `Application.Quit`. It does not clear menus as a substitute for exiting. Unity ignores application quit requests in the Editor, so the template's confirmation can be tried there safely. The generated Quit confirmation uses ordinary popup, Close and Quit actions. Cancel leaves its caller intact. Game-specific Start, Continue and Restart remain explicit extension hooks.

## Editable Settings demo

New templates author Settings entirely in `Screens/DATA_UserInterface_SettingsDemoScreen.asset`, with Layout empty. Its Ordered controls list contains Audio and Display headings, Master and Music sliders, a Fullscreen toggle, a Quality dropdown, Reset Demo and Back. Edit or reorder those rows in the Screen Inspector; generated controls follow that order. Initial keyboard focus remains a separately editable Screen setting.

Defaults are Master 80, Music 60, Fullscreen on and Quality High, with Low/Medium/High choices. Native number fields, the checkbox and dropdown display current values. No value channels or game callbacks are assigned, so each view has independent values. Reset Demo uses **Reset Local Controls**, which restores only this view's unconnected toggles, sliders and dropdowns to their captured defaults. It sends no value-change events or game-action callback and does not affect shared value channels, other views or Appearance. Closing and reopening starts a fresh demo; theme changes keep edited values. Nothing calls real settings or persistence APIs. Connect optional value assets explicitly when building real settings behavior.

### Adopt this in an existing menu

Updating the package does not rewrite previously generated assets. In **Tools > Geurts Game Forge > UI Foundations**, use **Prepare ordered Settings screen**, edit the draft and click **Create assets** without replacing anything. Then:

1. Copy desired custom captions, defaults, extra controls and styling into the new Screen's ordered list. Its id is `settings`.
2. Select your existing Menu asset and replace only its old `settings` entry in Screens with the new asset. Keep exactly one screen with that id; existing Main/Pause Settings actions already target it.
3. Retain the old Screen and UXML until you have verified your custom menu. Creation does not edit Menu references, scenes, prefabs or old layouts.

Automation can use `SettingsTemplateUtility.Create("Assets/_Project/UI/MyMenus/Screens/OrderedSettings.asset")` with a new asset path in an existing folder. Existing paths are rejected. Older `SettingsDemoPanel` and UXML remain supported with their local values, summary/status labels and reset behavior; their fields stay authored in the old layout until you explicitly adopt the new Screen.

Leave Layout empty for a generated menu, or use a VisualTreeAsset. Standard layout names are `menu-title`, `menu-description`, `menu-panel` and `menu-actions`. Missing controls are generated within `menu-actions`; existing matching controls retain their UXML layout, so changing the list cannot reorder existing UXML fields. Heading rows bind Labels, button rows bind Buttons, toggle rows bind Toggles, slider rows bind float Sliders and dropdown rows bind DropdownFields. Names must be unique across all kinds; mismatched elements are reported instead of duplicated. Advanced custom elements can use the same disposable bindings and semantic theme classes.

## Shared appearance

Color roles are Surface, Panel, Control, Text, Muted, Accent, On Accent, Border, Focus, Warning and Error. Font roles are Heading, Body and Button. Keep exactly one definition per role. A null default font retains the existing stylesheet and panel font cascade. An explicit font applies to text in that role, including nested labels and native control text. If you nest one text role inside another text element and need an independent default, assign that role an explicit default font. Approved font choices reference imported Font assets; the player cannot browse installed system fonts or supply colors/fonts.

Stable theme and choice ids are saved identities. Renaming a display label keeps player choices. Removing an id or disabling player selection makes stale choices resolve to the current default; the next player save retains only currently approved selections. Do not reuse an id for an unrelated choice. The Inspector reports duplicate ids/labels and malformed definitions. Appearance always includes Default plus the approved choices for selectable roles.

Theme changes update attached views. New Screen assets automatically use their Menu's theme. For code/UXML content, use `ggf-surface`, `ggf-panel`, `ggf-control`, `ggf-heading`, `ggf-body`, `ggf-button`, `ggf-muted`, `ggf-accent`, `ggf-on-accent`, `ggf-border`, `ggf-focus`, `ggf-warning` and `ggf-error`. Dispose the token returned by `appearance.Attach(root)` when releasing the tree.

## Automatic authoring persistence

Supported sources are writable, project-owned main `.asset` files below Assets. Menu, Screen, Theme, UiAction, UiBoolValue, UiFloatValue and UiStringValue inherit `UiAuthoringAsset`. Inspector changes to their authored defaults and callbacks, and Undo, queue only the affected dirty asset for `SaveAssetIfDirty`. Notifications on asset validation are marshalled to the Editor update thread. Saving finishes automatically and the Inspector reports its result. Runtime value changes are separate and are never written back as defaults.

Package assets, imported/vendor assets, linked directories, subassets, read-only files and transient object references are rejected with a visible reason. Move/create editable sources inside the project's UI folder. UiAction persistent targets must be persistent project assets. To call scene objects, use a scene's `UiActionListener`; configure its connection before Play. This prevents accidentally serializing a temporary scene object into a source asset.

Clean validation does not save. Entering Play does not automatically save unrelated pre-existing dirty assets. Source edits save while Play runs and flush when leaving Play, reloading assemblies or quitting. A save failure leaves a visible failed status and retry action. Player appearance reports save failure and retains the previous active selection.

Source changes refresh a host's preview. Runtime focus, current screens, popups and input leases remain transient and never become authoring data.

<!-- GEURTS-RELEASE-CONTEXT:BEGIN -->
```json
{
  "packageId": "com.geurts.gameforge.userinterface",
  "packageVersion": "0.15.10",
  "dependencies": {
    "com.geurts.gameforge.god": "0.49.0",
    "com.unity.inputsystem": "1.20.0",
    "com.unity.ugui": "2.0.0",
    "com.unity.modules.uielements": "1.0.0"
  }
}
```
<!-- GEURTS-RELEASE-CONTEXT:END -->
