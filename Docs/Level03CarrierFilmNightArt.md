# Carrier: Trojan Film Night

Approved scope: outdoor campus film-night art (A), simplified platform layout (B), sealed non-climbable outer boundaries. No new puzzle, checkpoint, sound or Navigation changes.

## Scene

`Assets/Scenes/Level03-carrier.unity` retains the left Spider bypass, continuous floor, rail cart, Box/Spider spawn positions and upper-right UCLA exit. The optional middle island is removed. Existing left/right walls extend to the top limit; new roof and underside limits close the perimeter. Limits carry `NonClimbableSurface`: physics and silk casts hit them, but normal climbing and silk attachment reject them. Existing floor, bypass and cart remain climbable. Player motion parameters and cart physics are unchanged.

`Level03CarrierFilmNightSetup.Apply` installs the scene. Reuses the Water courtyard background and Cinzel font, Fire Rope wood/stone/glow/material. `FilmProps.png` supplies four transparent sprite regions: screen, projector, lamp and cases. All art has no colliders; moving cart art follows its existing rigidbody. Generated source and imports are recorded in the adjacent manifest.

World text is limited to USC FILM CLUB, SET THE STAGE, EXIT. Previous objective, bay text and bottom control strip are removed. Shared FormControlsHUD provides top-left bindings. The existing entrance checkpoint and chapter armor are retained.

`Level03CarrierReadability.Ready` drives an 0.8-second screen/light fade while the cart center is in the projection zone, including while moving. It reverses when the cart leaves. This remains feedback, not an exit prerequisite. The exit still responds to the controlled body touching its existing sensor.

## Validation (2026-11-23)

- Ran existing `Verify Water to Carrier to UCLA` in the user's Unity 6000.3.22f1 Editor. Real keyboard/controller movement plus actual silk ability calls crossed Water -> Carrier -> UCLA. The simplified route passed: one push, Box-to-Spider transfer, left bypass, floor travel, parked-cart climb and silk to the exit. No new completion shortcuts were injected.
- Same run verified duplicate transition rejection, one player/flow after load, old room unloading, Carrier armor on arrival, death and checkpoint retry, R-menu Cancel/resume, UCLA entry checkpoint and death/menu recovery, UCLA stage checkpoint recovery, and full chapter restart to Fire Rope.
- Ran `Verify Carrier Film Night Boundaries`. This is a separate probe test using explicit temporary body placements, not a full-route claim. Actual controlled Spider fired silk toward left/right/top boundaries without pulling or attaching, and pressed both side walls without climbing out. Four high-speed continuous-collision circle probes were blocked by the four corners. Confirmed only three world labels, collider-free art, and reversible lighting at the bay.
- Captured and inspected 1600x900 game-camera views for initial and ready lighting. Camera captures exclude overlay HUD; shared HUD component is asserted in the live scene.
- Unity imported/compiled and ran both checks. Project reference/GUID checker: 0 errors, 6 pre-existing filename/class-name warnings elsewhere.
- Serialized comparison: cart Rigidbody2D unchanged; 9 retained BoxCollider2D records unchanged, one middle-island collider removed, two boundary colliders added. Side-wall transforms intentionally extended; host prefab motion parameters unchanged.
- Did not rerun the final UCLA finale, full Fire Rope opening playthrough, packaged Web build, or mobile layouts in this pass.

## Review

Try the cart route; check that the dim projector/screen read as scenery, the scaffold reads as the movable route, and the lighting change communicates useful positioning. Try silk against both walls/top and push into the side corners. R still opens Return to Checkpoint / Restart Level / Cancel.

## Projection range revision

- Projector moved left from x=5.3 to x=4.3; suggested cart-center zone widened and shifted left to [6.4, 8.4]. Floor tape marks those center thresholds. The starting cart position remains -1.
- Rail extends to x=11.4, allowing the cart underneath the exit deck at x=10.5. Stage lighting is not an exit requirement.
- In-range movement activates a warm lens glow and triangular beam, bright screen, and small projector silhouette. All fade out over 0.8 seconds outside the range. No stopped-velocity requirement.
- Beam is a scene-owned runtime mesh, released on teardown; icon/lens use existing sprites. No new collisions or assets.
- Ran Verify Carrier Projection Routes at exact cart centers 6.4, 8.4, 10.5. Each trial performs a real push and return, then sets the cart center to the exact fixture position (never teleports the player), followed by actual controller climbing and silk, exit sensor completion and checkpoint reset. Chapter handoff is disabled in this isolated verifier. All three passed; under-exit route passes with projection off.
- Reran Verify Carrier Film Night Boundaries: actual Spider rejects walls/top, four corner collision probes pass, range endpoints project, moving in-zone remains ready, out-of-zone fades, and rail permits x=10.5. This revision did not rerun the continuous Water-to-UCLA test; that passed for the initial film-night installation above.
