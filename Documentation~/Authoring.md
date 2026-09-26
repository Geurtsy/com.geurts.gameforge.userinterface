# Menu authoring — 0.1.1

`MenuTemplateUtility.Create("Assets/_Project/UI/MyMenus")` and the Editor window's template button create the same project-owned assets and prefab. The destination must be a new folder. Creation does not edit an open scene or Build Profile.

## Screens and buttons

The Menu asset lists screens by reference and selects initial/pause ids. Each Screen asset has an id, heading, description, maximum width, alignment, vertical/horizontal button layout, initial focus, dismissibility and ordered button list. Each button names an element, optionally replaces its caption, chooses an action and can invoke a game action asset after successful navigation. Enable Primary to use the shared Accent/On Accent colors; the starter Start, Resume and Confirm buttons demonstrate this.

Actions: open a screen, open a modal popup, replace the whole stack, Back, close the top view, close all views, Appearance, or invoke a game action. Back respects dismissibility; explicit Close does not. Replacement validates the new view before releasing the old stack. Popups block the underlying view and contain keyboard Tab/Shift+Tab. Closing restores focus where possible. Escape cancels the top dismissible view; with no view open it opens the configured pause popup.

Leave Layout empty for a generated menu, or use a VisualTreeAsset. Standard template names are `menu-title`, `menu-description`, `menu-panel` and `menu-actions`. Buttons missing from the UXML are generated within `menu-actions`; existing matching buttons are bound by name. Keep binding names unique. Advanced custom elements can use the same disposable control bindings and semantic theme classes.

## Shared appearance

Color roles are Surface, Panel, Control, Text, Muted, Accent, On Accent, Border, Focus, Warning and Error. Font roles are Heading, Body and Button. Keep exactly one definition per role. A null default font retains the existing stylesheet and panel font cascade. An explicit font applies to text in that role, including nested labels and native control text. If you nest one text role inside another text element and need an independent default, assign that role an explicit default font. Approved font choices reference imported Font assets; the player cannot browse installed system fonts or supply colors/fonts.

Stable theme and choice ids are saved identities. Renaming a display label keeps player choices. Removing an id or disabling player selection makes stale choices resolve to the current default; the next player save retains only currently approved selections. Do not reuse an id for an unrelated choice. The Inspector reports duplicate ids/labels and malformed definitions. Appearance always includes Default plus the approved choices for selectable roles.

Theme changes update attached views. New Screen assets automatically use their Menu's theme. For code/UXML content, use `ggf-surface`, `ggf-panel`, `ggf-control`, `ggf-heading`, `ggf-body`, `ggf-button`, `ggf-muted`, `ggf-accent`, `ggf-on-accent`, `ggf-border`, `ggf-focus`, `ggf-warning` and `ggf-error`. Dispose the token returned by `appearance.Attach(root)` when releasing the tree.

## Automatic authoring persistence

Supported sources are writable, project-owned main `.asset` files below Assets. Menu, Screen, Theme and UiAction inherit `UiAuthoringAsset`. Inspector changes and Undo queue only the affected dirty asset for `SaveAssetIfDirty`. Notifications on asset validation are marshalled to the Editor update thread. Saving finishes automatically and the Inspector reports its result.

Package assets, imported/vendor assets, linked directories, subassets, read-only files and transient object references are rejected with a visible reason. Move/create editable sources inside the project's UI folder. UiAction persistent targets must be persistent project assets. To call scene objects, use a scene's `UiActionListener`; configure its connection before Play. This prevents accidentally serializing a temporary scene object into a source asset.

Clean validation does not save. Entering Play does not automatically save unrelated pre-existing dirty assets. Source edits save while Play runs and flush when leaving Play, reloading assemblies or quitting. A save failure leaves a visible failed status and retry action. Player appearance reports save failure and retains the previous active selection.

Source changes refresh a host's preview. Runtime focus, current screens, popups and input leases remain transient and never become authoring data.
