# Level Three — USC campus journey

Current source on `main` includes PR #33 (merge `6a99640`, November 30, 2026). The chapter was published on November 30 to the [main site](https://xtraluck21.github.io/StarFormer/) and [Gold mirror](https://xtraluck21.github.io/StarFormer/gold/) in Pages commit `bd69985`; see [release evidence](Gold-0.1.1.md).

## Route and goals

```text
Navigation: USC ─────────────────────────────┐
Level02 result: Next Level ──────────────────┤
                                            ▼
Fire Rope → Water → Carrier → UCLA → Growth portrait + fireworks
                                       └── Stay & Celebrate / Back to Menu
```

Level02 keeps its exam/stamp completion presentation. Next Level enters Fire Rope; Home returns to Navigation. The old `Level03-end` prototype is not part of the route. Scene names, rather than adjacent build indices, determine transitions.

| Scene | Puzzle and completion | Presentation and equipment |
| --- | --- | --- |
| `Level03-fire-rope` | Possess Fan, blow the flame into the rope, lower the bridge and reach the far-bank exit. The flame extinguishes after the bridge is released. | Twilight USC welcome, cardinal banner, wooden Trojan Path noticeboard and castle entrance; shining Star. |
| `Level03-water` | Resize Box to block the water route; use water-dependent Bubble movement and Bouncy Ball behavior to release both independent locks, then touch the exit. | Fountain courtyard; visible flow, paired Trojan/USC emblems and dashed links, shaking/disappearing lock symbols and a glowing unlocked exit. Star wears the Trojan helmet. |
| `Level03-carrier` | Push the scaffold into a usable range, then traverse with Spider to the exit. Projector beam and screen light indicate the authored alignment range; that range is feedback, not a mandatory exact-position gate. | Film-club stage, projector and movable scaffold, bounded traversal; Star gains armor. |
| `Level03-UCLA` | Fan clears the four blue letter balls to enter the stadium. Bubble charges the left banner switch; Bouncy Ball advances the central USC reveal through four impacts; Box presses the right floor plate. Three latched tasks yield USC 3–UCLA 0. | Football rivalry, paired switches/banner mechanisms, objective board and scoreboard; Star gains spear and shield. |

The suggested stadium order is left, center, right; it is not a hard ordering rule. The entry balls do not score. Completed tasks latch; interrupted incomplete pressure can decay. An abandoned grounded Box can hold the right plate. No attack mechanic is added by the final equipment.

## Checkpoints and recovery

| Save | Established at | Recovery |
| --- | --- | --- |
| `Level03-water-entry` | Fire Rope exit / Water initialization | Star at Water safe entrance |
| `Level03-carrier-entry` | Water exit / Carrier initialization | Star at Carrier safe entrance |
| `Level03-ucla-entry` | Carrier exit / UCLA initialization | Equipped Star before the Fan entry task |
| `UCLA-stage` | Entering the stadium after the ball gate | Star inside the stadium; completed tasks and partial central ratchet progress retained |

The latest save supersedes earlier entries. Opening a linked scene directly in the Editor also establishes its safe entrance. Fire Rope has no separate intermediate save: before the first checkpoint, recovery falls back to the chapter opening. Checkpoints are session-only, not disk/browser persistence.

R opens Return to Checkpoint, Restart Level and Cancel. Home provides pause and main-menu actions. Restart Level means restart the entire chapter at Fire Rope, not restart the current room. Scene transitions clear transient body/input state and restore normal time; Water→Carrier and Carrier→UCLA use short fades. Retry recreates scene-local bodies; UCLA stage recovery explicitly retains its puzzle progress. Returning to Navigation clears the chapter session.

## Hints and readability

- Keep shared form controls at the top left and Home at the top right; do not reinstate bottom control strips or extra Fan-possession messages.
- Water's wooden hint presents water as both opportunity and constraint. Its board yields when Bubble overlaps its region. Mechanism pairing uses emblem shape and links as well as color.
- Carrier communicates scaffold positioning through the projector and screen rather than repeated text instructions.
- UCLA's wooden objective says “TAKE DOWN UCLA BANNERS. / SCORE POINTS FOR USC.” It fades after scoring or ratchet progress, yields during player overlap, and stays hidden during Victory/progress-preserving retries. Larger target surrounds improve switch visibility without changing collisions.

## Ending

USC 3–0 opens a growth portrait showing Star, helmet, armor and full equipment, with fireworks, THANKS FOR PLAYING, FIGHT ON and team thanks. It is a local UCLA presentation, not another scene.

Stay & Celebrate dismisses the card and allows bounded left/right movement on the stadium stage; jumping, possession and puzzle interactions remain disabled. View Celebration reopens it. Back to Menu clears checkpoints and returns to Navigation. Home/R remain available above the ending and own their pause state. No new sound effects are part of this ending.

## Implementation and evidence

Shared handoff/retry behavior is owned by `Level03ChapterFlow` and the existing possession/restart/Home components. Room controllers own their puzzle conditions. `Level03StarEquipment` supplies the visual progression; `Level03EndingPresentation` and `Level03FinaleFireworks` provide the ending.

The developer accepted the scene links, checkpoint/retry behavior, visual revisions and final celebration during iterative Unity playtests. Existing Editor verification tools include continuous UCLA input traversal and focused recovery/ending fixtures; fixture placement must not be described as a complete player run. The November 30 release preparation checks compilation, build scene integrity and the exported package separately. It does not retroactively certify a complete new Gold browser playthrough or mobile acceptance. See [Gold 0.1.1](Gold-0.1.1.md) for actual release checks and remaining coverage.

Detailed references: [Fire Rope](Level03FireRopeArt.md), [Water](Level03WaterCourtyardArt.md), [Carrier](Level03CarrierFilmNightArt.md), [UCLA](Level03UCLARally.md), [final equipment](Level03UCLAEquipmentB.md), [checkpoint rules](CheckpointGuidance.md).

## From-start acceptance checklist

- Enter through Navigation USC and separately through Level02 Next Level.
- Burn rope, cross bridge, arrive safely in Water with helmet.
- Release both Water locks, follow exit feedback, arrive in Carrier with armor.
- Position scaffold, traverse with Spider, enter UCLA with full equipment.
- Clear entry balls; complete all three scoring tasks and inspect the growth portrait/fireworks.
- Exercise each checkpoint, death recovery, R Cancel, full chapter restart, Home pause and return/re-entry.
- Check duplicate exit contact, no leftover objects/events, restored time/input, ending Stay/View/Menu, narrow windows and actual touch devices.
