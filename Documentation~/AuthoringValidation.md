# UI Foundations 0.12 authoring validation

The audited owner was main `c909487a8be594738fe3ee1f7a75db84d6b5dab2` (0.11.0). Final production/test candidate `b1bb842b714134eb61cb2bb520712d8c64f5e3bb` was checked against exact Commandments 0.44.9 `81356a36fb6df7a75455558ca6d4c03cdf73dcc6`, with God 0.33.1 and licensed Odin 4.0.2.4 / Quantum Console 2.6.7 in isolated Windows Unity 6000.6.3f1 (45d8eee7de74) fixtures. See [exact evidence](AuthoringValidationEvidence.json) for hashes, immutable peers, attempts and source equivalence.

| Acceptance scope | Result |
| --- | --- |
| Final complete UI Editor assemblies, optional Settings present | 133 selected, 133 passed, 0 failed/skipped, exit 0 |
| UI native Play Mode assembly | 41/41, exit 0 |
| Final optional Settings/Diagnostics/SceneLoading absent Editor fixture | 133 selected, 127 passed, 0 failed, 6 explicit Settings-provider skips, exit 0 |
| Same absent-fixture native UI Play Mode | 41/41, exit 0 |
| Final actual God-embedded native window | 23/23, exit 0 |
| Actual integrated Editor Play probe | 65/65, exit 0 |
| Windows x64 Mono, Low stripping | 65/65, exit 0; build 0 errors / 13 warnings |
| Windows x64 IL2CPP, High stripping | 65/65, exit 0; build 0 errors / 16 warnings |

Source checks reuse actual runtime slider/dropdown/depth predicates without altering authored data. Independent cached findings precede collapsed sections and remain on inactive workflow tabs; multi-object/context correction, Undo and external serialized-object changes are covered. Read-only preflight leaves an actual referenced channel's initialization state and bytes untouched. Explicit custom-layout admission rejects missing/wrong native control names/types before any write, without subscribing runtime bindings or logging ordinary data errors as exceptions.

Native window checks use actual Toolkit panels and scripted native text/button/tab submission, not source styling alone. They cover closed-header text/icons, independent God ownership, package-action suppression after reconstruction, retained draft values and controls, pinned Create/Cancel/results, actual cancellation, actual no-code Theme creation and Menu handoff, Back cleanup, and preservation of scene arrangement, dirty state, scene objects and settings bytes. The additional final Editor regression verifies that actual serialized-object change events update the hidden draft's admission and inactive-tab summary without polling or replacing controls. Early disposal prevents late GUI reacquisition and releases owned Odin Inspectors, caches and schedules.

Generated source content uses registered DATA/PANEL/UXML/TSS/UI names. Serialized ids, supported interfaces, explicit custom API filenames, authored assets/GUIDs, fixed packaged resource/template paths and established navigation ids are retained. The original creation, reimport, persistence, Undo, callback, migration and optional Settings cooperation assertions stay enabled. All six Settings-dependent Editor cases pass with Settings 0.5.0 present. Absence is checked separately; its skipped cooperation tests are not counted as passes.

The 65-case real Editor/player probes use native serialized Panel Renderer content generated through the public template API, persisted typed scene callbacks and real bootstrap/content replacement. They exercise ordered local demo values, silent hydration, exact-once slider/action callbacks, release of obsolete controls, supported host APIs, shared Appearance opening, host disable/re-enable and God restart. The original 38 peer checks remain, including unreferenced installed Audio/SaveLoad discovery through God 0.33.1's supported build-preservation roots. The additional console-cooperation checks activate the real configured console with its singleton disabled, invoke the production pause callback and panel-recipient retry, confirm active-console suppression without a selected EventSystem recipient, then verify pause/resume after deactivation. These are scripted native callback checks; they do not certify physical keyboard/IME/focus behavior.

Both final players, the actual Editor probe, native Editor/Play and embedded checks use source `b1bb842b714134eb61cb2bb520712d8c64f5e3bb`. The earlier 58-case Windows results at 0118 are retained historically; they did not cover the demonstrated configured-console gap F13. Both players were rebuilt for the corrected Runtime and extended native console checks. Later release documentation changes do not replace that exact source evidence.

Failed compiler, filename-expectation and isolated-fixture preparation attempts are retained and explained in the JSON. No vendor or installed-cache source patch, weakened assertion, live consumer update or unrelated scene/settings edit was used to obtain a pass.

Full rendered appearance, scale/skin/small-window acceptance and physical input/device/IME/gamepad behavior remain unverified. Scripted native events do not establish those observations. These results certify the recorded scope; Settings/BigBang adoption, optional FMOD/passive adapter and final framework work remain separate. BigBang's dependency exemption remains in force. Users install published package updates manually.

To repeat package checks, use an isolated Unity 6000.6.3f1 project with the documented licensed prerequisites and immutable God/UI sources, add UI to `testables`, provide the standard `Assets/_Project/UI` validation folder, and run both UI Edit Mode assemblies plus its Play Mode assembly with explicit XML/log outputs and one worker per project. Use a separate provider-present and provider-absent fixture. Full player/native-window probes are recorded programme-owned fixture operations; their source hashes and exact outputs are retained in the audit record.
