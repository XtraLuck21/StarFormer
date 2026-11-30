# StarFormer

**Latest Gold update — November 30, 2026 (`gold-0.1.1`), including Level Three.** [Play StarFormer](https://xtraluck21.github.io/StarFormer/) · [Gold mirror](https://xtraluck21.github.io/StarFormer/gold/)

StarFormer is a 2D puzzle-platformer built in Unity. Play as a star that possesses objects on contact and uses their abilities to solve puzzles. Grow or shrink as a Box, rise and swim as a Bubble, bounce as a Bouncy Ball, climb as a Spider and move obstacles with a Fan.

![Earlier Gold 0.1.0 Navigation screen](Docs/Navigation-Gold-0.1.0.png)

*Historical screenshot; the current Navigation also includes USC.*

## Play

- [Main site](https://xtraluck21.github.io/StarFormer/) — current Gold build, including the complete USC chapter and ending.
- [Gold](https://xtraluck21.github.io/StarFormer/gold/) — the same published build.
- [Beta](https://xtraluck21.github.io/StarFormer/beta/)
- [Alpha](https://xtraluck21.github.io/StarFormer/alpha/)

Choose Kindergarten for the opening tutorials, Level 1 for the first puzzle level, Elementary School for the Spider and Fan tutorials, Level 2 for the school challenges, or USC for Level Three. Level 2’s Next Level continues into USC; the journey ends with the UCLA celebration. Click or tap a destination sign, or move the star into an entrance.

## Controls

| Action | Desktop |
| --- | --- |
| Move | A/D. Gameplay scenes also accept left/right arrows. |
| Jump as Star | Space |
| Grow / shrink as Box | Hold J / K or left / right mouse button |
| Swim as Bubble | WASD underwater, A/D to steer while rising in air |
| Pop Bubble / leave Fan | Q or right mouse button |
| Toggle Fan wind | F or left mouse button |
| Aim Spider silk / pull to a wall | Hold left mouse to aim, release to cast; right mouse cancels. |
| Pause / restart choices | Esc / R in gameplay scenes |

Bouncy Ball bounces automatically. Use A/D to steer it or move Spider along connected surfaces. Touching an eligible object triggers possession.

On mobile, drag the left joystick and use the right-hand buttons for the current form. Tap the house for pause, checkpoint, restart and main-menu options. The Collection Book explains each form as you discover it. Turn your phone sideways for a larger view.

On desktop, use the lower-right fullscreen button during windowed play. The first Esc exits fullscreen. [Full controls and gameplay details](Docs/GameplaySpec.md#2-controls)

## Development

The November 30 Gold update includes the merged Kindergarten/Level01 polish and the complete USC Level Three journey: Fire Rope, Water, Carrier and UCLA, followed by the growth portrait and fireworks. It was built from merged main (`6a99640`, PR #33) with the release preparation subsequently committed as `2e37f4d`.

The root and `gold/` were published together in [`bd69985`](https://github.com/XtraLuck21/StarFormer/commit/bd69985063ab238e6b77333f11fee8761188c723). X-MAGIC and historical builds were preserved. [Release evidence and remaining checks](Docs/Gold-0.1.1.md) distinguish successful deployment, file verification and Safari startup from full-game/device acceptance. The package retains `gold-0.1.1`, a label also used by the previous Gold export; use the publication date, commit and artifact hashes to identify this update.

Use Unity **6000.3.22f1** with Web Build Support. The enabled scenes follow this order.

```text
Navigation → IntroBox → IntroBubble → IntroBouncyBall → Level01 → IntroSpider → IntroFan → Level02 → Fire Rope → Water → Carrier → UCLA → Celebration
```

- [Gold 0.1.1 release record](Docs/Gold-0.1.1.md) · [Published Gold 0.1.0](Docs/Gold-0.1.0.md)
- [Publishing guide and release history](Docs/publish_instructions.md)
- [Gameplay specification](Docs/GameplaySpec.md) · [Script guide](Docs/ScriptGuide.md)
- [Tutorials](Docs/intro-levels.md) · [Level 1](Docs/level-1.md) · [Level 2](Docs/level-2.md) · [Level 3 / USC](Docs/level-3.md)
- [Checkpoints](Docs/CheckpointGuidance.md) · [Analytics](Docs/AnalyticsAllLevels.md) · [Test plan](Docs/AnalyticsTestPlan.md)
