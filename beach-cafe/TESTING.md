# Testing VR item pickup

## Three-minute playtest shift

1. Open `Assets/BeachRestaurant/Scenes/BeachRestaurant_Blockout.unity` and press Play.
2. Choose **Start Shift**. The order board timer starts at 03:00; each order randomly selects one to three different menu items. Cash increases when the bell accepts a complete matching tray.
3. Use the five labeled buttons on the under-counter stock station at the front-left of the workstation to dispense bottom buns, top buns, patties, raw fries, or empty cups onto its pickup shelf. Press a button again whenever another portion is needed.
4. Deliver matching orders before the timer reaches zero. At 00:00, the order board and end screen show total final cash and orders served. A delivery started with the bell before zero finishes its handoff and is included in the final cash.

## Playtest workflow checks

Run these checks in the main scene with Play Mode active. Start from a fresh scene so the stock pickup shelf is clear. Use the XR Device Simulator controls below, or the headset controllers. Record pass/fail for each row.

### Stock and use each ingredient

| Item | Workflow | Pass condition |
| --- | --- | --- |
| Bottom Bun | Press **Bottom**. Grab the dispensed bun and release it as the base in the burger assembly area. Check its shape against the original scene bun. | One bun appears on the pickup shelf, can be grabbed and released, and becomes the burger base. The original bun visual is still in use. |
| Patty | Press **Patty**. Grab it, place it on the grill, wait for its cook progress to reach ready, then release it onto the bottom bun. | The item cooks on the grill, shows its ready state, and snaps into the burger assembly. |
| Top Bun | Press **Top**. Grab it and release it onto the assembled patty. | The top bun snaps into place and closes the burger. The original bun visual is still in use. |
| Raw Fries | Press **Fries**. Grab the portion and place it in the fryer. Lift the fryer basket after the fries reach ready. | Fry progress advances while the fries are in the fryer; the basket transfers a ready portion to the hand, and the fries can be placed on a tray. |
| Empty Cup | Press **Cup**. Grab the cup, hold it upright under the soda spout until full, then fit a lid. | The cup fills only while upright and aligned under the spout; the lid snaps on after filling, and the soda can be placed on a tray. |

For **each** stock button, also check the dispenser cycle: press once and confirm exactly one item appears; press again while the shelf is occupied and confirm no duplicate appears; grab and move the item clear of the shelf, press again, and confirm a fresh item appears. Repeat the workflow twice for each button to catch one-shot event bindings.

### Shift clock and final cash

1. Start a fresh Play session. Confirm the title screen does not consume shift time. Choose **Start Shift** and confirm the order board shows **03:00**.
2. Pause for several seconds. Confirm the clock stops; resume and confirm it continues from the same time.
3. Deliver one complete matching order. Confirm cash increases once. Deliver an incomplete or mismatched tray and confirm cash does not increase.
4. For the end-of-shift check, start another fresh session and let the clock reach **00:00**. Confirm the results screen shows final cash and orders served, new deliveries are rejected, and the clock does not go below zero.
5. In a separate end-of-shift run, ring the bell just before **00:00** and let the handoff finish. Confirm that accepted delivery is included in the displayed final cash.

### Automated restock and pickup smoke test

With the main scene running in Play Mode, the pickup shelf clear, and the Right Controller not holding anything, run one command per item:

```sh
unity command eval --project-path /path/to/rpvr/beach-cafe 'UnityEngine.Object.FindAnyObjectByType<GameManager>().StartCoroutine(RPVRRestockWorkflowSmokeTest.Run("Bottom Bun")); return "started";'
unity command eval --project-path /path/to/rpvr/beach-cafe 'return RPVRRestockWorkflowSmokeTest.Status;'
# Repeat using Top Bun, Patty, Raw Fries, and Empty Cup in place of Bottom Bun.
```

Each item test checks all five button-to-prefab mappings and prefab components, then verifies that its button spawns exactly one item at the pickup point, the occupied shelf blocks a duplicate, XRI can grab/release the item with gravity restored, and the button can dispense again after the shelf is cleared. Each run logs the tested item's pass line and destroys its test items afterward.

