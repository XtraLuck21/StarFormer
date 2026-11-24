# Water courtyard and Trojan equipment milestones

Approved direction: twilight Trojan Fountain Court, fixed wooden rule board, matching purple Trojan profile medallions and cardinal/gold USC shields. Dashed links remain visible around the upper and right edges of the hint board. No audio added.

## Behavior

- Water's layout, collider bounds, body parameters, aperture seal, water transfer and two latched contact tasks remain unchanged. The central platform still has its original low passage beneath it.
- The existing water shaders continue animating settled water and the active supply route. Closed branches do not falsely show directional supply. Brass pipe casings distinguish water routes from dashed mechanism links.
- Purple mechanism and corresponding exit latch share a Trojan medallion. Gold mechanism and corresponding exit latch share a USC shield. Each door emblem starts with a small padlock centered over it. When its task latches, the signal travels for 0.85 seconds, the lock shakes left/right twice over 0.60 seconds, then fades over 0.30 seconds. The original bolt retracts immediately; this visual sequence never delays gameplay. Duplicate feedback does not restart the animation, and pause freezes it. There are no checkmarks or LOCKED/RELEASED captions. Each activation sends one brief signal along its dashed route.
- The castle door says "EXIT", centered lower inside the doorway. Only after both tasks latch, the entire castle and a warm halo pulse gently on a 1.8-second cycle. The private material provides actual building brightness beyond the clamped sprite vertex tint; the glow pauses with gameplay and resets on reload.
- The wooden rule board uses larger editable Cinzel text: "Water can lift or limit. / Master water to unlock / every form's full potential." Pictograms and the separate USC pennant are removed. When the controlled Bubble reaches the board area (x 1.7–11, y 5.9–10.1), the entire board fades out over 0.25 seconds and stays hidden for this room attempt. A scene/checkpoint reload restores it.
- Water now uses the existing top-left FormControlsHUD with its CollectionContent reference. The bottom controls strip is disabled.
- The open half-helmet from approved variant A appears after the Star reaches the safe bank beyond the lowered Fire Rope bridge. Its short reveal leaves movement available. The existing castle exit still owns the checkpoint/scene transition.
- Water, Carrier and UCLA entry scenes imply the completed Fire Rope milestone and show the helmet whenever the currently controlled body is Star. The helmet is not drawn on an abandoned Star or on the ownership mark of a possessed host. Checkpoint retry keeps it; Restart Level returns to unequipped Fire Rope. Opening a later scene directly for testing also grants its prerequisite appearance.
- Carrier and UCLA also grant the approved B ceremonial armor on entry. It is visible with the helmet as soon as the controlled Star is rendered, including arrival fades. Checkpoint and death recovery retain it; possession hides it and returning to Star restores it. Fire Rope and Water do not grant armor.
- There is no new persistent save format or new checkpoint. Tool/weapon and the final growth ceremony remain future work.

## Integration

`Level03WaterArtSetup.Apply` installs reusable scene decorations without rebuilding the puzzle. It verifies existing collider bounds before saving. `Level03WaterCourtyard` subscribes/unsubscribes to the room's TaskLatched event and owns only presentation. `Level03StarEquipment` is scene-local, follows the current Star, and disposes its private materials. Material separation avoids sprite texture leakage onto the halo.

Fire Rope, Carrier and UCLA scene edits only attach the shared appearance component. Water adds the courtyard art and disables the superseded readability component. The original Level03WaterVisualSample still owns the pool/pipe shaders, with its prototype round-lock presentation optional. Level03ChapterFlow skips the placeholder Water doorway when the courtyard is present. Its OnDisable cleanup now tolerates the fade Canvas being destroyed before the Image during teardown; this fixes a reproduced NullReferenceException without changing transition timing.

Source assets are in `Assets/Art/Level03WaterCourtyard`. Existing Fire Rope stone, board, gate, glow and font assets are reused. The approved concept sheets are archived in the planning workspace's `gold/maps/art` folder. Generated concepts are not collision maps or standalone gameplay verification.

## Validation

Verified in the existing Unity 6000.3.22f1 Editor on 2026-11-23:

- Fire Rope opening -> actual bridge crossing -> visible helmet on the safe bank before scene load -> Water entry, with wrong-direction wind, interrupted/resumed burning, pause/cancel and duplicate exit checks.
- Water helmet visible on arrival and retained after death; hidden on possessed Box. Box ownership marker was checked against rendered camera pixels on first possession, shrink/grow and checkpoint retry.
- Full chapter restart resets to Fire Rope without the helmet.
- Water puzzle using controller input: socket plug and water diversion, falling past a Bubble and recovering from the basin floor, both task contacts (exactly one event per lock), visible unlock pulse and updated objective, actual exit -> Carrier -> UCLA.
- Carrier single-push route and Spider traversal, Carrier death/menu retry, UCLA safe entry, UCLA entry fan puzzle, stage checkpoint death/menu retry, full chapter restart. Spider casts use the existing ability API; this is an automated Editor regression, not a human usability test.
- Original serialized physics components unchanged: Fire Rope 6, Water 20, Carrier 11, UCLA 31. Setup also checks collider transforms and dimensions before saving.
- Sprite alpha and decode checks passed; contact sheet and initial/diverted game renders reviewed. World hint text does not overflow its rectangles.

