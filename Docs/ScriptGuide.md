# Script and Scene Guide

The November 30 Gold update (`gold-0.1.1`, publishing commit `bd69985`) is live on the main site and `gold/`, including Level Three. Deployment/file checks passed; Safari startup passed after reloading both sites. Full hosted gameplay acceptance remains separate. [Current release record](Gold-0.1.1.md) · [Historical Gold 0.1.0](Gold-0.1.0.md)

**Current source:** the script table below includes the Kindergarten/Level01 polish and Level Three changes in the November 30 Gold export.

## 1. Scenes and build configuration

| Enabled index | Scene | Role / continuation |
| --- | --- | --- |
| 0 | [Navigation](../Assets/Scenes/Navigation.unity) | Interactive startup; Kindergarten, Level 1, Elementary School, Level 2 and USC entrances |
| 1 | [IntroBox](../Assets/Scenes/IntroBox.unity) | Box flag opens an exit to IntroBubble |
| 2 | [IntroBubble](../Assets/Scenes/IntroBubble.unity) | Grounded-Star flag opens passage to IntroBouncyBall; return to IntroBox |
| 3 | [IntroBouncyBall](../Assets/Scenes/IntroBouncyBall.unity) | Bounce/float/compressed-bounce tutorial; return to Bubble, graduation choices to Level01 or Navigation |
| 4 | [Level01](../Assets/Scenes/Level01.unity) | Advanced map promoted to formal first level; flag opens admission, Next Level loads IntroSpider |
| 5 | [IntroSpider](../Assets/Scenes/IntroSpider.unity) | Continues to IntroFan |
| 6 | [IntroFan](../Assets/Scenes/IntroFan.unity) | Continues to Level02 |
| 7 | [Level02](../Assets/Scenes/Level02.unity) | Promoted chase/dark passage/seesaw/Smiley Face layout; custom raised-flag victory |
| 8 | [Fire Rope](../Assets/Scenes/Level03-fire-rope.unity) | USC welcome, Fan/rope bridge; continues to Water |
| 9 | [Water](../Assets/Scenes/Level03-water.unity) | Fountain courtyard and two locks; continues to Carrier |
| 10 | [Carrier](../Assets/Scenes/Level03-carrier.unity) | Scaffold and Spider stage-building route; continues to UCLA |
| 11 | [UCLA](../Assets/Scenes/Level03-UCLA.unity) | Stadium scoring tasks and final celebration |

The current source names the Fan tutorial `IntroFan` (formerly `FanTutorial`), preserving its scene GUID. Published builds and historical analytics retain the old name. Deploy the local analytics compatibility update with the next game release; this rename does not update the hosted build.

Transitions use scene names rather than adjacent build indices. The actual forward flow is Navigation → IntroBox → IntroBubble → IntroBouncyBall → Level01 → IntroSpider → IntroFan → Level02 → Level03-fire-rope → Level03-water → Level03-carrier → Level03-UCLA → local celebration.

[EditorBuildSettings.asset](../ProjectSettings/EditorBuildSettings.asset) owns the enabled list. [WebGLBuild.cs](../Assets/Editor/WebGLBuild.cs) exports that list. Keep Mainmenu, Level01_Legacy, Level01_Reference, Tutorial, WaterPlayground Playground and Level03-end disabled. EnemyScene is a separate test scene, not part of this progression.

The former Advanced scene and GUID now belong to Level01. The previous Level01 scene and meta are preserved as [Level01_Legacy](../Assets/Scenes/Level01_Legacy.unity); Level01_Reference is a different historical reference. There is no second active Level01_Advanced scene. Classes named `Advanced*` are intentionally retained to avoid unrelated refactoring.

## 2. Gameplay scripts

### Shared forms and physics

