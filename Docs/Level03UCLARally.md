# UCLA football rally

Approved direction: twilight campus football rally, continuing the existing painted stone, gold trim and cardinal USC palette. Changes are local to `Level03-UCLA`; shared Star equipment gains a finale display target. Navigation and other scene layouts are unchanged.

## Playable sequence

1. Occupy Fan and blow four blue U/C/L/A balls into the counterweight basket. All four open the existing entry shutter. Missed balls reset to their authored positions. The rack above is decorative and does not count.
2. Enter the stage and activate the existing `UCLA-stage` checkpoint.
3. Bubble reaches the left ceiling switch around the existing canopy. Sustained contact raises the blue cover and reveals a USC pennant.
4. Bouncy Ball lifts the central UCLA cover in four discrete impacts, revealing USC.
5. Occupy the original orange Box and move it onto the right floor plate. Sustained grounded Box pressure reveals the second USC pennant. This replaces the second Bubble/spike task.
6. Each of the three stage tasks scores once; USC 3–UCLA 0 triggers the equipped Star finale. Entry balls do not score. Left-to-right is the suggested route, not a hard ordering restriction.

The plate also accepts an abandoned Box. Passing Star/Ball/Bubble bodies do not activate it. Incomplete pressure decays when contact is lost; completed tasks latch. Retry preserves completed tasks and partial central ratchet progress, resets movable bodies, and restores Star at the latest checkpoint. Restart Level still returns to Fire Rope and clears progress.

## Visual implementation

- New generated stadium backdrop, prop atlas and horizontal USC cloth banner; provenance/import details in `Assets/Art/Level03UCLARally/asset-manifest.json`.
- Existing stone tiles, glow, Cinzel font and approved helmet/armor/spear/shield are reused.
- Decorative grass edges and yard ticks distinguish standing surfaces from the background stands.
- Gold local connections pair switches with their pennants; a framed round ceiling target and a square floor-plate marker supplement color. Larger decorative surrounds, side lamps and soft pulsing glows emphasize interactable locations without changing their colliders. The central cover has two upward impact chevrons that move with it.
- A reused wooden board above the central cover says “TAKE DOWN UCLA BANNERS. / SCORE POINTS FOR USC.” It appears on stage arrival, fades after the first scored task or ratchet step, and temporarily fades when the player overlaps its region. It stays hidden during Victory and progress-preserving retries.
- Native TMP scoreboard pulses on scoring and retains three task tally lights.
- Removed prototype room headings, instructions, slogans and bottom hints. Shared form controls remain in the top left; R still opens the shared retry menu.
- Original Fan/Box/Bubble/Bouncy Ball visual identities and ownership markers are preserved. Generated Fan and crate variants are unused. Letter balls have larger bold gold lettering with dark edging.
- After the growth-portrait card is dismissed with Stay & Celebrate, Victory is a local walk-only presentation: A/D or left/right moves the equipped Star, clamped within the stage. Gameplay bodies stay inactive, so jumping, possession and puzzle actions are unavailable. R opens the shared retry menu and pauses the walk. The glow and equipment follow the Star.
- No new sounds, attacks or checkpoint locations. Existing floor/wall bounds, left canopy and central ratchet retained; right canopy/Bubble/spikes removed for the approved Box task.

## Editor tools

- `StarFormer/Level03/Apply UCLA Football Rally`: imports/slices the art and rebuilds the approved UCLA presentation. Reuses the legacy stage builder, preserves the scene GUID and entry puzzle, and discards hand edits to the rebuilt stage; do not rerun after hand-tuning without reviewing changes.
- `StarFormer/Level03/Apply UCLA Objective and Targets`: applies only the objective board and target styling to the current saved UCLA scene; leaves puzzle objects and physical bounds intact.
- `Verify UCLA Checkpoints and Finale`: continuous synthetic-keyboard route from UCLA entry through final completion, without route teleports.
- `Verify UCLA Rally Pressure and Recovery`: explicitly placed test fixtures for pressure rules, right-first recovery and Box-to-Ball return; not a full playthrough.

## Verification

Passed in Unity 6000.3.22f1 Play Mode:

- Four-ball entry, original Fan face and occupied Star marker, Fan release, stage arrival, Bubble canopy route and interrupted switch charging.
- Original orange Box renderer and ownership marker remain visible.
- Victory Star moves both directions, stops at both stage boundaries, ignores jump/ability inputs, and pauses under the R menu. New USC cloth and bold letter balls were reviewed at game size.
- Four Bouncy Ball impacts; Return to Checkpoint at two impacts retains the left task and partial sign progress, without awarding an extra point.
- Box occupancy, grounded plate charge, both revealed USC banners, score 3–0 and equipped finale.
- Finale R menu, Cancel, Return to Checkpoint without duplicate points, and Restart Level to fresh Fire Rope with time restored.
- Focused fixtures: Star cannot activate the plate; removing Box cancels partial charge; an abandoned Box scores exactly once; right task alone cannot complete the room.
- Death after the right task preserves its score and checkpoint, resets Box position, and restores Star. Moving the occupied Box left returns to Bouncy Ball by contact, allowing a right-first route to continue.

The objective/target revision passed the existing continuous UCLA route, partial-progress retry and finale walk/menu checks. Arrival and mid-ratchet runtime captures confirm readable text and the board disappearing with progress.

1600×900 runtime captures and the Unity Game view were inspected. Prop dimensions and real alpha passed validation. Project reference check reports zero errors and six pre-existing naming warnings.

Not covered by this pass: a fresh continuous Fire Rope→Water→Carrier→UCLA run, exported Web build, performance profiling, every task ordering or display aspect ratio. The editor tests exercise real physics with automated input; visual approval and exploratory play remain the user's review.

## Growth portrait and final celebration (PR #33)

Completion now opens `Level03EndingPresentation` inside UCLA: four growth portraits, team thanks, FIGHT ON and procedural fireworks. Stay & Celebrate reveals the walk-only stage; View Celebration reopens the card. Back to Menu clears the chapter checkpoint session and loads Navigation. The card yields to Home/R and does not add attacks or sound effects. `Level03-end` is unused.

The developer accepted the ending in local Unity testing. Prior focused checks covered the card controls, walking limits, pause/retry/restart and return/re-entry without duplicate finale objects. Those checks do not replace a fresh end-to-end exported Gold playthrough. See [chapter overview](level-3.md) and [release acceptance](Gold-0.1.1.md).
