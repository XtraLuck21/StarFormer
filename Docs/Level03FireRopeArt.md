# Fire Rope — twilight welcome art

Approved direction: twilight USC castle entry, a self-illuminated Star, and the welcome copy **WELCOME / READY TO BE A TROJAN?**. The challenge board previews the later Water, Carrier and UCLA sections at the user’s request. No audio was added.

## Scope

Only `Assets/Scenes/Level03-fire-rope.unity` receives the art pass. The layout, original Collider2D objects, original body transforms, bridge hinge, possession rules, burn timing, motion settings, checkpoints, and scene handoff are retained. Navigation and the other scenes are unchanged.

`Level03FireRopeArtSetup` applies the scene-local decoration and records a before/after collider geometry comparison. It can be reapplied from **StarFormer > Level03 > Apply Fire Rope Twilight Art**. It removes its earlier decoration before rebuilding and saves only Fire Rope.

`Level03FireRopeArt` observes existing `BurnProgress`, `RopeBurned`, `WindReachesHearth`, and possession state. It owns flame meshes, char/fray feedback, embers, the Star glow and the welcome-title fade. It never changes the puzzle or physics state. Local motion uses scaled time so the existing retry menu pauses it. Owned meshes are released when the scene unloads.

## Presentation

- Low-contrast twilight woodland background; large slate masonry and separate pale walkable edges.
- A burgundy banner with gold edging and uppercase Cinzel lettering: “WELCOME / READY TO BE A TROJAN?”. Text remains editable and fades in without blocking movement.
- A larger wooden announcement board headed “THE TROJAN PATH”, with three bulleted, wood-engraved lines: “MASTER THE WATER”, “BUILD THE STAGE”, “BEAT UCLA”. Title and entries share the Cinzel font. Paper strips, numbered badges and the graduation footer are removed. This is a preview, not a progress tracker or new completion requirement.
- All ambient, proximity and Fan-possession response sentences were removed. The old proximity-notice component is disabled in this scene and its message is empty/inactive. The shared top-left form card is the only possession control prompt.
- Red/gold castle gate at the existing exit, with editable USC text and warm threshold light.
- Wooden bridge art follows the existing hinge. Scenery beyond side boundaries extends outward only; original collision edges are retained.
- Persistent golden Star halo and brighter inner Star; the glow follows the currently controlled Star marker, including Fan possession.
- Upright and wind-bent flame silhouettes, persistent char while burning is interrupted, localized embers, and rope disappearance when the original puzzle releases the bridge.
- The scene reuses the existing FormControlsHUD and collection icons from earlier levels. Its top-left card switches between Star and Fan. The bottom keyboard strip and the floating Fan control prompt have been removed; the shared HUD itself is unchanged.
- Once the rope burns through, the flame shrinks to zero over 0.55 seconds and its glow switches off, before the bridge finishes lowering. The old orange hearth-source placeholder is hidden; the hearth transform and burn logic are retained.
- The old full solution-chain text and placeholder exit text are hidden.

## Assets and provenance

`Assets/Art/Level03FireRope/asset-manifest.json` records source prompts, dimensions, transparency and import settings. Background, castle and board were generated through built-in image_gen using the approved project concept. Masonry, bridge wood and radial glow are project-authored procedural textures. Existing form sprites, possession marker, body-copy font and UI behavior are reused. Banner and board-heading lettering uses Cinzel (a classical serif approximation, not an official USC font). Its source font, static TMP atlas and SIL Open Font License are retained under `Assets/Art/Level03FireRope/Fonts`. No concept board is used as a gameplay sprite sheet.

Approved concept and review captures are stored outside Unity in `gold/maps/art` in the CSCI526 workspace. Keep these distinct from production sprites.

## Verification

The existing `Level03OpeningVerification` route was run in the user's open Unity 6000.3.22f1 Editor with simulated keyboard input and actual camera rendering. It passed after the new runtime art was installed:

- Initial spawn and death before the first checkpoint.
- Notice obeys the scene setting (no popup in this art version), retry menu pause and Cancel resume.
- Wrong-facing wind cannot burn the rope.
- Partial burning, interruption and successful resumed burning.
- Bridge lowering, physical crossing and Water safe-entry checkpoint.
- Repeated exit rejection, one player controller, and Fire Rope room unloading.
- Water checkpoint retry, death recovery, and full Level Three restart to Fire Rope.
- Actual pixel visibility of the possessed Box marker on first Water entry, resize and retry.

Subsequent final adjustments affected only decorative masonry, boundary presentation and removal of old duplicate control text. The setup's collider-geometry invariant check passed again. The final Game view was reviewed separately with the screen-space control panel visible.

The PNG inspection passed for all six textures; real alpha was verified for castle, board and glow. Unity GUID / script-reference checker returned zero errors (six unrelated pre-existing filename/class warnings). The new runtime and Editor assemblies compiled successfully.

Not verified: a WebGL/browser build, target-device performance profiling, mobile/ultrawide layouts, or a new full Fire Rope-to-UCLA playthrough. This delivery is the Fire Rope art sample and its Water handoff, not a full Level Three art pass.

## Welcome and hint revision — 2026-11-23

Runtime verification passed again for Fire Rope → Water, interrupted burning, death/checkpoint recovery and chapter restart. Additional live checks confirmed the original top-left card in Star and Fan, removal of both custom key displays, initial fire visibility and extinguished fire after bridge lowering. Screenshots include the actual screen-space HUD. A final cosmetic cleanup hides the original orange source sprite; its transform and puzzle references remain intact. No full Fire Rope → UCLA run or Web build was performed for this revision.

## Banner and challenge-board revision — 2026-11-23

The user replaced the ambient encouragement with a permanent burgundy welcome banner and three numbered challenge previews. The old proximity component is disabled, its text is empty/inactive, and the runtime caption branch is removed. Fan possession adds no extra sentence. The existing route verifier now checks the notice against its enabled/disabled scene setting. The real Fire Rope → Water route, interruption/resume, retries and chapter restart passed again. Runtime inspection confirmed no old response text at entry, Fan possession or bridge-down, and confirmed the flame still extinguishes. Final layout checks cover all seven heading/board text bounds after the title box and board margins were adjusted.

Font source and license: https://github.com/google/fonts/tree/main/ofl/cinzel (SIL OFL 1.1, bundled). This is an editable collegiate approximation, not an official USC wordmark.

## Wood-engraved board refinement — 2026-11-23

The board now uses Cinzel consistently for its title, entries and bullet glyphs. Warm wood-colored letter faces with a narrow dark upper edge suggest shallow carving. The wooden surface remains visible behind every entry, with no paper strips, numerical badges or footer. This is a presentation-only adjustment; no runtime puzzle code or collision geometry changed. Validation for this refinement checks the actual Game view, font consistency and text bounds; the full route is not rerun for this typography-only change.