Verification on 2026-12-10 (Unity 6000.6.5f1): all five item runs passed, Play Mode exited, and no test supply objects remained in the scene. The Editor reported no compilation failure. During Play Mode, the scene also emitted existing `CookingProgressBar` and XRI affordance null-reference errors plus invalid AABB messages; these did not fail the restock tests and should be investigated separately before the playtest.

## XR Device Simulator

1. Open `Assets/BeachRestaurant/Scenes/BeachRestaurant_Blockout.unity` and press Play.
2. In the XR Device Simulator overlay, press `Y` to target the right controller or `T` to target the left controller. Hold `W`, `A`, `S`, or `D` to move it horizontally and `Q`/`E` to move it vertically. The overlay shows the current bindings.
3. Move a controller close to the Patty, either bun, or Cup. Hold the left mouse button (simulated trigger) to pick it up, move the controller, then release to drop it.
4. Confirm the item follows the controller while held and falls under gravity after release. Repeat with another item or the other controller if desired.

`I`, `J`, `K`, and `L` move the player body in the keyboard locomotion controls so `WASD` remains available for controller simulation. Arrow keys remain available for player movement too.

## Automated grab/release smoke check

With the scene running in Play Mode, run:

```sh
unity command eval --project-path /path/to/rpvr/beach-cafe 'RPVRPickupSmokeTest.Run(); return "passed";'
```

The smoke test selects Patty through the Right Controller's XRI interactor, checks that its Rigidbody stays dynamic with velocity-tracked movement and continuous collision detection while held, releases it, and checks that selection clears and gravity remains enabled. It restores Patty's transform and physics state afterward. This checks the XRI grab/release path independently of simulated trigger input.

## Visual experiments and performance comparisons

Select `Visual Experiments (independent toggles)` in the main scene. The `CafeVisualOptions` Inspector has six independent switches, usable in Edit Mode or Play Mode:

| Switch | Change | Added rendering resources |
| --- | --- | --- |
| Warm Lighting | Warmer existing sun and sky/sand ambient fill | No extra lights, geometry, or shadow maps |
| Material Finishes | Matte wood/sand and brushed metal, using shared material variants | Five shared materials; no added textures or renderers |
| Beach Horizon | Static turquoise water with shallow-to-distant color bands | One opaque unlit renderer, 16 vertices, 24 triangles; no collisions or animation |
| Hot Summer Sun | Higher, brighter sun, warmer sand bounce, cooler sky fill, and a clear summer sky | Reuses the existing light and procedural skybox shader; no extra lights or post-processing |
| Surface Textures | Restrained wood grain and sand variation | Two shared 128×128 albedo tiles with mipmaps, six pre-created shared material variants; no added renderers |
| Canopy Shade | Simple diffuse/ambient shader with an approximate projected shadow from the fixed café roof | Replaces the wood/sand shading pass; no shadow map, extra geometry, additional lights, or screen-space pass |

Disable the component to restore the original lighting and material references and hide the horizon. Re-enable it to apply the selected switches. Original materials are retained unchanged. Code that changes a switch should call `CafeVisualOptions.Apply()` afterward. Inspector changes and Undo reapply automatically. Save the scene in Edit Mode to retain a selection for builds.

The Editor-only `CafePerformanceProbe` records 360 frames after 90 warmup frames. It temporarily disables the camera's tracked pose driver and uses position `(0, 1.6, -0.45)` and rotation `(18, 0, 0)` for a repeatable view, then restores the camera and tracking. Leaving Play Mode cancels a running sample and restores the camera too. It writes JSON to ignored `.utmp/performance-<label>.json` under the Unity project, outside Assets.

With Play Mode running:

```sh
unity command set_autotick --project-path /path/to/rpvr/beach-cafe --enable true --interval_ms 0 --persist false
unity command eval --project-path /path/to/rpvr/beach-cafe 'return CafePerformanceProbe.Start("baseline");'
unity command eval --project-path /path/to/rpvr/beach-cafe 'return CafePerformanceProbe.Status();'
```

Wait for `Idle`, change the switches, call `Apply()`, and start another labeled sample. Keep the Game/Scene views and viewport sizes unchanged between runs. Restore the auto-tick interval to 16 ms afterward. The probe contains no player-build code and the visual options perform no per-frame work.