| Script | Responsibility / setup |
| --- | --- |
| [PlayerPossessionController.cs](../Assets/Scripts/PlayerPossessionController.cs) | One local controller per scene. Assign the configured Star scene instance as Initial Body; Starting Host is optional. Owns contact transfers, input, original-Star restoration, death/reload, checkpoints and analytics. AdvancedCheckpointController takes priority for current Level01 recovery. |
| [PossessableBody.cs](../Assets/Scripts/PossessableBody.cs) | Form identity, readiness, Rigidbody2D/collider access, controlled state, grounding and host lifecycle. Keep serialized BodyForm values stable. |
| [BoxResizeAbility.cs](../Assets/Scripts/BoxResizeAbility.cs) | J/K size changes with bottom anchoring while supported and center anchoring otherwise; checks all growth obstacles before moving permitted lifts. RestoreSceneEntryWidth preserves incoming world width with feet anchored during scene handoff. Requires an upright unparented positive-scale Box with zero collider edge radius. |
| [BouncyBallAbility.cs](../Assets/Scripts/BouncyBallAbility.cs) | Dormant ball activation, automatic bounce, overhead-clearance compression and water float. Optional waterRiseSpeed enables physical gradual ascent; IsRisingInWater keeps the first-use reminder visible during ascent. Zero retains instant flotation. Read scene overrides before changing shared prefab defaults. |
| [WaterZone.cs](../Assets/Scripts/WaterZone.cs) / [BodyWaterPhysics.cs](../Assets/Scripts/BodyWaterPhysics.cs) | Water membership, cached air physics, damping and form-specific water behavior; WaterZone requires a trigger collider. Ball surface lookup uses the bottom-center support position, so side overlap while on a bank does not suppress bouncing. |
| [RatchetingCeiling.cs](../Assets/Scripts/FanSet/RatchetingCeiling.cs) | Box lift/ball lowering with clearance protection. Lower Level01 door allows ball lowering. Upper lift uses `boxOnlyLift = true`, `ballPushesDown = false`, retaining its height after Box shrinks. |
| [HexagonSurfaceMovement.cs](../Assets/Scripts/spiderFolder/HexagonSurfaceMovement.cs) | Steers Spider along connected surfaces. Contact or an authored handoff changes form. |
| [FanBlower.cs](../Assets/Scripts/FanSet/FanBlower.cs) | The player controller routes keyboard, mouse and touch Blow to the same wind toggle and handles Leave. Current targets are eligible non-possessable obstacles. |
| [SpikeShooterAbility.cs](../Assets/Scripts/SpikeWall/SpikeShooterAbility.cs) / [SpikeProjectile.cs](../Assets/Scripts/SpikeWall/SpikeProjectile.cs) | Possessable spike-wall facing/fire and projectile behavior; Space remains Fire. |
| [StarVisual.cs](../Assets/Scripts/StarVisual.cs), [CircleVisual.cs](../Assets/Scripts/CircleVisual.cs), [FormGlowHalo.cs](../Assets/Scripts/FanSet/FormGlowHalo.cs) | Star drawing, optional inward circle outlines and host glow. Sprite styling does not enlarge collision geometry. |
| [MobileFormControls.cs](../Assets/Scripts/Mobile/MobileFormControls.cs) | Owns Show Mode, the runtime safe-area canvas, joystick movement and the action buttons for the controlled form. Attach once to the player controller or Navigation star. |
| [MobileTouchTarget.cs](../Assets/Scripts/Mobile/MobileTouchTarget.cs) | Tracks the pointer for each joystick or button press. Gameplay stick recovery checks the live contact, resets movement at the canvas edge and can reclaim a thumb held through a checkpoint reload. |
| [MobileControlGraphic.cs](../Assets/Scripts/Mobile/MobileControlGraphic.cs) | Draws the stick and action icons used by the touch HUD and map hints. |
| [NavigationMapTap.cs](../Assets/Scripts/NavigationMapTap.cs) | Routes a tap to a level sign and discards drags. Navigation shows Move/Jump by the star. |
| [FormControlsHUD.cs](../Assets/Scripts/FormControlsHUD.cs) | Shows keyboard and mouse bindings for the controlled form in the seven gameplay scenes when touch mode is off. |

Reusable prefabs live in Assets/Form: StarPlayer, BoxBody, BubbleBody and BouncyBall. They include internal physics/visual references, not a scene controller. Keep Boxes at scene root for resizing; assign scene instances to switches/goals/hints. BouncyBall's serialized form is 7, Spider's is 4. Do not rerun BouncyBallSetup just to repair one enum value: it also recreates assets/placements.

The controller retains the merged Box movement/growth rules, contact separation before reacquisition, and temporary departed-Box/new-Bubble collision exclusion, plus the PR #21 Box-to-BouncyBall recovery safeguards. Do not replace these with global collision-layer changes. Preserve Star's enabled PolygonCollider and the scene/prefab's disabled legacy Capsule where configured.

### Current Level01

