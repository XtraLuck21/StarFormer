# Gold Level Three analytics repair — November 30, 2026

## Verified publication and cause

Game: https://xtraluck21.github.io/StarFormer/gold/
Source: main `0486e3c` (merged Level Three). Publication: gh-pages `bd69985`.
The hosted game has twelve enabled scenes: Navigation plus eleven gameplay scenes. The new chapter proceeds through `Level03-fire-rope`, `Level03-water`, `Level03-carrier`, and `Level03-UCLA`.

Its embedded collector still tracks only the seven earlier gameplay scenes. The receiver also rejects the four new names. Chapter exits and the final ending omit completion reporting. Both the previous November 24 release and this newer build call themselves `gold-0.1.1`; using only the display version would select incorrect maps or combine different layouts.

## Changes

- Reject future WebGL exports if an enabled Level Three scene is omitted from collection. The release-map import also accepts hyphenated scene names.
- Add the exact four chapter names to serialized/default collection settings and receiver validation.
- Preserve shared controller death, checkpoint and retry tracking. Report completion at an accepted chapter transition before fade/load, and at the final UCLA clear before disabling the controlled body. Invalid exits, death and menu navigation do not imply completion.
- Export all eleven authored maps and update the embedded runtime catalog. The map exporter only opens disposable preview scenes and never saves authored scene assets.
- Keep historical Gold bindings and raw rows. Add exact reported-map-ID bindings for the November 30 Gold release. Select the newest layout by default; historical layouts remain selectable. The four Level Three sections explicitly warn that the currently hosted game does not collect them yet.
- Register a distinct local repaired build, `gold-0.1.1-analytics.1`, with all eleven scenes. PlayerSettings and AnalyticsSettings both use this distinct tag, so the normal release build also keeps the versions consistent.
- Preserve the four dashboard metrics: death coordinates on actual layouts, cumulative checkpoint travel time across death retries, completed-run bars, and form durations. No all-version overview or new personal filters.
- Keep the pending historical report separate from the original public dashboard deployment. Its unpublished draft route is retained only in the cloud HEAD preview.

Unity preview PNG originals are retained. Historical PNG map payloads are re-encoded losslessly as WebP to fit the Apps Script project limit, with pixel equality checked and map IDs/bounds unchanged. Dashboard copies use WebP quality 90 to keep the Apps Script project and page transfers small; image dimensions and world-coordinate bounds are unchanged. Initial geometry and positions correspond to the actual authored scenes. Runtime-created objects, animations and later mechanism motion are not a gameplay replay.

## Verification

- `AnalyticsBackend/tests/gold-level3.test.cjs`: all eleven maps, world/image alignment, receiver names, retries, completion, reused-version isolation, unknown-map rejection and immutable raw fixtures.
- Existing backend, X-MAGIC and cleaning regressions remain passing.
- `AnalyticsVerification.VerifyLevel3ConfigurationBatch`: offline lifecycle assertions for all four chapter names.
- `AnalyticsLevel3SceneVerification.Run`: focused Play Mode integration with actual authored scenes. In each room the fixture triggers the shared death path twice, expects one death at the real body coordinates, waits for the real scene retry and checks cumulative run time. It then prepares the puzzle state and places the body at the authored exit; room scripts must report completion and transition. UCLA uses its actual finale clear path. All four passed. This is not a full puzzle playthrough. Editor transport logs locally and never POSTs these fixtures to Sheets.
- `GoldReleaseBuild`: twelve enabled scenes, valid GUIDs/references, no missing scripts, eleven current maps. Local WebGL build succeeded using Unity 6000.3.22f1.
- Re-read the final compressed WebGL archive: all eleven collection names and the exact exported map catalog are present; source scene hashes match.

## Release order

1. Complete read-only cloud resource checks and real-data preview at the existing `/dev` URL. Do not generate fake production events.
2. Obtain approval to update the existing Apps Script deployment, keeping the original public URL. Stage the original-dashboard route only; do not accidentally publish the separate historical report.
3. After approval, publish the receiver/dashboard first, then the repaired WebGL build to `/gold/` (and root only if requested). Old hosted games remain accepted.
4. Complete a real browser playtest for the four chapter sections; verify actual Sheet rows, death coordinates, checkpoint travel, completions and form times on the matching maps. Local fixtures and binary inspection do not prove browser-to-Sheet delivery.
5. Save source in Git for review/integration without gameplay layout changes.

The existing compiled `/gold/` game cannot start Level Three collection merely because the dashboard is updated. A replacement WebGL build is required. Historical events never emitted cannot be reconstructed as measured deaths or completion times.

## Section start timing

The verified repaired build starts Water, Carrier and UCLA at their authored `Level03-*-entry` checkpoints. A normal `level_start` / `scene_start` at active time zero there is a full section start. The backend recognizes only the three exact scene/checkpoint pairs for `gold-0.1.1-analytics.1`. `UCLA-stage` resumes, missing starts, other builds, returns and nonzero entry clocks remain excluded from full-run timing. Raw checkpoint IDs and source rows are never rewritten.

## Published result

On November 30, 2026, the user approved publishing both the original dashboard and `/gold/`. Apps Script deployment 17 serves the original dashboard/receiver URL with revision `gold-level3-20261130-entry`. The separate historical report remains unpublished. GitHub Pages publication `d922685` changes only `/gold/` and retains the previous hashed files for cached clients; all seven new hosted files match the tested build exactly.

A real browser smoke test of that hosted build completed Fire & Rope and entered Water. The read-only Sheet verification found 14 Fire & Rope events, one recorded/timed completion, and 12 Water events with a verified full section entry. Both recorded form time and loaded their matching maps. Carrier and UCLA had no live events in this smoke test; their actual-room death/retry/exit paths passed the prior focused Editor tests. No synthetic events were posted and no historical rows were rewritten. These are acceptance-test observations, not a full chapter playthrough.
