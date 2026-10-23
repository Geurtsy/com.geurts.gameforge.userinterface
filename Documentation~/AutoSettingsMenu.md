# Auto Settings Menu — UI Foundations 0.12.0 (Preview)

With compatible Settings and God 0.38.3 installed and enabled, open the **Settings System** panel. Create/connect settings, then choose **Auto Settings Menu**. Select its runtime catalogue, existing UI host and menu entry, choose appearance, refresh the preview, review the connection and select **Connect to My Menu**. Save the edited scene or prefab. Apply and Cancel use the same Settings draft as manually placed settings controls.

The selected catalogue determines visible rows; hidden settings still participate in global validation and dependencies. Existing connections without a catalogue retain their all-settings behavior. The separate Settings Demo remains available. Both Panel Renderer and retained UI Document hosts are supported.

`UiSettingsMenuAuthoring` implements God's optional `IForgeSettingsMenuAuthoring` interface. Automation and the Settings panel use the same `Inspect` and `Commit` operations with an explicit `ForgeSettingsMenuRequest`; it does not require a concrete Settings assembly. Reviews name the selected navigation and persistent callbacks. Exact repeated wiring is a no-op. A conflicting route requires the explicit reviewed replacement option; an action shared with another owner or entry must be separated first. Unrelated callbacks remain intact.

Commit rechecks installed eligibility, references, serialized values and saved file bytes. It uses one Undo group, records prefab overrides and limits rollback to its own asset/component/reference changes, preserving earlier unsaved state. Errors return structured issue codes and actions. It never upgrades or rewrites every menu automatically.

Preview uses `UiSettingsScreen` and its normal row bindings with a caller-owned memory session. `UiAppearanceService.CreatePreview` neither loads nor saves preferences. Each view owns its tree/presenter and can be disposed without applying or discarding the other view's draft. File, import/export, quit and real-effect actions are unavailable. Native rendered readability, focus, scaling and physical input remain unverified.

See the [coordinated acceptance report](https://github.com/Geurtsy/com.geurts.gameforge.settings/blob/v0.5.0/Documentation~/SettingsUXValidation.md) for exact Git sources, Editor/PlayMode results, optional combinations and actual Mono/IL2CPP Medium/High player assertions. These published packages are not installed into existing consumers automatically.

<!-- GEURTS-RELEASE-CONTEXT:BEGIN -->
```json
{
  "packageId": "com.geurts.gameforge.userinterface",
  "packageVersion": "0.13.3",
  "dependencies": {
    "com.geurts.gameforge.god": "0.38.3",
    "com.unity.inputsystem": "1.20.0",
    "com.unity.ugui": "2.0.0",
    "com.unity.modules.uielements": "1.0.0"
  }
}
```
<!-- GEURTS-RELEASE-CONTEXT:END -->
