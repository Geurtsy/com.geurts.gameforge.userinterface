# Main menu and pause menu

Open **Tools → Geurts Game Forge → UI Foundations**, then **Create editable menu templates**. The new project-owned folder contains `Menu.asset`, shared `Theme.asset`, Main/Pause/Settings, a Controls Example and confirmation screens, action and value channels, editable UXML layouts, Panel Settings and `MenuHost.prefab`. Existing generated menus are never overwritten.

Drag the prefab into a test scene and press Play. Settings opens the local demo; Back returns to Main or Pause. Appearance opens approved player choices. Quit opens a confirmation and exits a built player when confirmed; Unity ignores it in the Editor. Start, Continue and Restart are explicitly unconnected game hooks until you wire their action channels. Your game owns simulation pause, scene loading, saving and gameplay; the template does not invent these operations.

When menus are closed, Escape opens Pause. Resume closes the pause layer; Main Menu uses the existing confirmation and replaces the UI stack. Neither changes game time scale. To try Pause before integrating gameplay, close the initial menu through the existing host API.

Settings has audio sliders, fullscreen and quality controls, their native displayed values and **Reset Demo**. Select `Screens/SettingsDemo.asset` and edit **Ordered controls** to change headings, captions, order, ranges, dropdown choices or defaults. Its Layout is empty so these rows build the view. These controls update only the open view; they do not change real sound/display/quality settings, save preferences or modify source defaults. Reset Demo silently restores local defaults; reopening or rebuilding the view starts from those defaults again.

For an older menu, choose **Create ordered Settings screen** in the UI Foundations window. Copy any desired customizations into the new Screen, then replace only the old `settings` entry in your Menu's Screens list. Existing customized assets and UXML are retained. New templates no longer copy the old Settings UXML; the packaged legacy layout remains supported.

Open **Controls Example** to try an ordered list containing headings, a toggle, a slider and buttons. Select its Screen asset and edit **Ordered controls** to add, remove or reorder any of these kinds. Headings divide the list into sections and do not receive keyboard focus. The example's values are session-local and its action is unconnected; none of them changes or saves real game settings.

To connect a toggle, assign a **Boolean Value** asset and add a **Ui Bool Value Listener** to your scene. Assign the same asset to the listener and connect its **On User Changed** event to a method accepting a bool. Sliders use **Float Value** and **Ui Float Value Listener** with a dynamic float event. Dropdowns use **String Value** and **Ui String Value Listener** with a dynamic string event. Buttons use an Action asset and **Ui Action Listener**. Your game can call a value asset's `SetValue` to display its current setting without firing the user-change event; the game owns applying and saving changes. Reset Demo only resets controls without shared value assets.

Select source assets in the Project view to edit captions, control order, navigation targets, panel width/alignment, shared colors, fonts and player permissions during Play. Those asset edits save automatically. Runtime toggle/slider/dropdown values do not alter saved authoring defaults. Scene/prefab wiring uses Unity's normal authoring workflow and is configured before Play.

Player Appearance selections save immediately to player preferences, including when tested in Editor Play. Reset immediately removes the saved overrides so current and future developer defaults take effect. No Apply action is needed.

Mouse and keyboard remain the supported input scope. Use Tab/Shift+Tab, Return/Space and Escape. Navigation works with a paused simulation. The sample does not change time scale or gameplay input maps.
