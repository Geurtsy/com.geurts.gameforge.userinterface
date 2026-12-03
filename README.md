# Geurts Game Forge User Interface Foundations

**0.15.5** refreshes the open Auto Settings Menu and its bound rows from a single current Settings snapshot when row definitions are unchanged. The external-merge snapshot measurements remain in the [0.15.3 evidence](Documentation~/History/AIUsabilityValidation-0.15.3.json).

**0.15.0:** Stacked editable keybinding conflicts and alternate binding rows. Five focused UI checks pass, with zero default-policy compiler diagnostics across the shared 80-assembly fixture. See [mapping behavior and setup](Documentation~/AutoSettingsMenu.md#help-key-mapping-and-conflict-popups).

See [release capabilities and supported AI usage](Documentation~/AIUsability.md) for operation inputs and [this release validation](Documentation~/AIUsabilityValidation.json) for tested scope. Older fixture counts below are historical evidence and do not certify this release.

This release requires **God 0.49.0**. Optional peer integrations retain their existing boundaries.

Version **0.15.5 preview**. UI Toolkit menus, screen stacks, modal dialogs, focus, reusable controls and shared appearance for Unity **6000.6.3f1**. Initial input scope is mouse and keyboard.

New menu hosts use Unity's **Panel Renderer**. For an existing host with Unity's UI Document migration warning, select its **User Interface Host** component and choose **Upgrade to Panel Renderer** in Edit Mode. Open prefab assets in Prefab Mode first. The explicit operation retains Menu/Theme references and the old component's panel, UXML, ordering, enabled state and world-space configuration; it supports Undo and does not save unrelated scene changes. Legacy hosts continue to work until upgraded. Nested document hierarchies, incompatible sorting values and scripts depending on the old component require manual integration first.

Use **UI Foundations > Add screens to a menu** to select a Menu asset, enter a screen name and unique id, and **Prepare screen**. New screens use Ordered controls and the selected menu's shared theme. An optional Back button is included by default. Creation saves the new screen and its selected menu; existing screens and scene content are preserved. See [menu authoring](Documentation~/Authoring.md#add-screens-to-an-existing-menu).

**Initial preview:** available from its own Git repository through the God catalogue. Physical input remains unverified. Visual checks are not performed or required. See the current [authoring acceptance record](Documentation~/AuthoringValidation.md) and historical [validation checkpoints](Documentation~/Validation.md) for completed checks and remaining gates.

God **0.49.0** is the only required Geurts brick; its neutral contracts support optional Settings integration. Install separately licensed Odin Inspector and Quantum Console, God, then this package. Unity Input System **1.20.0** and uGUI **2.0.0** are required; uGUI supplies the native EventSystem bridge shared with Quantum Console. The menu UI uses UI Toolkit. Audio, Settings, Save and Load, Scene Loading and Diagnostics are optional and are not package dependencies. No Codex plugin or AI connection is required.

## Optional real Settings integration

With Settings System 0.5.0 installed, open its **Auto Settings Menu** area, select the runtime catalogue and existing UI host/menu/button, then **Review Connect to My Menu** and **Connect to My Menu**. Inline and pop-out previews share isolated values through the production renderer. The selected catalogue controls runtime rows while all definitions retain shared validation. The advanced `UiSettingsConnection` API remains available. It reuses that host's navigator and Appearance service. Existing demos, manual screens and immediately saved Appearance preferences are not migrated.

`UiSettingsBinding` supplies the same disposable row for generated screens and manual layouts. Edits stage in the neutral service; Apply activates and saves accepted changes. Hydration is silent. `UiSettingsStructuredViews.Register` adds an explicit codec renderer with an owned lifetime. Input capture requires a capable Settings owner and cancels when its view closes.

The preset library supports explicit capture masks, pending/applied sources, search and paging, staged selection, rename, duplicate, protected Default, confirmation before delete, and Windows import/export. Exports require an unused destination. Recovery and external merge stage a review before Apply. Keep/Revert uses the coordinator's unscaled deadline and conservative dismissal. Gamepad behavior and the full native acceptance matrix remain separate validation gates.

New UI Foundations windows prefer 1000 × 760, reduced to fit the main Unity Editor where space permits, subject to the existing 300 × 300 minimum. An already-open window keeps its size and docking; windows remain resizable.

## Create menus without code

Creation now starts with an editable **draft**. Choose a **Prepare** action, expand each asset under **Edit before creation**, and use its normal themed Odin Inspector to configure colors/fonts, screen lists, navigation, ordered controls, callbacks and value defaults. Edit filenames there too. **Create assets** writes the edited objects; **Cancel draft** discards them. Preparing drafts creates no project files or folders. Complete template drafts include Theme, Menu, seven Screens, actions, example values and Panel Settings. Drafts are temporary and are discarded when this window closes, scripts reload or Play Mode starts; existing saved assets keep their automatic Play Mode persistence.

For your own empty Menu, use **Create a Menu and Theme** in the UI Foundations window. Enter a **Theme name**, click **Prepare Theme**, configure it and click **Create assets**. Then enter a **Menu name** and click **Prepare Menu**, configure it and click **Create assets**. You can also select an existing saved Theme. The window previews the exact paths: Menus go in `Assets/_Project/UI/<Menu name>.asset`; shared Themes go in `Assets/_Project/UI/Themes/<Theme name>.asset`. Creation adds only missing parents needed for those assets and never replaces existing files. The new Menu is selected in **Add screens to a menu**; after adding screens, set its **Initial Screen Id** and assign it to your host. See [named asset authoring](Documentation~/Authoring.md#create-a-named-menu-and-theme).

For a complete template including screens and a host:

1. Open **Tools > Geurts Game Forge > UI Foundations** and choose **Prepare editable menu templates** in Edit Mode. Configure the draft assets, then click **Create assets** to save them and generate the host prefab and layout copies.
2. Add the generated `UI_UserInterface_MenuHost.prefab` to your game scene. Keep God's normal bootstrap and input setup.
3. Select a Screen asset and edit **Ordered controls**. Choose **Heading**, **Button**, **Toggle**, **Slider** or **Dropdown**, then reorder rows to build the menu. Set captions, local defaults, slider limits, dropdown choices and optional action/value assets. Existing button lists become button rows in this same list.
4. Select `DATA_UserInterface_SharedTheme.asset` to set shared semantic colors and Heading, Body and Button fonts. Enable player choice only for roles you want exposed, then list the exact approved choices.
5. Connect game behavior with `UiActionListener`, `UiBoolValueListener`, `UiFloatValueListener` or `UiStringValueListener` on a game object. Assign the same action/value asset used by the control, then wire its UnityEvent to your component. Choose a **dynamic bool**, **dynamic float** or **dynamic string** callback to receive the changed value. Your game owns settings, saves, scene transitions and time scale.

The generated menus include Settings, Appearance, Resume, return to Main Menu and Quit confirmation. Quit requests a real application exit in a built player; Unity ignores it in the Editor. Start, Continue and Restart require your game's callbacks.

Settings is an editable demo whose headings, audio sliders, fullscreen toggle, Quality dropdown, **Reset Demo** and **Back** are all rows in its Screen asset's **Ordered controls**. It uses the generated layout, so list order determines display order. Values belong only to that open view and reset when it is reopened or rebuilt. Reset Demo silently restores that view's authored local defaults. They do not change real settings, Appearance preferences or source assets. Settings opens above Main or Pause, and Back returns to its caller without resuming a paused game.

These views use the same foundation as new authored screens. Add a `ScreenAsset` to the Menu's screen list and target its unique id from a button. `appearance` is reserved for the shared Appearance view; the Settings shortcut targets the template's `settings` id. Existing menus can use **Prepare ordered Settings screen** in the UI Foundations window, configure the draft and click **Create assets**, then explicitly replace their Menu's existing `settings` entry with the new Screen asset. Older assets and customized UXML remain intact; see the [adoption steps](Documentation~/Authoring.md#adopt-this-in-an-existing-menu).

New templates also include **Controls Example** with headings, a button, a toggle and a slider. Use the same controls to build your own settings screen. Value assets share runtime values across views; your game initializes them with `SetValue` and receives user changes through typed listeners. Applying and saving real settings remains your game's choice.

## Two kinds of saved state

**Developer authoring:** project-owned Menu, Screen, Theme, Action and value `.asset` files edited in the Inspector during Play save automatically. Their Inspector shows pending, saved or failed status. Edits survive leaving Play and restarting the Editor. Undo is supported and its result saves too. There is no opt-in or copy-back step. Only changed supported source assets are saved; runtime control values, scenes, unrelated assets and package/vendor content are excluded.

**Player appearance:** choosing an approved color/font in Appearance applies and saves immediately, while the window remains open. Reset immediately removes that theme's overrides and saves, so current and future developer defaults apply. Runtime choices use God's per-brick JSON format below `Application.persistentDataPath/GeurtsGameForge`, including in Editor Play; they never change authoring assets. Invalid, removed or newly disallowed saved choice ids revert to the current default.

Host assignment and scene-object event wiring are configured before Play. These scene component fields are disabled during Play; source asset fields remain editable. Advanced UXML/USS files use Unity's normal UI Builder/file save workflow. Saving source assets can refresh the preview; navigation and focus are never saved to disk.

## Integration and diagnostics

The host uses an existing running God registry. Enable/disable the brick in God to start/stop all owned hosts. Optional gameplay action maps on the host use God's shared suspension leases; never include the UI map. No global input asset or time-scale policy is imposed.

Use `UserInterfaceHost.Open`, `OpenPopup`, `Back`, `Close`, its `Navigator`, and `ScreenNavigator.Register` for code-driven screens. `UiControls.BindButton`, `BindToggle`, `BindSlider` and `BindDropdown` return disposable registrations. Attach custom UI to `UiAppearanceService` with semantic classes to share appearance. See [authoring](Documentation~/Authoring.md), [API and Codex workflow](Documentation~/Integration.md), and [validation](Documentation~/Validation.md).

The `UserInterface` log topic and `UserInterface.Lifecycle` health check work through God's optional Diagnostics contracts. `GeurtsGameForge.UserInterface.Status` is read-only and follows God's command authorization. God's fallback command policy remains authoritative when Diagnostics is absent.

## Installation

Historical API introduction: the 0.8.1 update added optional real Settings integration through God 0.20.0. Add `UiSettingsConnection` to an existing host and wire an explicit action to `OpenSettings`. Generated views and Inspector-authored **Setting** rows share the same staged proposal. Manual rows accept a neutral definition reference or stable ID; connect Apply/Cancel to the connection's matching methods and use `RequestQuit` for a Settings-aware exit decision. `UiSettingsRenderer` assets in Resources supply required custom structured controls. `UiSettingsEmergencyInput` optionally opens Settings with an independent F10 action. Existing demos and Appearance keep their separate local/immediate contracts. Settings is still an optional peer.

This package is maintained independently in [Geurtsy/com.geurts.gameforge.userinterface](https://github.com/Geurtsy/com.geurts.gameforge.userinterface). After installing God and the licensed prerequisites, refresh God's catalogue and install **User Interface Foundations**. God installs the catalogue's immutable commit; future catalogue releases can then be checked and applied through God. A manual branch or tag selection remains a user-selected source rather than following catalogue releases.

Install only a verified immutable Git source. Source checkouts are authoring workspaces: push candidate commits for isolated validation and keep the consuming project on its previous published Git version until a newer release is on remote main and in the catalogue. Neither the package nor the sample redistributes licensed vendor assets.

See [integrated setup and current validation](Documentation~/IntegratedSetup.md) for the compatible cohort and manual update route.

<!-- GEURTS-RELEASE-CONTEXT:BEGIN -->
```json
{
  "packageId": "com.geurts.gameforge.userinterface",
  "packageVersion": "0.15.5",
  "dependencies": {
    "com.geurts.gameforge.god": "0.49.0",
    "com.unity.inputsystem": "1.20.0",
    "com.unity.ugui": "2.0.0",
    "com.unity.modules.uielements": "1.0.0"
  }
}
```
<!-- GEURTS-RELEASE-CONTEXT:END -->

Use [practical game integration](Documentation~/GameIntegration.md) for setup, use, failure handling and cleanup.

Optional shared button, panel/frame and horizontal/vertical scrollbar Sprite artwork is authored in the Theme Inspector. See [Sprite skin Help](Documentation~/Authoring.md#help-shared-sprite-skin) for typed assignments, states, fallback, custom-layout opt-out and lifetime.
