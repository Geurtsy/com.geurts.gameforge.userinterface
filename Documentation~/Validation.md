# Validation — 0.1.0

Use an isolated Unity 6000.3 project with God 0.12.0 and UI Foundations as its only Geurts packages. Supply licensed Odin Inspector 4.0.2.4 and Quantum Console 2.6.7 locally; never redistribute their assets. The implementation validation target is Windows Unity 6000.3.24f1, Input System 1.20.0 and Unity Test Framework 1.6.0.

## Repeatable package suites

Include this package in the test project's `testables` list. Run Unity's EditMode and PlayMode test runners with namespace filter `Geurts.GameForge.UserInterface`. EditMode checks cover navigation ownership, transactional failure, per-view cleanup, preference validation/save failure/Reset/revoked choices, and exact-asset Editor persistence. PlayMode checks cover focus restoration, modal keyboard containment, paused time scale and disposed bindings on an actual panel.

## Acceptance gates beyond unit tests

- Generate editable menu templates through `MenuTemplateUtility.Create`; install the generated prefab in a game-owned scene using Unity APIs. Exercise main/pause/dialog/Appearance and a newly authored screen through native runtime UI input.
- Check 1280×720 and 640×480 output, keyboard Tab/Shift+Tab/Enter/Escape, mouse dropdowns and simulation at timeScale 0. Capture actual rendered output. Synthetic Input System device events are distinct from physical-device testing.
- Select an approved color and font, check the preference file while Appearance stays open, stop the process and restore in a new process. Reset through the UI, check immediate file removal of overrides, then restart again. Verify current/new defaults and revoked choices.
- Edit real Menu, Screen, Theme and Action source assets during Play. Do not manually call Save, Flush or MarkChanged for this test. Check automatic status/file writes while playing, leave Play and restart the Editor in a separate process. Repeat with domain reload disabled. Preserve an unrelated dirty source and scene.
- Exercise God disable/re-enable, host disable/destroy/re-enable, input suspension leases, callback disposal and focus restoration; repeat Play with domain reload enabled, disabled and combined scene/domain reload disabled.
- Compile standalone Mono and IL2CPP players with High managed stripping. Validate registration and preference serialization in the built runtime without optional peer bricks.
- Inspect the real Editor dashboard and source Inspectors at wide/narrow sizes using the shared Forge theme; verify visible save feedback and blocked-operation explanations.

These are acceptance requirements, not a blanket claim that every platform/input combination has passed. The release evidence records exact results and any remaining limits. Controller, touch and non-Windows player acceptance are outside this initial input/validation scope.