These are Editor measurements, including Editor overhead. `UnityStats` may combine rendering from multiple Editor views. Main-thread timing is reported separately; GPU time is not measured by this probe. Neither Editor FPS nor Editor memory use establishes phone performance. Before increasing visual scope, profile a development build on the intended phone/headset at its actual eye resolution, while moving and using the cooking stations, and repeat after the device has warmed up. Compare each switch independently, including both CPU and GPU frame time.

### First pass measurements — 2026-11-20

Unity 6000.6.5f1, Android target, XR Device Simulator, 553×704 Game view in a remote desktop using **llvmpipe software rendering**, not the phone GPU. No Android device was connected through ADB. The probe used the same view and 90 warmup + 360 measured frames for each configuration.

| Configuration | Editor draw calls | Pass switches | Submitted triangles | Mean wall frame | Mean CPU main thread |
| --- | ---: | ---: | ---: | ---: | ---: |
| Original look, late baseline check | 104 | 12 | 38,355 | 64.74 ms | 21.18 ms |
| Lighting only | 104 | 12 | 38,355 | 62.97 ms | 21.21 ms |
| Material finishes only | 104 | 12 | 38,355 | 66.28 ms | 21.11 ms |
| Horizon only | 105 | 13 | 38,380 | 84.94 ms | 28.35 ms |
| All three experiments | 105 | 13 | 38,379 | 69.35 ms | 22.15 ms |

The added renderer accounts for one draw call, one pass switch, and 24 triangles in this view. These wall-time numbers are a software-rendered Editor reference only. Earlier baseline runs were 128.99–133.66 ms/frame, demonstrating substantial session variability; the apparent improvement from those early runs is not a game optimization. Do not infer a phone FPS or a precise feature cost from these timings. Raw runs and the before/after PNGs are kept in ignored `.utmp/` rather than imported into Assets.

Validation: all eight switch combinations restored the expected materials, ambient mode, and sun color; disabling the component restored the baseline materials, sun color/intensity, and ambient mode. The horizon mesh budget and absence of colliders were checked. The pickup smoke test passed with all three features enabled. The console had no current errors, with the expected simulator haptic warning.

### Summer sun, textures, and canopy shader — 2026-11-20

The summer pass keeps the broad low-poly color palette and adds contrast between sunlit sand and the café interior. The sun uses elevation 68° and intensity 1.35. The original light rotation, skybox, colors, and intensity are retained for restoration. Turn off the three summer switches to return to the first pass; disable the component to return to the original scene look.

The two grayscale surface tiles are generated deterministically by the Editor installer, imported with mipmaps, repeat wrapping, trilinear filtering, and Android ASTC 6×6 overrides. They are not generated during gameplay. The wood grain was reduced and the sand changed to subtle seamless noise after the first preview showed distracting repetition. Food and equipment keep their existing materials. All material changes use shared, pre-created variants and occur only when a switch is applied; there is no per-frame script work.

`MobileCanopyLit.shader` calculates the main sun and ambient lighting per vertex, samples one albedo texture, and approximates the roof shadow with a ray/rectangle intersection. Its material properties use `UnityPerMaterial`; Unity's SRP Batcher compatibility check returned 0 (compatible), with no shader compiler messages. The projection uses the current axis-aligned roof's bounds, captured by `CafeSummerSetup.Install()`. It shades wood and sand only, not moving food or equipment, and does not account for other occluders. Re-run the installer in Edit Mode after moving/resizing the roof. This is a bounded visual experiment, not a general replacement for baked or realtime shadows.

Use `Beach Restaurant > Visual Experiments > Install Summer Pass` to install or refresh the experiment in Edit Mode. `CafeVisualCapture.Capture("label", true)` writes an overview comparison; pass `false` for the counter view. Captures temporarily reposition the main camera and restore its transform and render target in a `finally` block; PNGs go to ignored `.utmp/`, outside Assets.

Research used for this pass:

