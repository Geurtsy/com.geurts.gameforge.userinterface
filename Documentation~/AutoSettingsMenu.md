# Auto Settings Menu — UI Foundations 0.15.11
## Help: key mapping and conflict popups

With Settings 0.9.0 or newer, the selected gameplay actions expose their original binding fields plus **Action / Additional bindings**. Add Binding captures another independent control; each alternate has Remove Binding. Inventory may use I, Tab, Q and 1 together. There is no preset slot count, subject to the Settings storage bounds. Original binding fields offer Change Binding and Remove Binding. Escape cancels capture.

Editing a conflicting key opens a popup immediately. Both controls are named, with their current and selected bindings and the same editable fields used by the menu. Change or remove either binding to resolve it. A newly introduced collision opens another popup in front; previous popup instances and their edits remain ready behind it. Continue becomes available when that pair is resolved and returns to the previous dialog. Return to editing closes only that dialog and keeps the shared draft. Apply remains blocked until every conflict is resolved. No automatic swap, unbind, apply or save occurs.

The existing navigator owns modality, focus and its configured stack-depth bound. At that bound, remaining collisions stay in validation and are presented after a later edit/review; data is retained. Closing Settings or withdrawing the provider releases only its own dialogs, preserving unrelated popup layers. Bindings use the same Stage/Capture APIs in authored controls, generated menus and conflict editors.

For code integration use UiSettingsBinding(service, settingId) and UiSettingsPresenter(navigator, service, appearance) with the existing bootstrap service. The presenter observes Changed and Validate; it never creates a Settings service or requires its concrete assembly. Ordinary setup uses the existing no-code Auto Settings Menu connection. Unknown codecs/providers remain visibly unavailable. Preview does not capture real input. Physical keyboard/gamepad and rendered acceptance are not certified by nonvisual checks.



With compatible Settings and God 0.49.0 installed and enabled, open the **Settings System** panel. Create/connect settings, then choose **Auto Settings Menu**. Select its runtime catalogue, existing UI host and menu entry, choose appearance, refresh the preview, review the connection and select **Connect to My Menu**. Save the edited scene or prefab. Apply and Cancel use the same Settings draft as manually placed settings controls.

The selected catalogue determines visible rows; hidden settings still participate in global validation and dependencies. Value-only notifications reuse the current category and row order and refresh the existing controls from one current Settings snapshot. Definition order, filters, and availability that affects visibility are checked before reusing the rows. Manually placed controls keep their own subscriptions. Existing connections without a catalogue retain their all-settings behavior. The separate Settings Demo remains available. Both Panel Renderer and retained UI Document hosts are supported.

`UiSettingsMenuAuthoring` implements God's optional `IForgeSettingsMenuAuthoring` interface. Automation and the Settings panel use the same `Inspect` and `Commit` operations with an explicit `ForgeSettingsMenuRequest`; it does not require a concrete Settings assembly. Reviews name the selected navigation and persistent callbacks. Exact repeated wiring is a no-op. A conflicting route requires the explicit reviewed replacement option; an action shared with another owner or entry must be separated first. Unrelated callbacks remain intact.

Commit rechecks installed eligibility, references, serialized values and saved file bytes. It uses one Undo group, records prefab overrides and limits rollback to its own asset/component/reference changes, preserving earlier unsaved state. Errors return structured issue codes and actions. It never upgrades or rewrites every menu automatically.

Preview uses `UiSettingsScreen` and its normal row bindings with a caller-owned memory session. `UiAppearanceService.CreatePreview` neither loads nor saves preferences. Each view owns its tree/presenter and can be disposed without applying or discarding the other view's draft. File, import/export, quit and real-effect actions are unavailable. Native rendered readability, focus, scaling and physical input remain unverified.

See the [coordinated acceptance report](https://github.com/Geurtsy/com.geurts.gameforge.settings/blob/v0.5.0/Documentation~/SettingsUXValidation.md) for exact Git sources, Editor/PlayMode results, optional combinations and actual Mono/IL2CPP Medium/High player assertions. These published packages are not installed into existing consumers automatically.

External file review uses one current Settings snapshot when conflicts require rows. Each row retains its own authored label, validation and explicit merge choice. Earlier appearance and integration evidence is retained in [0.15.2 validation](History/AIUsabilityValidation-0.15.2.json).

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
