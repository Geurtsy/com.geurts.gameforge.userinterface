# Current validation — 0.12.0 (Preview)

Final UI Editor133/133, native Play41/41, actual God-embedded window23/23 and real Editor/WindowsMonoLow/IL2CPPHigh integration65/65 each passed with captured exit0. The separate optional-Settings-absent fixture passed127/0/6 explicit provider skips and41/41Play; all six cooperate successfully when Settings is present. Exact source/tree equality, failure attempts, native scripted-event scope and remaining rendered/physical limitations are in the [authoring acceptance record](AuthoringValidation.md) and [evidence](AuthoringValidationEvidence.json). Users install updates manually; the live consuming project was untouched.

# Historical coordinated validation — 0.11.0 (Preview)

The coordinated Settings UX fixture passed 242/242 Edit Mode checks (130 UI, 112 Settings), 42/42 Play Mode checks (41 UI, 1 Settings), and actual Windows Mono / IL2CPP Medium / IL2CPP High runtime and fresh-process assertions. No failures or skips remain in those final runs. See [Auto Settings Menu](AutoSettingsMenu.md) and the [exact source and acceptance record](https://github.com/Geurtsy/com.geurts.gameforge.settings/blob/v0.5.0/Documentation~/SettingsUXValidation.md). Native visual/input acceptance remains unverified. Earlier records below are historical.

# Validation - 0.10.0

## Panel Renderer migration - 1 October 2026

Candidate `e5e3e89d8644a2733c893d8fdc943d59cb774dd3` passed **124/124 Editor tests** and **41/41 Play Mode tests**, with no failures or skips, in isolated background Unity **6000.6.3f1**. New coverage exercises generated prefabs, explicit component conversion, retained configuration and Menu references, Undo/Redo, refused incompatible documents, native UI reload, callback ownership and cleanup after Unity releases the old visual tree. Existing UIDocument compatibility and menu authoring suites remain enabled.

A non-development Windows x64 **IL2CPP / High stripping** player built successfully and exited 0 after **17/17 runtime checks**. It uses the real God registry, native Panel Renderer and attached UI Toolkit panel. Reload retains Main, Pause and Appearance layers, disposes old navigation, avoids repeated pause actions, and supports disable/re-enable and owner shutdown. The build reported zero errors and three TextMeshPro code-generation size warnings. Runtime-created probe PanelSettings log missing theme/ICU data warnings; this lifecycle probe does not establish rendered appearance or text quality.

All Geurts packages were installed from immutable Git commits. The fixture used God **0.25.0** (`335af4ee3f41a14144a9ab3375476a117b7ac382`), Input System **1.20.0**, uGUI **2.6.0**, Test Framework **1.8.0**, URP **17.6.0**, and separately licensed Odin **4.0.2.4** / Quantum Console **2.6.7**. UI still declares God **0.22.0** as its only mandatory Geurts dependency. Optional peers already in the fixture were retained; this run does not repeat a peers-absent installation check.

Evidence is retained in `.local/UiPanelRendererEvidence`: `EditMode4.xml`, `PlayMode2.xml`, their process exit files, `Player/BuildReport.json`, `Player/RunReport1.json`, player logs, and the two probe source files. `PanelRendererValidation.json` records hashes and the tested revision. Later release edits affect evidence/documentation only. Reproduce package tests in an isolated Git-installed Unity 6000.6.3f1 project with the licensed prerequisites and the package in `testables`, using `-runTests -testPlatform EditMode` or `PlayMode` and `-testFilter Geurts.GameForge.UserInterface.Tests`, with explicit XML/log paths and no `-quit`. Run only one Unity process against that project.

Initial attempts are retained: missing new-script metadata prevented the first import; fixture folder/importer issues affected an early Editor run; native reload exposed cleanup of already-released elements, fixed and regression-tested; the first player helper had an int/uint report-field mismatch, corrected before building. None are counted as passes. The isolated fixture's old FMOD plugin metadata was reserialized through AssetDatabase without changing vendor source or the live project.

No operation targeted the live consuming Unity Editor or installed packages. Preservation comparison found 108/114 recorded live files unchanged; six package/settings/menu/scene files changed concurrently and were left intact. Native Inspector layout, the physical upgrade-button interaction and physical mouse/keyboard acceptance remain unverified. This is an automated-tested preview, not a native visual acceptance claim. Existing scenes are converted explicitly after the user updates the package in God.

## Historical validation - 0.8.1

All checks ran in isolated background Unity 6000.3.24f1 processes. God 0.20.0 is the only mandatory Geurts dependency. Every installed Geurts package was resolved from Git; the main Settings/UI fixture excludes Audio, while the separate combined fixture supplies Audio 0.3.0 and FMOD Unity 2.03.14. Licensed Odin 4.0.2.4 and Quantum Console 2.6.7 remain private fixture prerequisites.

| Current check | Result | Retained evidence |
|---|---|---|
| Settings Editor and conditional URP suites | 81/81 passed, no skips | `.local/SettingsReleaseValidation/Evidence/EditMode.xml` |
| UI Editor and persistence suites | 112/112 passed, no skips | Same full Editor XML |
| Full mixed Editor run | 505 passed, one Unity internal AssetStoreCache import exception, six explicit God skips | Same full Editor XML; the failure is retained |
| Exact failed God reload case, fresh run | 1/1 passed | `EditMode-TransitionRetry.xml` |
| Complete UI runtime-panel and Settings safety suites | 39/39 passed: UI 38 + Settings 1, no skips | `PlayMode.xml` |
| Actual Settings + UI + native FMOD integration | 5/5 passed, no skips | `.local/BricksReleaseValidation/Evidence/combined-integration-2.xml` |

The six God skips are two Windows symbolic-link cases requiring permission 1314, three dedicated untitled-scene fixture cases and one dedicated generated-bootstrap fixture case. No failed or skipped test is counted as a pass. The mixed-run engine exception originates in Unity PackageManager.UI's `AssetStoreCache.UpdateImportedAssets`; the exact God case passed on its isolated retry without a source change.

Settings runtime candidate `534917cfc2572101d6bef9fb9fa3eae57e91a941` and UI candidate `1065ece0f8b80e582c8fc145f52a725ca7b2e674` were used for the Editor, PlayMode and combined checks. God was `ac5136fcf617fc69e43972a64132a537452ace9a`; combined Audio was `f6fcb80381ce7ca0053d4e0aea79273c05d4e0ee`. Later Settings commits add validation helpers, evidence and documentation only; the tested production source is unchanged.

The earlier two native-panel failures were reproduced before repair. Existing fixture EventSystems had already claimed the panel. The corrected tests suspend and restore those systems and let Unity create its genuine late handler. They now pass without constructing a fake handler or controlling the desktop. The current package tests also verify synchronous shutdown, hidden-view withdrawal/reconnection, category refresh and separate applied/pending preset values.

The combined checks use real slider events, actual Settings persistence and FMOD VCA base-gain readback for both startup orders, including Audio becoming ready after initial Settings loading while retaining a pending draft. The opt-in source and reproduction instructions are published with Settings under `Tests~/Integration/SettingsAudioUi`; the folder adds no package dependency.

Native rendered layouts, physical keyboard/controller input, real display/HDR/multi-monitor changes, OS dialogs, audible quality and physical audio-device loss remain unverified. The user requires background-only checks. These limits are acceptance boundaries, not reported passes. The live consuming project was not edited or upgraded by these package checks.

## Built Windows players

The final published probe source, Settings `9b8c86de5f972192dbcb5d214f14bcbbc45b2d05` and UI `1065ece0f8b80e582c8fc145f52a725ca7b2e674`, built Windows Standalone64 development players with Mono and IL2CPP. Both builds reported zero errors and zero warnings. IL2CPP used High managed stripping with shared platform settings. Both self-tests and both fresh-process reloads exited 0.

These actual built players exercise two UI Toolkit bindings sharing a pending edit, no effect before Apply, accepted-value persistence, Cancel, validated preset export and an authored receiver consumed by the imported demonstration object. A second Windows process verifies the stored value is restored. Runs use `-batchmode -nographics`; display effects are explicitly unavailable in this probe. The result does not establish visual layout or physical input.

Evidence is under `.local/SettingsReleaseValidation/Evidence/Windows-Mono2x/` and `Windows-IL2CPP/`, including `build.txt`, `configuration.txt`, both process exit JSON files, player logs, `Player/Evidence/player-tests.txt` and `reload.txt`. Initial attempts are retained separately. The completion runtime diffs also received independent code review, with no actionable finding; that review is distinct from the executed tests.

## Optional dependencies absent

A fresh isolated project resolved only God 0.20.0 and Settings 0.2.1 from Git, without UI, Audio, Diagnostics or URP. Its complete Settings Editor suite passed **78/78**, with no failures or skips (`SettingsOnly.xml`, exit 0). The fixture then replaced Settings with UI 0.8.1 from Git; God + UI compiled successfully with Settings absent (`UiOnly.log`, exit 0). No embedded package source was used. Initial import recorded an unrelated long-path stylesheet error in Unity's optional 2D tooling; it did not affect the package compilation or executed tests.

## Reproduce with Git sources

Create a disposable Windows Unity project with independent settings storage and install exact pushed commit URLs for God, Settings and UI. Add the intended packages to `testables`. Supply licensed prerequisites separately. Never embed, copy or use `file:` package sources. Keep the consumer on its previous published Git version until the validated newer version is on remote main and pinned in the catalogue.

Run background Unity with `-runTests -testPlatform EditMode` or `PlayMode`, an explicit isolated `-projectPath`, XML result and log destinations; omit `-quit` for test runs. Use one Unity process per project. Record actual exits and XML counts. Current test evidence hashes and source revisions are listed in `ReleaseValidation.json`.

Settings publishes opt-in player probe sources under `Tools~/Validation`: copy only the selected helper scripts into an isolated project's Assets and Editor folders. Keep every package installed from Git. The full probe uses optional UI and the imported Enemy Aggression sample; the separate core probe requires only God and Settings. The build helpers require `.geurts-settings-validation-fixture`. Run a fresh `--session=<unique-name>` with `--self-test`, then a separate process with `--verify-load` and the same session, both using `-batchmode -nographics`.

## Historical release checkpoints through 0.7.0

Use an isolated Unity 6000.3 project with God 0.14.0 and UI Foundations as its only Geurts packages. Supply licensed Odin Inspector 4.0.2.4 and Quantum Console 2.6.7 locally; never redistribute their assets. The implementation validation target is Windows Unity 6000.3.24f1, Input System 1.20.0, uGUI 2.0.0 and Unity Test Framework 1.6.0. The historical 0.1.0 and 0.1.1 runtime checkpoints below used God 0.12.0; they do not establish the 0.1.2 window-sizing change.

## Editable creation drafts — 0.7.0, 29 September 2026

The final Editor source passed **112/112 EditMode tests** in `UiDraftsV070-EditMode-final.xml`; **38/38 PlayMode tests** passed in `UiDraftsV070-PlayMode-attempt4.xml`. The isolated fixture remains Unity **6000.3.24f1**, minimum God **0.14.0**, Input System **1.20.0**, uGUI **2.0.0**, Test Framework **1.6.0**, Odin **4.0.2.4** and Quantum Console **2.6.7**. No runtime implementation changed beyond the version constant, so player builds were not repeated. The final Editor rerun followed wording corrections only.

New checks cover all 19 template ScriptableObjects being temporary before creation; cancellation with no files or metadata; edited and renamed Menu/Theme/Screen assets; persisted value and Panel Settings changes; internal references, copied layouts and host-prefab references after reimport; invalid names, duplicate ids, foreign transient references and destinations occupied after preparation; delayed additional-screen membership; editable Settings defaults; and window-close cleanup. Existing immediate creation, menu membership Undo/Redo and source-authoring persistence checks also pass.

Attempt 1 exposed a local-variable name collision, corrected before execution. Attempts 2 and 3 exposed an older headless window test's assumption that text-field changes dispatch without an attached native panel. That test now initializes the serialized form state and verifies headless draft preparation/completion; it does not claim physical text-input acceptance. All initial logs/reports are retained. Existing fixture assets left by the older test were preserved.

`UiDraftsV070Preservation.json` records **101 of 102** live-project file hashes/timestamps unchanged. `SCN_DevPlayground.unity` changed during the run; no operation in this workflow wrote to that live scene, and its current contents were left in place. All Unity operations targeted the isolated fixture. No consumer package installation was performed. Native rendered layout, expanded Odin fields, docking, scaling, host skins and physical input remain unverified under the no-desktop-control constraint. The pre-existing obsolete-API warning in `UiAuthoringPersistence` remains unrelated.

## Named Menu and Theme creation — 0.6.0, 29 September 2026

The package passed **105/105 EditMode and 38/38 PlayMode tests** in the isolated Unity **6000.3.24f1** fixture with minimum God **0.14.0** and the licensed prerequisites above. New checks cover exact Menu/Theme paths and names, asset reimport, persisted Theme references, distinct preference identities, invalid names, duplicate destinations, required saved Themes, preservation of a dirty Theme's unsaved state and on-disk bytes, and headless window construction with field binding and the new Menu's handoff to screen authoring. Missing Themes parents were created through the asset action in the isolated fixture.

Evidence is `MenuThemeV060-EditMode-attempt2.xml`, `MenuThemeV060-PlayMode-attempt2.xml`, their hidden process exit/log files, and `MenuThemeV060Preservation.json`. All **102 recorded live-project file hashes and timestamps** remained unchanged. Attempt 1 stopped at compilation because the new tests used Length instead of Count on read-only lists; the corrected tests and both full suites then passed. No live-project package installation or scene operation was performed.

New functionality is Editor-only; the only runtime source change is the package version constant. Player builds were not repeated. Headless window construction verifies control wiring, not rendered layout, docking, scaling or physical input. Those native visual/input checks remain unverified under the no-desktop-control constraint. The existing obsolete-API warning in `UiAuthoringPersistence` remains unrelated to this change.

## Add screens to a selected menu — 0.5.0, 29 September 2026

The package passed **88/88 EditMode and 38/38 PlayMode tests**, with no failures or skipped cases, in the existing isolated Unity **6000.3.24f1** fixture with minimum God **0.14.0**, Input System **1.20.0**, uGUI **2.0.0**, Test Framework **1.6.0**, and its existing licensed Odin/Quantum Console installation. The new Editor checks cover saved/reimported screen creation, append-only menu membership, preserved theme and initial/pause configuration, optional Back, Undo/Redo retaining the new asset, duplicate/reserved/malformed ids, missing or read-only menus, unique file destinations, menus without a Screens subfolder, and preservation of another dirty screen's on-disk bytes and unsaved state.

Evidence is `MenuScreensV050-EditMode-attempt1.xml`, `MenuScreensV050-PlayMode-attempt1.xml`, their hidden process exit/log files, and `MenuScreensV050Preservation-verified.json` in the isolated fixture's Evidence folder. All **102 live-project file hashes and timestamps** remained unchanged. The initial preservation report compared JSON-converted dates as strings; the retained verified report compares UTC ticks. No live Unity project was operated on or upgraded.

New functionality is Editor-only; the runtime source change is the package version constant. The existing `UiAuthoringPersistence` call to `EditorUtility.InstanceIDToObject` still produces its obsolete-API warning; no new compiler errors were reported. Player builds were not repeated for this Editor-only change. These hidden automated checks do not verify the native Editor window's rendered layout, docking, display scaling, host skins or physical input; those remain unverified under the no-desktop-control constraint.

## Settings from ordered controls — 0.4.0, 29 September 2026

The package passed **77/77 EditMode and 38/38 PlayMode tests**, with no failures or skipped cases, against the declared minimum God **0.14.0** (`80690bb69c627daa7a1de78cde27c293fddf81bc`). Coverage includes saved/reimported Settings row order, captions and defaults; create-only adoption preserving existing assets; dropdown validation and string callbacks; unknown-value hydration and selecting its displayed fallback; silent captured local reset; and retained legacy UXML behavior. Native-panel tests verify semantic fonts, popup-contained forward/reverse Tab through slider numeric inputs, synthetic numeric typing, explicit tab order, initial focus, cleanup and focus callbacks that transfer to independent UI or open another popup.

The complete generated Settings path passed **234/234 checks** through the real God bootstrap and host: two genuine Play sessions each with normal reload, domain reload disabled, and domain plus scene reload disabled. Each pass opens the fresh Settings screen from Main and Pause, exercises Back/caller focus and input suspension, edits/resets/reopens independent local views, and checks unchanged audio, display, quality, time scale, developer brick preferences and player Appearance preferences. A separately saved/reimported authoring variant changes the row order, captions, defaults and choices and adds local and channel-bound controls; its actual generated child and keyboard order follow those assets. Saved and reloaded dynamic string scene callbacks, theme fonts and retained actual 0.2.0/0.3.0 menu assets are also exercised.

Reports are `SettingsV040EditMode-release.xml`, `SettingsV040PlayMode-release.xml` and the six `SettingsV040*Reload*` reports. `SettingsV040Source.json` inventories 121 package and 46 fixture helper files. Initial attempts are retained: the integration check exposed composite-slider Tab looping, fixed with Unity's native per-popup focus ring and guarded layout-time focus retries. A fixture menu-switch transition was corrected to return through Back first. A native-control comparison proved the numeric typing test needed a font; the final test retains actual synthetic key input and value assertions with valid text layout. Independent source review covered the migration and focus reentrancy fixes.

Windows Standalone64 Mono and IL2CPP players both built with High managed stripping, development mode disabled, and zero errors or warnings. Each hidden `-batchmode -nographics` player passed **39/39 runtime checks**, including the saved dynamic string callback, and exited with code **0**. Process identities matched their launch and exit records. Evidence includes `SettingsV040MonoBuild.json`, `SettingsV040IL2CPPBuild.json`, both `SettingsV040Player*` runtime/exit reports and `SettingsV040Preservation.json`.

All **554 preservation comparisons** passed: hashes and timestamps for 102 live-project configuration/menu files, 98 retained legacy fixture files and 187 prior evidence files, plus unchanged hashes for the 121 package and 46 helper files used in validation. The consumer project was not operated on or upgraded. These checks used isolated hidden processes and synthetic UI Toolkit input; physical input, rendered layout and native Editor-window acceptance remain unverified.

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