- [Unity 6.6 URP performance guidance](https://docs.unity.com/en-us/engine/6000.6/manual/render-pipelines/universal-render-pipeline/introduction/configure-for-better-performance): simpler shaders and restrained lighting for lower-end mobile hardware.
- [Android lighting guidance](https://developer.android.com/games/optimize/lighting-for-mobile-games-with-unity): prefer precomputed static lighting on mobile. A real lightmap bake remains an option after the scene geometry settles; this pass tries a cheaper-to-iterate fixed-roof approximation.
- [Android texture guidance](https://developer.android.com/games/optimize/textures): small reused textures, mipmaps, and appropriate compression; ASTC is a primary option for modern Android devices, with ETC2 as a fallback for older targets.
- [Unity custom URP lighting helpers](https://docs.unity.com/en-us/engine/6000.6/manual/materials-and-shaders/shaders/writing-custom-shaders-urp/use-built-in-shader-methods/lighting): the main-light and Lambert helpers used by the canopy shader.

For this art style, the next candidates are baked contact shading/vertex-color variation and a shared palette/texture atlas as the prop set grows. Test them individually after profiling on the target phone/headset. Preserve clear food silhouettes and readable work surfaces when adding detail.

The following summer comparisons used the same 1113×704 Game view, software renderer, camera pose, and 90 warmup + 360 measured frames per configuration. The original three switches stayed enabled. An initial pre-install sample at 1115×751 was excluded from this comparison because its viewport and Editor render work differed.

| Summer configuration | Editor draw calls | Pass switches | Submitted triangles | Mean wall frame | Mean CPU main thread |
| --- | ---: | ---: | ---: | ---: | ---: |
| Summer switches off, late baseline check | 114 | 17 | 54,169 | 93.65 ms | 25.55 ms |
| Hot Summer Sun only | 114 | 17 | 54,169 | 90.73 ms | 24.63 ms |
| Surface Textures only | 114 | 17 | 54,169 | 94.02 ms | 26.71 ms |
| Canopy Shade only | 114 | 18 | 54,169 | 93.50 ms | 25.25 ms |
| All summer switches enabled | 114 | 18 | 54,169 | 90.51 ms | 24.67 ms |

The stable resource difference is one extra shader-pass switch for the canopy shader, with unchanged draw calls and triangle counts in this view. The small timing differences are not evidence of a phone speedup or a precise mobile cost. No phone was connected, GPU timing on the target device remains unmeasured, and the numbers include Editor/software-renderer overhead.

Validation: all 64 combinations of the six switches passed material, shader, texture, skybox, sun rotation/intensity, and ambient-mode checks. Component disable restored the original material references, skybox, sun color/intensity/rotation, and horizon visibility. Source materials remained unchanged. The summer pass added no renderer or light objects. Both 128×128 textures passed mipmap, non-readable, and Android ASTC import checks. The pickup smoke test passed with all six switches enabled.

### Counter surface repair — 2026-11-21

The original eight counter boxes overlapped at the same top height, causing z-fighting, especially with surface textures enabled. `CookCounterSurfaceRepair` partitions their footprint into disjoint polygons, removes interior side walls, and saves one continuous tabletop mesh with continuous top UVs. The original footprint, counter height, and all eight BoxCollider shapes/transforms are retained. Only the first tabletop renderer stays enabled; visual toggles do not re-enable the other seven.

The mesh contains 448 vertices and 208 triangles, replacing eight separately rendered 12-triangle cubes. This trades a small increase in triangles for correct non-overlapping surfaces and fewer renderers. The performance measurements above predate this geometry fix.

`RPVR > Repair Overlapping Counter Surfaces` rebuilds the mesh from the existing box colliders. Circular workstation setup also runs this repair so recreating the workstation does not bring back the overlap. The builder checks for top-face overlaps and compares footprint coverage against the original rectangles. Repeated rebuilds produced the same mesh counts and unchanged collider serialization; texture/shade toggle combinations retained one enabled tabletop renderer.

### Mobile lighting bakes — 2026-11-21

`CafeStaticBakeSetup` prepares the main scene for a compact baked-lighting pass. Sixty-three renderers across the Environment, Kiosk, Workstations, and Labels contribute to baked GI and are occlusion candidates. Renderers below Rigidbody/XR grab objects are excluded. The main directional sun uses Mixed / Indirect Only lighting with realtime shadows disabled; moving food and tools stay dynamic. `MobileCanopyLit` supports Unity lightmap UVs and baked GI.

The bake uses Progressive CPU, non-directional High Quality compressed lightmaps, 8 texels/unit, a 1024px maximum atlas, and two bounces. The completed scene produced one 256px lightmap atlas and 53 baked light probes. A 128px baked reflection probe is centered over the café; the bake also generated its cubemap. The manual reflection bake is available at `Beach Restaurant > Lighting > Bake Cafe Reflection`. Baked files are in the scene's generated subfolder and are all below 1 MB.

An occlusion-culling bake also completed, but generated 0 bytes of visibility data. The café is open to the beach, so this pass adds no culling benefit. Re-run `Beach Restaurant > Lighting > Prepare Mobile Bakes` after changing the eligible static geometry, then use Unity's lighting bake. Validate final appearance on the target headset because this scene bake captures the currently saved light and materials; runtime visual toggles that alter those inputs do not rebake GI.

### Post-bake Editor performance check — 2026-11-21

The fixed-view probe ran on llvmpipe software rendering at 553×519. With all six visual switches on: 268.38 ms mean wall frame, 334.97 ms p95, 58.27 ms mean CPU main thread, 104 draw calls, 17 pass switches, and 38,760 triangles. With all six switches off in the same session: 298.08 ms mean wall frame, 353.01 ms p95, 64.48 ms mean CPU main thread, 103 draw calls, 15 pass switches, and 38,735 triangles. The on/off timing difference is noise-level evidence only; turning features off was not faster, and the viewport differs from earlier captures.

For context, the earlier original-look check at 553×704 measured 64.74 ms mean wall frame and 21.18 ms CPU main thread. Because this post-bake run used a different viewport and Editor session, the apparent slowdown cannot be attributed to the bake or compared as a phone-performance result. A new capture at the earlier viewport size, followed by a development build on the target headset, is needed for a useful comparison. Raw post-bake runs are in ignored `.utmp/performance-post-bake-*.json`.

### Soda filling and shared preparation — 2026-11-25

In Edit Mode, run `SodaFillingSceneSetup.Setup()` to configure the existing drinks nozzle, cup liquid surface, and cooking progress bar. Hold an open upright cup below the nozzle for five seconds, remove it to pause, return to resume, then release the lid near the full cup to snap it on. An unfinished cup will not accept a lid. Soda stops automatically at full and cannot be served until lidded.

`IPreparationProgress` now unifies stove, fryer, and soda progress/readiness events. The existing bar consumes this interface. `ServingItem.IsPrepared` checks preparation components throughout an item's hierarchy. Tray acceptance checks assembly (complete burger, closed cup), while the order score separately fines undercooked, overcooked, or partially filled items.

In Play Mode, run `RPVRSodaCupSmokeTest.Run()` and inspect `/tmp/rpvr-soda-cup-test.txt`. The final run passed: open-mouth collisions, early-lid rejection, gradual fill and rising surface, visible stream and FILLING percentage, removal/tilt pause, resumed fill and single ready event, FULL display and automatic shutoff, lid preview and release snapping, serving eligibility, shared stove/fryer raw/ready/burnt checks, and assembled grab/release. `RPVRPickupSmokeTest.Run()` also passed. The existing UnityOpenXR editor validation exception remains separate from compile and gameplay results.

The soda collision setup now uses one 12-sided convex cup hull, one convex lid disk, and one inset dispenser-body box. The straw, nozzle, and front panel are decorative. Cup/lid contact offsets are 1 mm. This replaces the compound cup walls that could catch on nearby equipment. The visible cup remains hollow, while its physics hull is solid.

The pour is a non-colliding ParticleSystem with gravity and a soft droplet sprite. Lifetimes track the distance to the rising soda surface; old particles below the surface are removed, and stopping the pour clears remaining particles. Preparation progress is independent of particle counts. The updated smoke test checks collider counts and convexity, clearance under the outlet, live particles without collisions, pause/clear behavior, and two colliders on the final cup/lid assembly, alongside the existing filling/readiness tests.

The updated soda smoke test and pickup smoke test passed after migration. The in-game particle pour was visually reviewed in `/tmp/rpvr-soda-particle-pour.png`. The scene is saved with the simplified colliders and inactive particle emitter, ready to start filling in Play Mode.

### World-space menus — 2026-11-26

`CafeMenuSceneSetup.Setup()` creates the main, pause, and settings panels on a world-space canvas in the main scene. The menu appears in front of the viewer when opened and stays in world space. Main menu offers Start Shift, Settings, and Quit. Pause offers Resume, Settings, Main Menu, and Quit. Returning to Main Menu reloads a fresh shift. Escape or the controller menu button opens pause, backs out of settings, or resumes. Menu controls are activated through XR controller rays.

The world-space menu is XR-ray-only: `XRUIInputModule` has XR input enabled and mouse, touch, gamepad, and joystick input disabled; the Canvas has a `TrackedDeviceGraphicRaycaster` without a standard `GraphicRaycaster`; and Near-Far interactors have UI interaction and press actions enabled. The XR Device Simulator can validate the same simulated-controller ray path used in VR. Previous module/raycaster/hand UI states are restored when the menu closes. Checkbox decoration does not intercept row clicks.

Menus pause audio and block new gameplay grabs while preserving existing holds. Scaled time and locomotion remain active while a menu is open so headset, hands, and the simulated XR controllers can move; gameplay continues behind the menu. Closing or disabling a menu restores the previous time, audio, and cursor. Placement checks nearby solid geometry and scales the panel to keep it readable in front of equipment and the order board. Settings contain all six `CafeVisualOptions` switches: warm lighting, material finishes, beach horizon, hot summer sun, surface textures, and canopy shade. Changes apply immediately and persist under `BeachCafe.Graphics.*` PlayerPrefs keys.

FX volume and BG music volume sliders store independent normalized values through `CafeAudioSettings` under `BeachCafe.Audio.FXVolume` and `BeachCafe.Audio.MusicVolume`. Percentage labels update immediately. The `FXVolumeChanged` and `MusicVolumeChanged` events are ready for a future mixer/music implementation; the sliders do not currently control AudioSources or global listener volume.

Run `RPVRMenuSmokeTest.Run()` in Play Mode from the startup main menu, and inspect `/tmp/rpvr-menu-test.txt`. The test checks tracked XR world-space raycasts, all six toggle callbacks and preference reloads, Escape navigation, active movement with paused audio, and a fresh scene after Main Menu. It runs the pickup smoke test after Start and restores the user's original graphics preferences afterward.

Choose Start Shift before running the existing cooking or soda smoke tests, since their progress intentionally stops at the main menu.

Run `RPVRMenuRaycastSmokeTest.Run()` from the main menu and inspect `/tmp/rpvr-menu-raycast-test.txt`. It checks XR-only module settings, the tracked-device raycaster, Near-Far UI press bindings, and a tracked ray hit on Settings.

Normal Play Mode domain and scene reloads are enabled in Project Settings. The previous disabled reloads retained XR Simulation subsystem registrations and stale scene/input state across sessions. Verify duplicate `XRSimulation-*` descriptor warnings by entering Play Mode repeatedly; do not suppress warnings in package code.

The earlier menu smoke test passed settings persistence, raycasts, menu lifecycle, blocking new grabs, and resetting a fresh shift. Main/pause/settings were rendered and inspected in `/tmp/rpvr-main-menu.png`, `/tmp/rpvr-pause-menu.png`, and `/tmp/rpvr-settings-menu.png`; `/tmp/rpvr-settings-menu-ui.png` isolates the menu layer for a clear view of all six controls. Run the XR raycast smoke test against the current XR-only setup before headset validation.

### Orders, tray handoff, and scoring

The plate displays the current order as a checklist. Matching tray items cross out their line; extra items are called out separately. The bell only delivers an exact item-count match with required assemblies complete. Under/overcooked and partially filled items can still be served, but each incurs a 25-point fine. A correct item within its preparation ready range incurs no fine.

Each delivered order gives 100 base points. A tip starts at 50 and decreases linearly to zero over 90 seconds. The plate shows the current tip, cash total, and last delivery breakdown. On a valid bell press, the served tray and its items lift and move away; the game then removes them and instantiates a clean tray at the pickup spot for the next queued order. The debug order manager creates three random starting tasks, then generates another random task after each delivery. A task contains one to three different menu items.

Run `RPVROrderSmokeTest.Run()` in Play Mode and inspect `/tmp/rpvr-orders/result.txt` for checklist text and fast/slow, perfect/undercooked/overcooked score checks. Press the bell with missing or extra items to verify it reports the mismatch without advancing; complete an order to observe the handoff and new tray. The earlier soda smoke test now treats an empty sealed cup and burnt items as deliverable quality faults rather than blocking tray placement.
