# Validation — 0.3.0

Use an isolated Unity 6000.3 project with God 0.14.0 and UI Foundations as its only Geurts packages. Supply licensed Odin Inspector 4.0.2.4 and Quantum Console 2.6.7 locally; never redistribute their assets. The implementation validation target is Windows Unity 6000.3.24f1, Input System 1.20.0, uGUI 2.0.0 and Unity Test Framework 1.6.0. The historical 0.1.0 and 0.1.1 runtime checkpoints below used God 0.12.0; they do not establish the 0.1.2 window-sizing change.

## Ordered controls and typed value hooks — 0.3.0, 29 September 2026

The frozen 0.3.0 package passed **62/62 EditMode and 27/27 PlayMode tests**, with no failures or skipped cases, against the declared minimum God **0.14.0** (`80690bb69c627daa7a1de78cde27c293fddf81bc`). The suites cover legacy button serialization, mixed-control ordering, noninteractive headings, persistent typed callbacks, silent hydration, shared values across views, finite slider limits, source/default preservation, session reset, and cleanup after closing, disabling, destroying or rebinding a listener. Existing font, navigation, appearance and Settings regressions also pass.

The generated seven-screen menu passed **180/180 checks** through the real God bootstrap and host: two genuine Play sessions for each of normal reload, domain reload disabled, and domain plus scene reload disabled. Scene listeners used saved and reloaded dynamic bool/float UnityEvents. Each pass verified current values on reopening, exactly one response per change, silent reset/hydration, the actual unmodified 0.2.0 menu assets, and unchanged real audio/display/quality/time-scale and Appearance preferences. Runtime overrides were deliberately left at the end of each pass to verify fresh defaults in the next session.

Windows Standalone64 Mono and IL2CPP players both built with High managed stripping, development mode disabled and zero build errors or warnings. Each hidden `-batchmode -nographics` player passed **30/30 runtime checks** and exited with code **0**; each report's process id matched the launched process. This includes dynamic bool/float scene callbacks surviving IL2CPP stripping.

Evidence includes `ControlsV030EditMode-verified.xml`, `ControlsV030PlayMode.xml`, the six `ControlsV030*Reload*` reports, both `ControlsV030*Build.json` summaries, and `ControlsV030PlayerMono` / `ControlsV030PlayerIL2CPP` runtime and exit reports. `ControlsV030Source.json` inventories 111 package and 38 fixture helper files. Initial compilation/test reports are retained: the test assembly reference and old God fixture helper were corrected, the raw legacy JSON fixture used the appropriate loader, and its control assertion was scoped to avoid mistaking a ScrollView scrollbar for a menu slider. The appearance save-failure regression now runs on an attached runtime panel instead of opening an Editor window.

All validation ran in the marked disposable fixture without desktop automation. The 45 recorded legacy asset files retained their hashes and timestamps. Of 57 read-only live-project baseline files, 56 retained both; a Diagnostics settings JSON changed during the run and was left untouched by this work. The consumer project was not operated on or upgraded. These checks use direct UI Toolkit events/value setters and do not establish physical input, rendered layout or native Inspector acceptance; those gates remain open.

## Common menu actions and Settings demo — 0.2.0, 28 September 2026

The frozen 0.2.0 source passed **41/41 EditMode and 20/20 PlayMode tests**, with zero failed or skipped tests, against the declared minimum God **0.14.0** (`80690bb69c627daa7a1de78cde27c293fddf81bc`). This includes the existing font regressions, legacy serialized action numbers, common action routing, quit callback ordering and disposal, imported editable Settings UXML, view-local control values, Reset, detach/reattach and shared theme refresh. The four initial runtime failures were synthetic-submit focus errors in the new test helpers; correcting those helpers resolved them without changing production code. Initial reports are retained separately.

A fresh six-screen template also passed **24/24 generated-menu checks** through the real God bootstrap and host in isolated Editor Play. These cover Main/Pause Settings callers, Back focus, pause callbacks, gameplay-only input suspension, all demo controls and Reset, and unchanged real audio/display/quality settings, preferences and source assets. The fixture's first attempt needed an explicit prefab-instance override recording before saving its scene; that fixture-only correction is separate from package behavior.

