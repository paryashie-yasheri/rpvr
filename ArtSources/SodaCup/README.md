# Soda cup source

Downloaded archive: `soda-cup.zip`, original file `source/cc0 soda cup.blend`.
The original Blender file is retained here outside Unity Assets to avoid depending on Unity's Blender importer.
Exported mesh: `beach-cafe/Assets/BeachRestaurant/Models/SodaCup/SodaCup.fbx`.
Export settings: mesh objects only, apply unit scale, forward -Z, up Y, no animation. Unity materials recreated from the source blue/white/red material colors.

## Separate cup and lid

`separate_cup.py` reproduces `SodaCupSeparated.blend`, `SodaCupSeparated.png`, and the Unity `SodaCupSeparated.fbx` from the original source:

```sh
blender --background --factory-startup --python ArtSources/SodaCup/separate_cup.py
```

The existing blue cup, white lid, and red straw are the visual reference. The lid and straw stay together as one removable part. The cup has a white interior, a closed bottom, and a rounded rim. The assembled height remains 28 cm, cup height 18.4 cm, and lid diameter 12.6 cm. The cup contains 2,160 triangles and the retained lid/straw 3,150 triangles. The cup is manifold; the original lid retains its internal branching surfaces.

The required relationships are an open mouth for future soda, an independent lid pivot at its seating plane, and a matching Unity lid anchor. Review views cover the open interior, separate lid, and assembled silhouette. No new art direction or low-poly restyling was requested. The original materials and lid details are preserved.

In Unity, run `SodaCupPartsSetup.Setup()` in Edit Mode to rebuild the scene parts and their separate prefabs. The cup uses one convex tapered hitbox; the lid uses one disk hitbox, with a decorative straw. Both collider meshes use 12 sides and 44 triangles, with 1 mm contact margins to avoid the former compound-wall seams. The visible cup is hollow, but its simplified physics hull is solid; particle pouring does not require an open physics cavity. Both parts use dynamic velocity-tracked grabbing. Hold a lid near a full cup to see a translucent preview; release within 12 cm to attach it permanently, like the burger assembly. The attached lid becomes part of the cup's Rigidbody and grab collider list. Only a full, closed cup can be placed on a serving tray.

`SodaCupAssembly.fillAnchor` marks the full liquid surface at 16.9 cm. `IsClosed` and `AttachedLid` expose assembly state.

## Soda filling and preparation

`SodaFillingSceneSetup.Setup()` configures the existing drinks station and adds `SodaFillable` and the existing `CookingProgressBar` to the cup. Hold the open cup upright beneath the nozzle to fill it over five seconds. A cola stream and rising liquid surface show the fill level. Moving the cup away or tilting it pauses filling; returning it resumes the same progress. The stream stops automatically at full. Lidded cups cannot fill. Release the separate lid near the rim to snap it on after filling. Cups with `SodaFillable` only accept a lid when full, preventing permanent closure of an unfinished drink.

`IPreparationProgress` is shared by `StoveCookable`, `FryerCookable`, and `SodaFillable`. It exposes progress, readiness, activity state, status labels, and the existing `ProgressChanged`/`Ready` events. `CookingProgressBar` consumes the interface and shows FILLING/FULL for soda while retaining COOKING/FRYING/READY/BURNT for food. `ServingItem.IsPrepared` checks every preparation component in the item hierarchy. Tray acceptance and counts now reject unfinished or burnt food and require a full, lidded soda.

The dispenser body is 38 cm wide and 26 cm deep, set 9 cm behind the back counter's center. Its narrower, shorter nozzle keeps the filling position above the countertop instead of projecting into the player's workspace. Both soda setup and circular workstation setup retain this layout.

The dispenser has one inset box hitbox on its main body; its face and nozzle are decorative. The pour uses a world-space ParticleSystem with downward velocity and gravity, a soft droplet sprite, and no particle collisions. Droplet lifetime follows the distance to the rising liquid surface, and particles below that surface are culled. The effect clears when filling stops or the cup is removed. Fill amount and readiness remain driven by `SodaFillable` and `IPreparationProgress`, independent of frame-dependent particle counts.

The expanded `RPVRSodaCupSmokeTest` passed gradual filling, visible stream/liquid/UI, removal and tilt pauses, resumed filling, a single ready event, automatic shutoff, closed-cup rejection, release-to-snap, shared raw/ready/burnt food eligibility, and assembled pickup/release. The existing pickup smoke test also passed. The machine's existing UnityOpenXR editor validation exception is unrelated to these checks.

Validation: clean-process generation, fresh FBX import, and Blender MCP assembled/open-interior visual inspection. In Play Mode, run `RPVRSodaCupSmokeTest.Run()` to check independent pickup, distant release, snap preview, lid attachment, serving eligibility, and assembled pickup/release. Results go to `/tmp/rpvr-soda-cup-test.txt`. The test changes runtime objects; stop Play Mode and reopen the saved scene afterward.

Completed checks: the source `.blend` reopens, source and imported FBX both contain two meshes and 5,310 triangles, and the imported asset has no invalid vertices, degenerate faces, loose vertices, or boundary edges. Final exported perspective/front/back/left/right/top views were reviewed in `/tmp/rpvr-cup-validation/views/contact_sheet.png`; inspection data is in `/tmp/rpvr-cup-validation/metrics.json` and `source-metrics.json`. The pickup smoke test and all soda cup checks passed, including a center ray through the open mouth reaching the bottom collider. Unity reports no compile failure or current console errors. The saved scene is left in Edit Mode with the empty cup and separate lid.