| Script | Responsibility / important references |
| --- | --- |
| [AdvancedRouteSwitch.cs](../Assets/Scripts/AdvancedRouteSwitch.cs) | SAVE/NORMAL/RUIN state, button labels/rearming (SAVE: separation in any direction; RUIN: horizontal departure), initial Box-or-Star warning, hazard animation and camera ownership. Assign both button sensors/faces/labels, Box D, R2, camera and separate NORMAL/SAFE/HARD roots. R2 triggers RUIN on first contact from below; the cover component and its checkpoint state have been removed. No collider/name substitution from the old map. |
| [SafeRouteObstacles.cs](../Assets/Scripts/SafeRouteObstacles.cs) | Three black fixed-size boards: one static, two vertically translating in opposite phase. Shared travel clock; leading-edge protection pauses the pair. Reveals after spike retraction; current SAVE presentation holds the fully revealed layout for 2 seconds, skips the optional demonstration cycle and starts normal motion after control returns. |
| [HardRouteFallingSpike.cs](../Assets/Scripts/HardRouteFallingSpike.cs) | Assigned ceiling tooth falls only in HARD when the current body enters its upper-route horizontal band. Sweeps the actual collider, stays landed and lethal, resets for route changes/retries. Assign route/controller/tooth and upper floor height. |
| [AdvancedLevelCamera2D.cs](../Assets/Scripts/AdvancedLevelCamera2D.cs) | Current Level01 regional framing, local position/zoom limits and stabilized BouncyBall framing near checkpoint 2. Route presentations temporarily override it. RegionalCameraFollow2D is the old map's camera, not this scene's active system. |
| [AdvancedCheckpoint.cs](../Assets/Scripts/AdvancedCheckpoint.cs) | World trigger, index, fixed respawn host/position, blue/yellow hollow-star marker and saved label. CP3 also requires grounded Star/Box at the upper floor. |
| [AdvancedCheckpointController.cs](../Assets/Scripts/AdvancedCheckpointController.cs) | On PlayerControl; ordered CP1/2/3, scene-path-scoped session, live completed route/lift/cinematic progress and restoration. Calls SetCheckpoint with ADV_CP1/2/3 and suppresses duplicate generic marker feedback. |
| [StarStartGreeting.cs](../Assets/Scripts/StarStartGreeting.cs) | Retained greeting helper; the READY sign and its component were removed from active Level01. |
| [MovableDoorContactHint.cs](../Assets/Scripts/MovableDoorContactHint.cs) | Lower-door idle timer, world-space clickable sign and deliberate Box/Ball contact, paused lift preview, and replay until actual door progress. Held overlap cannot auto-replay; exiting the room does not retire the sign. Scene-local state resets on reload. |
| [BubbleCeilingRestartHint.cs](../Assets/Scripts/BubbleCeilingRestartHint.cs) | Retained ceiling-contact restart helper; no longer present in active Level01. Level01WaterRouteHints owns the automatic water-pocket warning. |
| [Level01WaterRouteHints.cs](../Assets/Scripts/Level01WaterRouteHints.cs) | First possession of Bubble/Ball in the entrance region shows REMEMBER? abilities once per scene visit; fixed scene anchors, safe-area clamping and pause-aware timers. A camera-space Canvas sorts above water and behind form sprites; screen-to-canvas positioning uses the assigned camera. Ball pocket warning overrides reminders automatically. No optional water solution hints. |
| [BubbleCeilingPopHint.cs](../Assets/Scripts/BubbleCeilingPopHint.cs) | Retained ceiling-contact pop lesson. The active Level01 scene has no instances. |

Formal Level01 sets `enableBouncyBallCheckpoints = false`. CP1 restores Box B, CP2 restores R1, CP3 restores Star. Restore completed progress without replaying cinematics; reset loose bodies/lower door, SAFE phase and the falling trap. Full restart clears everything. See [level-1.md](level-1.md) and [CheckpointGuidance.md](CheckpointGuidance.md).