Reports are `Evidence/CommonMenuEditMode.xml`, `Evidence/CommonMenuPlayMode.xml` and `Evidence/CommonMenuGeneratedPlay.json`. `Evidence/CommonMenuSource.json` records 91 Runtime/Editor/Tests/package files with SHA-256 inventory `794211131DDE562B85EFB9C024E930A2DA1F6A18CD2693A2336744AD0472346F`. Import reported the pre-existing obsolete `InstanceIDToObject` warning in `UiAuthoringPersistence.cs`; it reported no compile errors.

The Windows Standalone64 Mono player built with High managed stripping, development mode disabled and zero build errors or warnings. A separately launched hidden `-batchmode -nographics` player then passed **28/28 checks**, including the same Settings/caller/input checks, Quit cancellation, reopening confirmation and activation of the generated production Quit button. No exit callback was substituted. Its `Application.quitting` marker was followed by actual process termination with exit code **0** within the bounded timeout. Reports are `Evidence/CommonMenuMonoBuild.txt`, `Evidence/CommonMenuHeadlessQuit.json` and `Evidence/CommonMenuHeadlessQuitExit.json`.

The same source also built a Windows Standalone64 IL2CPP player with High managed stripping, development mode disabled and zero build errors or warnings (`Evidence/CommonMenuIL2CPPBuild.txt`). That IL2CPP player was not launched; the process-exit proof above applies to Mono.

All checks use isolated background processes and direct UI Toolkit events or local control values. They do not establish physical input, rendered layout or complete native Editor-window acceptance. The open consumer project was not operated on or upgraded; all 57 recorded scene, settings, build-profile and package files retained their hashes and timestamps (`Evidence/CommonMenuLivePreservation.json`). In-memory dirty state was not inspected.

## Font correction — 0.1.1, 26 September 2026

Four new runtime-panel regressions failed against the original font application: Unity continued resolving the inherited font definition instead of the chosen or developer-default font. After the correction, **37/37 EditMode and 11/11 PlayMode tests passed**, with zero failed or skipped tests.

The regressions verify effective font resolution and changed glyph widths for Heading, Body and Button, nested labels and native dropdown text, Body-only selection, Default, Reset and developer-default changes. Test-only Courier New and Times New Roman fonts provide distinct measurements in the Windows fixture; product choices still use developer-approved imported assets. The tests run on a real `UIDocument` panel in hidden batch mode, without desktop input, screenshots or player launches. Results are recorded in `Evidence/FontRegressionBefore.xml`, `Evidence/FontFixEditMode.xml` and `Evidence/FontFixPlayMode.xml`.

The frozen source inventory is recorded in `Evidence/FontFixSource.json`: 81 source/package/test files, SHA-256 `3A8A39EF012E53EC25249DA6BA018EA56D126DB6FA6B198272F33484AC8D8203`. These automated checks establish the font correction within their tested scope; the native acceptance gates listed below remain open.

The same source also built Windows Standalone64 Mono and IL2CPP players with High managed stripping, development mode disabled, and zero reported build errors or warnings. Both builds used hidden `-batchmode -nographics`; neither player was launched. Reports are `Evidence/FontFixMonoBuild.txt` and `Evidence/FontFixIL2CPPBuild.txt`.

## Initial preview checkpoint — 26 September 2026

Version 0.1.0 is the initial catalogue preview from the standalone package repository. Catalogue availability is distinct from completion of the native acceptance gates below. The final source snapshot, including the initial EventSystem focus hookup and dropdown contrast changes, passed **37/37 EditMode tests and 7/7 PlayMode tests**, with zero failures or skipped tests. This includes two late-panel focus/ownership regressions and the actual native dropdown-tree theme regression. The suites completed at 04:31:30 UTC and 04:31:59 UTC respectively.

