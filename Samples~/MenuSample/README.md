# Main menu and pause menu

Open **Tools → Geurts Game Forge → UI Foundations**, then **Create editable menu templates**. The created folder contains `Menu.asset`, shared `Theme.asset`, three Screen assets, action channels, editable UXML layouts, Panel Settings and `MenuHost.prefab`.

Drag the prefab into a test scene and press Play. Start closes the main menu and raises `StartRequested`. Escape opens the pause menu. Resume closes it; Appearance opens the approved player choices; Main menu opens a confirmation dialog. The game owns simulation pause, scene loading and Start/Return behavior.

Select source assets in the Project view to edit captions, button order, navigation targets, panel width/alignment, shared colors, fonts and player permissions during Play. Those asset edits save automatically. Scene/prefab wiring uses Unity's normal authoring workflow and is configured before Play. Connect game callbacks through an Action asset or a UiActionListener component's UnityEvent.

Player Appearance selections save immediately to player preferences, including when tested in Editor Play. Reset immediately removes the saved overrides so current and future developer defaults take effect. No Apply action is needed.

Mouse and keyboard are the supported input scope for 0.1.0. Use Tab/Shift+Tab, Return/Space and Escape. Navigation works with a paused simulation. The sample does not change time scale or gameplay input maps.
