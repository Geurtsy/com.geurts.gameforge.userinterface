# Main menu and pause menu

Open **Tools → Geurts Game Forge → UI Foundations**, then **Create editable menu templates**. The new project-owned folder contains `Menu.asset`, shared `Theme.asset`, Main/Pause/Settings and confirmation screens, action channels, editable UXML layouts, Panel Settings and `MenuHost.prefab`. Existing generated menus are never overwritten.

Drag the prefab into a test scene and press Play. Settings opens the local demo; Back returns to Main or Pause. Appearance opens approved player choices. Quit opens a confirmation and exits a built player when confirmed; Unity ignores it in the Editor. Start, Continue and Restart are explicitly unconnected game hooks until you wire their action channels. Your game owns simulation pause, scene loading, saving and gameplay; the template does not invent these operations.

When menus are closed, Escape opens Pause. Resume closes the pause layer; Main Menu uses the existing confirmation and replaces the UI stack. Neither changes game time scale. To try Pause before integrating gameplay, close the initial menu through the existing host API.

Settings has audio sliders, fullscreen and quality controls, value labels and **Reset Demo**. These controls update only the open view; they do not change real sound/display/quality settings, save preferences or modify source defaults. Edit `Layouts/SettingsDemo.uxml` to change layout and initial values. Reopening or rebuilding the view starts from those values again.

Select source assets in the Project view to edit captions, button order, navigation targets, panel width/alignment, shared colors, fonts and player permissions during Play. Those asset edits save automatically. Scene/prefab wiring uses Unity's normal authoring workflow and is configured before Play. Connect game callbacks through an Action asset or a UiActionListener component's UnityEvent.

Player Appearance selections save immediately to player preferences, including when tested in Editor Play. Reset immediately removes the saved overrides so current and future developer defaults take effect. No Apply action is needed.

Mouse and keyboard remain the supported input scope. Use Tab/Shift+Tab, Return/Space and Escape. Navigation works with a paused simulation. The sample does not change time scale or gameplay input maps.