The isolated fixture records this snapshot in `Evidence/UnattendedFinalSource.json`: base commit `37f54f8a8f5cc882421aa50a5ffa24be88ab2d8a` plus local changes, 81 tracked Runtime/Editor/Tests/package files, and inventory SHA-256 `A44AB172F6321FEC4BADB0233CD399ABDF31A3F1CE72021EBBE1D0AFF341217F`. That source was committed as `671527db8d3a2995e0e1dc907817afbd72b56898` and merged through [PR #1](https://github.com/Geurtsy/com.geurts.gameforge.userinterface/pull/1). Only release documentation changed before the initial 0.1.0 publication; later corrections have their own checkpoints above.

The same unchanged source inventory compiled successfully into Windows Standalone64 Mono (`Mono2x`) and IL2CPP players, each with **zero reported build errors or warnings**. Both actual build reports record High managed stripping and development mode disabled. The builds ran unattended with `-batchmode -nographics`; results are recorded in `Evidence/MonoBuild.txt` and `Evidence/IL2CPPBuild.txt`. Neither final player was launched. Runtime and rendered acceptance of these final builds remain pending.

Earlier evidence applies to the source before the final dropdown contrast adjustment:

| Surface | Verified result |
| --- | --- |
| Package suites | 36 EditMode and 7 PlayMode tests passed. |
| Real God/host lifecycle | 20 checks passed in each of three configurations: normal reload, domain reload disabled, and domain plus scene reload disabled (60 total). |
| Source authoring persistence | Real Play authoring and separate Editor restart passed with domain reload enabled and disabled, including Undo/Redo, targeted saves and unrelated dirty asset/scene preservation. |
| Windows Mono | Build succeeded with zero reported build errors or warnings. Four separate player phases passed 45, 11, 13 and 8 checks (77 total), covering immediate saves, process restart, Reset, custom authored screens and paused simulation. |
| Rendered layout | Captures at 1280×720 and 640×480 supported main/pause/dialog/Appearance layout review. Dropdown captures exposed unreadable contrast and arrow visibility, addressed by the subsequent source fix. |

The player harness injects synthetic Input System mouse and directional/submit/cancel keyboard state through the real runtime UI. It does not establish physical-device or OS Tab/Shift+Tab acceptance. The final dropdown appearance has not been rechecked in a rendered player, and the updated initial keyboard hookup has not completed manual OS-input acceptance. Interactive validation is stopped; these gates remain open. No final player runtime, complete native Editor UI, full acceptance or consumer-installation pass is claimed.

## Repeatable package suites

Include this package in the test project's `testables` list. Run Unity's EditMode and PlayMode test runners with namespace filter `Geurts.GameForge.UserInterface`. EditMode checks cover navigation ownership, transactional failure, per-view cleanup, preference validation/save failure/Reset/revoked choices, exact-asset Editor persistence, legacy control serialization, typed value defaults, finite ranges, session reset and listener rebinding. PlayMode checks cover focus restoration, late-created native EventSystem panel selection without overriding another UI, modal keyboard containment, paused time scale and disposed bindings on an actual panel. Mixed-control tests also exercise ordered noninteractive headings, silent hydration, multiple synchronized views, range clamping, typed scene callbacks and cleanup after closing a view.

## Acceptance gates beyond unit tests

- Generate editable menu templates through `MenuTemplateUtility.Create`; install the generated prefab in a game-owned scene using Unity APIs. Exercise main/pause/dialog/Appearance and a newly authored screen through native runtime UI input.
- Check 1280×720 and 640×480 output, keyboard Tab/Shift+Tab/Enter/Escape, mouse dropdowns and simulation at timeScale 0. Capture actual rendered output. Synthetic Input System device events are distinct from physical-device testing.
- Select an approved color and font, check the preference file while Appearance stays open, stop the process and restore in a new process. Reset through the UI, check immediate file removal of overrides, then restart again. Verify current/new defaults and revoked choices.
- Edit real Menu, Screen, Theme and Action source assets during Play. Do not manually call Save, Flush or MarkChanged for this test. Check automatic status/file writes while playing, leave Play and restart the Editor in a separate process. Repeat with domain reload disabled. Preserve an unrelated dirty source and scene.
- Exercise God disable/re-enable, host disable/destroy/re-enable, input suspension leases, callback disposal and focus restoration; repeat Play with domain reload enabled, disabled and combined scene/domain reload disabled.
- Compile standalone Mono and IL2CPP players; use High managed stripping for IL2CPP. Validate registration and preference serialization in the built runtime without optional peer bricks.
- Inspect the real Editor dashboard and source Inspectors at wide/narrow sizes using the shared Forge theme; verify visible save feedback and blocked-operation explanations.

These are acceptance requirements, not a blanket claim that every platform/input combination has passed. The release evidence records exact results and any remaining limits. Controller, touch and non-Windows player acceptance are outside this initial input/validation scope.