Level01 authoring tools: [Level01WoodlandSetup.cs](../Assets/Editor/Level01WoodlandSetup.cs) applies the shared woodland surfaces, backdrop and world-label/Hint palette. [Level01WaterRoutesSetup.cs](../Assets/Editor/Level01WaterRoutesSetup.cs) rebuilds entrance-water geometry and bodies, sets local ball tuning/camera framing, and normalizes renewable Bubbles through [Level01WaterBubble.prefab](../Assets/Form/Level01WaterBubble.prefab). These menu commands save scene changes; use them deliberately, not as read-only validation. [Level01WaterRoutesVerification.cs](../Assets/Editor/Level01WaterRoutesVerification.cs) provides the two Play Mode route/recovery checks listed in [Level01 acceptance](AnalyticsTestPlan.md#level01-polish-source-acceptance).

### Introductory scenes and retained legacy helpers

| Script / asset | Current responsibility |
| --- | --- |
| [BoxGrowHint.cs](../Assets/Scripts/BoxGrowHint.cs) | Assigned Box/area, dashed size guide and mode-aware resize icons. Visual root is separate from the moving host. |
| [BubbleMovementHint.cs](../Assets/Scripts/BubbleMovementHint.cs) | Intro Air/Water/Q-exit, Star movement/jump, Bubble introduction and ContinueRight modes. bubbleRiseDescription replaces the introduction heading and lowers A/D for spacing; useControlledBubble supports respawned backups. Q-exit uses the current Bubble in its configured area, which still includes part of the right water shaft. |
| [IntroBoxCarryLesson.cs](../Assets/Scripts/IntroBoxCarryLesson.cs) | IntroBox-only carrying support, dock/separation state, local retry, fixed resize guides and uninterrupted camera reveal. Uses TryRestoreLessonBody for recovery; ordinary possession remains in the player controller. |
| [IntroBoxArrival.cs](../Assets/Scripts/IntroBoxArrival.cs) | One-shot incoming Box world width and camera/floor continuity in IntroBubble; direct entry fallback and post-possession overview reveal. |
| [IntroFormHintUI.cs](../Assets/Scripts/IntroFormHintUI.cs) | Retained legacy form title/subtitle capability. Disabled in both current IntroBox and IntroBubble; local/map lessons replace it. |
| [IntroFlagGate.cs](../Assets/Scripts/IntroFlagGate.cs) | IntroBox's required BoxC opens its door; IntroBubble requires its grounded Star. Open() supports return travel. |
| [IntroSceneExit.cs](../Assets/Scripts/IntroSceneExit.cs) | Two-way IntroBox ↔ IntroBubble ↔ IntroBouncyBall passages. Return to Box uses BoxC; return to Bubble uses Star near its flag, with the destination gate open. preserveBoxOnEntry records outgoing Box width/camera framing for IntroBoxArrival. One-shot destination setup is not a full previous-scene snapshot. |
| [IntroStarGoal.cs](../Assets/Scripts/IntroStarGoal.cs) | Shared intro transition used by IntroSpider/IntroFan. IntroBubble now uses flag + passage instead. |
| [IntroBouncyBallGoal.cs](../Assets/Scripts/IntroBouncyBallGoal.cs) | Living controlled Star/BouncyBall flag completion; records completion once and opens graduation using its graduateStar sprite and Level01 destination. |
| [IntroBouncyBallHints.cs](../Assets/Scripts/IntroBouncyBallHints.cs) | Repeatable fixed-region lessons with hysteresis, high-bounce/float/low-ceiling/spike diagrams and spike-death text; subtitle disabled. The entry text and arc use the same right-shifted anchor. |
| [BouncyBallMovementHint.cs](../Assets/Scripts/BouncyBallMovementHint.cs) | Shows horizontal joystick guidance or desktop movement keys for the controlled tutorial ball. IntroBouncyBall keeps showForStarInArea false: no opening A/D lesson while Star is controlled. |
| [IntroSpiderCamera.cs](../Assets/Scripts/IntroSpiderCamera.cs), [IntroSpiderEntranceSeal.cs](../Assets/Scripts/IntroSpiderEntranceSeal.cs), [CameraFocusIntro.cs](../Assets/Scripts/FanSet/CameraFocusIntro.cs) | Existing Spider/Fan introduction camera and entrance behavior; retain local scene wiring. |
| [GoalFlagVisual.prefab](../Assets/Form/GoalFlagVisual.prefab) | Visual pole/flag only; gameplay goals have separate triggers and scene references. |
| [HeldPressurePlate.cs](../Assets/Scripts/HeldPressurePlate.cs), [BoxHeightSwitch.cs](../Assets/Scripts/BoxHeightSwitch.cs) | Retained plate/height-switch interactions for legacy layouts. G/G2 are not formal Level01 prerequisites. |
| [BubbleRespawnOnPop.cs](../Assets/Scripts/BubbleRespawnOnPop.cs), [ReturnToSpawnOnLeave.cs](../Assets/Scripts/FanSet/ReturnToSpawnOnLeave.cs) | Explicit respawn/return opt-ins, not global Bubble rules. IntroBubbleBackup.prefab uses BubbleRespawnOnPop for repeatable dormant replacements at the configured spawn. Old U2 regeneration belongs to Level01_Legacy. |
| [BouncyBallCheckpointSession.cs](../Assets/Scripts/BouncyBallCheckpointSession.cs) | Retained last-ball recovery for opted-in scenes; disabled for current Level01. |
| [CheckpointFeedbackUI.cs](../Assets/Scripts/CheckpointFeedbackUI.cs) | Generic checkpoint feedback for other scenes; legacy E-pop lesson is suppressed when AdvancedCheckpointController is present. Formal Level01 uses its own marker and checkpoint text. |
| [SpikeHazard.cs](../Assets/Scripts/SpikeHazard.cs), [BubblePopHazard.cs](../Assets/Scripts/BubblePopHazard.cs) | Controlled-body lethal spikes; Bubble-only pop / Box death hazard respectively. Keep scene controller references. |

The woodland authoring utilities are explicit Editor actions: [IntroBouncyBallForestSetup.cs](../Assets/Editor/IntroBouncyBallForestSetup.cs) creates the sample surface art; [IntroWoodlandExtension.cs](../Assets/Editor/IntroWoodlandExtension.cs) applies the shared sprites to Box/Bubble; [WoodlandCameraBackdrop.cs](../Assets/Scripts/WoodlandCameraBackdrop.cs) fits the backdrop at runtime. The saved scenes include later font/color/visibility adjustments, so these initial authoring commands are not required to play the final branch and may reapply earlier authoring defaults.

[IntroBoxCarrySetup.cs](../Assets/Editor/IntroBoxCarrySetup.cs) builds/polishes the carrying layout explicitly; [IntroBoxCarryVerification.cs](../Assets/Editor/IntroBoxCarryVerification.cs) retains its route check. Temporary water/graduation checks are not shipped as Editor tools. [KindergartenGraduationUI.cs](../Assets/UI/KindergartenGraduationUI.cs) owns only native UI and unscaled reveal animation; LevelTransitionUI owns pause and exit behavior. [GraduateStar.png provenance](../Assets/Art/KindergartenGraduation/manifest.json) records the generated sprite.

See [intro-levels.md](intro-levels.md) for hint placement, return travel, spare Bubble and the current touch lessons. These scene-specific references must not point into another scene.

### Level02 integration points

| Script | Responsibility |
| --- | --- |
| [level2Camera.cs](../Assets/Scripts/StartingStage/level2Camera.cs) | Chase, fall/dark passage, fixed seesaw/tooth views, brief complete-face reveal, closer forehead framing and follow |
| [DarkStarPassage.cs](../Assets/Scripts/StartingStage/DarkStarPassage.cs), [DropBottomCheckpoint.cs](../Assets/Scripts/StartingStage/DropBottomCheckpoint.cs) | Descent darkness, local light recovery, glowing exit and safe bottom landing |
| [SeesawRoomSupplies.cs](../Assets/Scripts/SeesawRoomSupplies.cs), [SeesawRoomStage.cs](../Assets/Scripts/SeesawRoomStage.cs) | Direction-triggered ball supply while Fan wind is on, single ordinary ball, blue/green cleanup and staged barrier/platform reveal |
| [SeesawOverloadSequence.cs](../Assets/Scripts/SeesawOverloadSequence.cs), [SeesawBouncyFinale.cs](../Assets/Scripts/SeesawBouncyFinale.cs) | Yellow three-ball loading, floating delayed !, Spider passage and four underside impacts |
| [SeesawRoomExit.cs](../Assets/Scripts/SeesawRoomExit.cs), [SeesawBallShellExit.cs](../Assets/Scripts/SeesawBallShellExit.cs) | Four-gear quake, rising lift, continuous ride and real Star handoff during shell breakup |
| [TeethTriggeredDoor.cs](../Assets/Scripts/TeethTriggeredDoor.cs), [SmileFaceCompletion.cs](../Assets/Scripts/SmileFaceCompletion.cs) | Three tooth arrivals, connected grin/opening eyes, separate camera phases |
| [SmileFaceFinalRoute.cs](../Assets/Scripts/SmileFaceFinalRoute.cs), [SmileRouteCheckpoint.cs](../Assets/Scripts/SmileRouteCheckpoint.cs) | Ordered Spider/Star/Box checkpoints, pure blue/yellow markers and forehead fall-return protection |
| [SmileBoxPressureButton.cs](../Assets/Scripts/SmileBoxPressureButton.cs), [SmileGoalFlag.cs](../Assets/Scripts/SmileGoalFlag.cs) | Assigned final Box opens the flag stage; flag contact records completion and opens the shared result screen |
| [HexagonSurfaceMovement.cs](../Assets/Scripts/spiderFolder/HexagonSurfaceMovement.cs) | Climb real solid surfaces; ignore checkpoint/water trigger volumes |
| [HelpBookUI.cs](../Assets/UI/HelpBookUI.cs) | Configured six-page Level02 Collection Book alongside shared Home; obsolete empty Help component removed |

The promoted scene replaces the old layout, retained as Level02_legacy and excluded from builds. The obsolete right-side BubbleSpawner and CP03 are gone. The final Smile flag opens a result screen with a Return to Main Menu button. See [level-2.md](level-2.md) for mechanics, recovery and remaining acceptance.

## 3. Navigation and interactive menu

| Script | Behavior and wiring |
| --- | --- |
| [MainMenuUI.cs](../Assets/Scripts/MainMenuUI.cs) | OpenIntroLevels → IntroBox; OpenTutorial aliases it; OpenLevel1 → Level01; OpenLevel2Intro → IntroSpider; OpenLevel2 → Level02. Clears checkpoint sessions and restores time before loading. |
| [MainMenuButtonUI.cs](../Assets/Scripts/MainMenuButtonUI.cs) / [HomeButtonGraphic.cs](../Assets/Scripts/HomeButtonGraphic.cs) | Shared runtime Home square in all eleven gameplay scenes, house/Star graphic, Home · Restart tooltip, Paused menu, conditional checkpoint action, and restart/menu confirmations. Owns/restores pause and blocks underlying input. SetCompletionExit temporarily raises Home above graduation, changes its tooltip to Main Menu and routes directly through the completion owner, with navigation to Next Level. |
| [RestartMenuUI.cs](../Assets/Scripts/RestartMenuUI.cs) | R/touch restart choices; conditional Return to Checkpoint, Restart Level and Cancel. Escape/R cancels. Delegates recovery to the local player controller. |
| [LevelNavigationUI.cs](../Assets/Scripts/LevelNavigationUI.cs) | Retained navigation callbacks; current visible gameplay menu is shared Home. Full restart clears progress; Retry preserves it. Uses current-scene identity; do not hardcode the old Advanced name. |
| [LevelGoal.cs](../Assets/Scripts/LevelGoal.cs) | Optional required gate: an assigned active gate blocks, an absent gate does not. Validates destination and accepts a living controlled form. Current Level01 uses showElementaryAdmission with its studentStar sprite, IntroSpider destination and no gate; other instances retain the timed fallback. |
| [LevelTransitionUI.cs](../Assets/Scripts/LevelTransitionUI.cs) | Owns pause, selection, duplicate guarding and scene loads. Timed mode loads after a real-time delay; final-result mode waits for its menu button. Kindergarten mode builds KindergartenGraduationUI; Level01 admission mode builds ElementaryAdmissionUI. Both expose Home above the backdrop and wait for Next Level or Navigation. Both exits clear checkpoint sessions and restore time. |
| [ElementaryAdmissionUI.cs](../Assets/UI/ElementaryAdmissionUI.cs) / [AdmissionEnvelopeGraphic.cs](../Assets/UI/AdmissionEnvelopeGraphic.cs) | Level01 acceptance-letter layout, native text/button and envelope folds, transparent Star/notebook/pencil sprite and one-shot unscaled reveal. No progression timer; LevelTransitionUI owns both exits and pause. [Art provenance](../Assets/Art/ElementaryAdmission/manifest.json). |
| [LevelGoaltoMenu.cs](../Assets/Scripts/LevelGoaltoMenu.cs) | Class LevelGoalToMenu: Level02 completion event and final-result overlay with Next Level to Fire Rope and Home to Navigation. |
| [MenuUIPlatform.cs](../Assets/Scripts/MenuUIPlatform.cs) | Aligns one-way colliders to UI rectangle tops using the menu camera. Contact does not submit buttons. |

Navigation entrance targets are IntroBox, Level01, IntroSpider, Level02 and Level03-fire-rope (USC). IntroBouncyBall still continues to Level01; do not target Level01_Legacy. The older MainMenuUI/MenuUIPlatform helpers belong to retained Mainmenu and are not the current startup implementation.

| Current navigation/help script | Responsibility |
| --- | --- |
| [NavigationStarController.cs](../Assets/Scripts/NavigationStarController.cs) | A/D and Space movement, contact/click entrance selection, bounce/flash animation, Entering overlay and destination load |
| [NavigationEntrance.cs](../Assets/Scripts/NavigationEntrance.cs) | Scene destination and upper/lower interaction rules; USC loads Level03-fire-rope |
| [NavigationHelpBook.cs](../Assets/Scripts/NavigationHelpBook.cs) | Align book control with its world anchor, block Star input while open and disable entry-time interaction |
| [CollectionBookGraphic.cs](../Assets/UI/CollectionBookGraphic.cs) | Procedural book icon; UseSquareCover enables the square cover at runtime. All ten configured non-Navigation scenes serialize the caption-free Home-sized icon directly, with obsolete caption/background graphics removed. SceneCollectionBookUI retains runtime normalization as a fallback; shared book content/discovery stays unchanged |
| [HelpBookUnlocks.cs](../Assets/UI/HelpBookUnlocks.cs) | Sole in-memory form discovery record; RecordPossession after successful ownership, Changed event for both views, reset on application/Play launch. No PlayerPrefs access. |
| [ShapeClosetSlot.cs](../Assets/UI/ShapeClosetSlot.cs) | Event-driven per-form visual; all five slot roots remain active, only locked artwork/unlocked icons toggle |
| [IntroSpiderCake.cs](../Assets/Scripts/IntroSpiderCake.cs) / [BubbleMovementHint.cs](../Assets/Scripts/BubbleMovementHint.cs) | Cake/spike reveal, contextual climbing prompts, directional arrows and center death feedback |

Navigation's entering overlay draws above its Collection Book so the entire page dims uniformly. The disabled book color remains the normal color; the common overlay supplies dimming. Navigation UI Events routes pointer/UI input; it is not a gameplay checkpoint or progress manager.

All seven gameplay scenes use Home with their local player controller. Legacy standalone buttons are disabled; R remains available. Death/Retry retains gameplay checkpoints; Restart and menu/new-level entry clears them. Discovery survives these scene operations but clears on the next launch. The old persistent completion classes, view binding and goal reward hooks are removed; completion does not unlock unused forms. Navigation’s shared content now includes matching unlock IDs. See [the release specification](Beta-0.1.2.md#session-only-shape-discovery).

## 4. Web build and GitHub Pages release

The November 30 Gold update (`gold-0.1.1`, publishing commit `bd69985`) is live on the main site and `gold/`, including Level Three. Deployment/file checks passed; Safari startup passed after reloading both sites. Full hosted gameplay acceptance remains separate. [Current release record](Gold-0.1.1.md) · [Historical Gold 0.1.0](Gold-0.1.0.md)

### Historical releases

Beta 0.1.2 was published on November 6, 2026 to both the [main website](https://xtraluck21.github.io/StarFormer/) and [Beta website](https://xtraluck21.github.io/StarFormer/beta/). The same `Builds/WebGL-Beta-0.1.2` export was committed and pushed on `gh-pages` as [`64b35c6`](https://github.com/XtraLuck21/StarFormer/commit/64b35c6c5dbe50ffefc05e1590533cebf47888dc). [GitHub Pages deployment](https://github.com/XtraLuck21/StarFormer/actions/runs/42303613672) succeeded. All seven files at each URL (14 files total) returned HTTP 200 and matched the local export byte for byte by SHA-256. This verifies deployment and package integrity, not a new hosted gameplay playtest, mobile acceptance or production analytics delivery. Analytics map export/backend updates were not performed in this publication; Level02 repairs remain deferred to its replacement scene.

Beta 0.1.1 was published on November 3, 2026 at [the Beta URL](https://xtraluck21.github.io/StarFormer/beta/), from source `9451511` as `gh-pages` commit `e81097e`. On November 5, all seven live Beta files returned HTTP 200 and matched `Builds/WebGL-Beta-0.1.1` and the publishing checkout byte for byte. This confirms the deployed package, not a new gameplay playtest or production analytics acceptance. Player/Analytics versions are `beta-0.1.1`; the released source tracks all seven gameplay scenes (IntroBox, IntroBubble, IntroBouncyBall, Level01, IntroSpider, FanTutorial and Level02), excluding Mainmenu. Current first-level checkpoint IDs remain ADV_CP1/2/3.

The November 4 paged help book, six-form demo animations, Unity Recorder package and Mainmenu layout/behavior changes (`3a03844`, `f05d433`, `55f6b6b`, `f2c5c48`) were integrated after the historical Beta 0.1.1 export; their runtime changes are included in Beta 0.1.2. Unity Recorder remains Editor tooling. The release-preparation patch was rebased to `2caffd9` on November 5, but the November 3 export was built from `9451511`. Shared version labels do not make current main identical to the published game.

Historical Beta 0.1.0 used source `3a693ca`, publishing commit `1105970`, and Level01/Level02-only analytics. Developer-reported local/online tests and the November 2 Level01 dashboard screenshot apply to that older export. Dashboard Version 9 subsequently resolved its map matching. Root previously served 0.1.0 via `f6eaf9e`, and `/beta/` previously served 0.1.1; both were replaced with 0.1.2 on November 6. The earlier Web compiler fix is `3365e29`.

Historical Alpha 0.1.2 (October 18) used gameplay/UI `9b35f8e`, source configuration `5650250`, and publication `5f62980`; its developer-reported gameplay checks and unverified Sheet delivery remain separate evidence.

Use [publish_instructions.md](publish_instructions.md) for future releases. Preserve completed exports and historical paths; use a new agreed version/output for the next build. Do not merge gh-pages into source. See [AnalyticsImplementation.md](AnalyticsImplementation.md) and [AnalyticsTestPlan.md](AnalyticsTestPlan.md) for version-specific production event/map acceptance; Editor JSON and package verification do not prove delivery.

## 5. Verification and remaining work

For this branch, see [Level01 verification and remaining acceptance](AnalyticsTestPlan.md#level01-polish-source-acceptance) and the preceding [Kindergarten checks](AnalyticsTestPlan.md#kindergarten-polish-source-acceptance). No new release or analytics backend deployment was performed. The dated evidence below applies to earlier integration work.

The developer confirmed the merge and scene-promotion playtests. Isolated Unity checks passed compilation, scene/reference validation, Mainmenu/IntroBubble entries, all four Level01 completion forms, the two new intermediate destinations, checkpoint forms/state retention, full-reset behavior and Home/R menu behavior. The original Level01 scene/meta were preserved unchanged as Legacy; other production scene files were unchanged by promotion.

Post-publication follow-up: verify session-only discovery in the exported player, repeat the cleaned tutorial Help checks in the exported player (Level02 Help work is deferred), regenerate all seven maps, and validate the beta-0.1.2 Web player and backend data. Broader browser/mobile coverage and new-player readability remain separate checks. Previous release acceptance does not certify latest main; see [Beta-0.1.2.md](Beta-0.1.2.md).

The isolated [session-discovery regression](../Assets/Editor/SessionDiscoveryVerification.cs) checks real ownership/UI paths, completion without group rewards, retries and a second Play session with domain reload disabled. Execution instructions, historical Help findings and the subsequent three-scene cleanup verification are in [AnalyticsTestPlan.md](AnalyticsTestPlan.md#session-discovery-regression).

## Level Three chapter and ending

Build indices 8–11 are Fire Rope, Water, Carrier and UCLA. `Level03-end` is an unused prototype excluded from the Gold 0.1.1 build. See [level-3.md](level-3.md) for goals, checkpoint IDs and acceptance scope.

| Script | Responsibility |
| --- | --- |
| [Level03ChapterFlow.cs](../Assets/Scripts/Level03ChapterFlow.cs) | Guarded scene handoffs, safe entrance checkpoints, fades, chapter restart destination and transient input/body cleanup |
| [Level03WaterRoom.cs](../Assets/Scripts/Level03WaterRoom.cs) | Water puzzle state, two-lock completion and exit eligibility |
| [Level03CarrierRoom.cs](../Assets/Scripts/Level03CarrierRoom.cs) | Carrier puzzle and exit contact |
| [Level03UCLARoom.cs](../Assets/Scripts/Level03UCLARoom.cs) | Stadium stage checkpoint, three scoring tasks, retry retention and walk-only completion |
| [Level03StarEquipment.cs](../Assets/Scripts/Level03StarEquipment.cs) | Helmet, armor and final equipment presentation |
| [Level03EndingPresentation.cs](../Assets/Scripts/Level03EndingPresentation.cs) | Growth portrait card, Stay/View Celebration and Navigation return, respecting Home/R pause ownership |
| [Level03FinaleFireworks.cs](../Assets/Scripts/Level03FinaleFireworks.cs) | Procedural UI fireworks for the local finale |