The two route tests were run separately; they are not claimed as one uninterrupted four-scene playthrough. No Error/Exception/Assert was captured after the Canvas cleanup fix. Full Game View including the top-left HUD was inspected at 1920 x 1080.

Not verified in this pass: packaged/WebGL/mobile builds, all aspect ratios, a human playtest of hint comprehension, or UCLA's entire finale. The Water-to-UCLA regression ends after the existing UCLA stage checkpoint and chapter restart. Six pre-existing script/file-name warnings remain outside this change.


## Art frame

2D orthographic, 1920 x 1080 reference framing. Dusk blue-violet background sits behind all collisions; warm cream coping defines standable tops, cardinal/gold carries campus identity. Cyan animated water and brass-framed pipes remain visually distinct from gold/purple dashed mechanism signals. Background is 1672 x 941, helmet 1536 x 1024 RGBA, medallion 1254 x 1254 RGBA. Runtime imports cap icons at 512 and backdrop at 2048, bilinear, no mipmaps, uncompressed, 128 PPU and no generated physics. These are decorative images; edited world lettering stays native TMP. No baked text from the concepts is imported. Final usability approval remains with the user.


## Water feedback revision (2026-11-23)

Reproduced a socket handoff failure using actual controller input: with the box center at x=-1.95, its 1.66-wide collider left a gap at the 1.45-wide aperture centered at -2.20. Possession transferred to Bubble before the aperture was fully covered, and WaterProgress remained zero. The same seven-second regression failed before the fix.

The room now seats a sufficiently large, vertically covering plug once on Box-to-Bubble handoff when its horizontal center is within 0.35 world units of the aperture. A non-trigger overlap query rejects seating into solids; support contact and the existing handoff exclusion are respected. This does not change the aperture coverage condition, collider sizes, resize speed or movement. A small or distant box does not qualify. The visual seal outline is driven by actual InletBlocked, not possession or box size alone. The earlier checkmark has been removed.

Validation of this revision is recorded separately in the maps/art Water revision check report; the earlier art-pass results above are historical.

The revised offset-handoff regression passed through Water -> Carrier -> UCLA stage checkpoint. Runtime assertions verified the initial short hint and blocked emblems, actual seal feedback, Bubble-triggered board dismissal, both retaining bars retracting, and exactly one event per lock. All 20 serialized Water physics components remain unchanged. The small/distant plug and collision rejection guards were reviewed but not exhaustively tested with controller inputs. No runtime Error/Exception/Assert was captured during this run. Evidence: maps/art/level3-2-water-feedback-revision-check.txt and accompanying initial/sealed/dismissed/released images.


## Padlocks and exit guidance revision (2026-11-23)

Replaced the two door emblem retaining bars with small padlocks; removed checkmarks from both emblem pairs and the inlet. Preserved the real seal outline and all mechanism state. Moved the exit lettering into the door and reduced it to EXIT. The whole castle receives a warm, gentle brightness pulse after both locks release; neither zero nor one completed lock activates it.

Runtime verification and current screenshots are archived in maps/art/level3-2-water-exit-glow-check.txt and the padlocks/exit-glow images. Earlier retaining-bar screenshots and their results are historical.


## Water mastery hint and centered locks (2026-11-23)

The three-line board now hints at mastery of water and each form's potential rather than directly stating both form rules. Font remains Cinzel, 3.5-point world text, in the existing wooden board. Existing Bubble-triggered dismissal is unchanged.

Targeted live Editor verification simulated task events and confirmed centered lock positions, text fitting, the two shake cycles followed by fading, pause/resume, duplicate-event suppression, first-lock independence and both-lock castle glow. This pass was not a full puzzle or continuous-scene playthrough. Evidence: maps/art/level3-2-water-mastery-hint.png and level3-2-water-mastery-check.txt.


## Carrier armor B (2026-11-23)

The approved layered gold cuirass, cardinal seams, small shoulder caps and chest sun are imported as a separate transparent overlay. The existing helmet sprite is unchanged. The armor sorts above the Star core and below the helmet, at 0.88 times the Star sprite width (including source padding), with a -0.06-width vertical offset. Only the currently controlled Star wears it.

`Level03WaterArtSetup.ApplyArmor` updates only Carrier/UCLA references and checks collider geometry before saving; the full courtyard installer also preserves these bindings. Scene entry determines the milestone using the existing chapter structure, so Carrier/UCLA retries retain armor and Restart Level resets it without a new save format.

Verified in Unity 6000.3.22f1: actual Water exit into armored Carrier Star; Carrier menu checkpoint and death recovery retain visible helmet/armor; Box, Spider and Fan hide the armor; UCLA arrival retains the visible outfit; chapter restart clears both equipment milestones. Existing Water and Carrier puzzles and UCLA entry/stage recovery checks passed in the same automated run. No runtime errors captured. Only Carrier/UCLA scene armor references and size/offset values changed; collision and movement settings are unchanged. This is not a packaged-build or full UCLA-finale validation. Native-scale and close camera evidence: maps/art/level3-star-armor-b-in-game.png and level3-star-armor-b-close.png.

Carrier entry no longer creates the placeholder STAGE ACCESS doorframe or label. The armored Star appears directly at the existing safe spawn. Water's castle exit, the transition fade, Carrier checkpoint and upper exit are unchanged.
