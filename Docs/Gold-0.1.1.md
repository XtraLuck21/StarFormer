# Gold 0.1.1 — November 30 published update

Published November 30, 2026 to the [main site](https://xtraluck21.github.io/StarFormer/) and [Gold mirror](https://xtraluck21.github.io/StarFormer/gold/). Both serve the verified `Builds/WebGL-Gold-0.1.1/` export with the complete USC chapter and ending. X-MAGIC and historical builds were preserved.

The package label remains `gold-0.1.1`, which was already used by the earlier Gold publication (`d1365ca`). The earlier preparation note incorrectly described the immediately preceding hosted package as Gold 0.1.0. Identify this update by its November 30 publication, commit and hashes below, not by the version label alone.

## Publication evidence

| Item | Recorded result |
| --- | --- |
| Publishing branch / checkout | `gh-pages` / `StarFormer-Pages` |
| Publishing commit | [`bd69985`](https://github.com/XtraLuck21/StarFormer/commit/bd69985063ab238e6b77333f11fee8761188c723) |
| GitHub Pages | [Run 46507876421](https://github.com/XtraLuck21/StarFormer/actions/runs/46507876421) completed successfully |
| Changed destinations | Root `index.html`, `Build/`, `TemplateData/` and their `gold/` equivalents |
| Package integrity | Both staged and committed copies matched the seven local runtime files byte for byte |
| Hosted integrity | All 14 runtime files across root and `gold/` returned HTTP 200 and matched the local SHA-256 hashes |
| Preserved content | All 74 tracked files outside the publication scope retained their hashes, including X-MAGIC and historical builds |
| Backend | No Apps Script deployment or production analytics delivery verification |

## Source and scope

- Source: `main` at `6a99640c2d911be395f19534c8399ced55a7fbb1`, the merge of [PR #33](https://github.com/XtraLuck21/StarFormer/pull/33), plus the release preparation subsequently committed as `2e37f4d` (Level Three documentation: `ca0b3bc`). The export was produced before those source commits; this records its build baseline and changes, not an embedded final revision stamp.
- Includes merged Kindergarten/Level01 polish and the USC chapter: Fire Rope → Water → Carrier → UCLA → growth portrait/fireworks. Navigation USC and Level02 Next Level enter Fire Rope.
- Includes chapter entrance/stage checkpoints, shared Home/R recovery, helmet/armor/final equipment, campus/fountain/film-club/stadium art, readable mechanism pairing and final team thanks. See [Level Three](level-3.md).
- This release preparation changes version/build configuration and documentation, not puzzle logic or authored scene geometry.
- Player and Analytics version: `gold-0.1.1`. Existing production endpoint and collection configuration retained. Analytics still tracks the seven pre-Level-Three gameplay scenes; Level Three instrumentation is not part of this change.

## Build configuration

Unity `6000.3.22f1`, WebGL, IL2CPP, non-development build. Existing `StarFormerAlpha` Web template retained; its version label is generated from Player Settings. Gzip with decompression fallback, hashed payload names, threads disabled, 1920 × 1080 reference size.

Twelve enabled scenes, in build order:

```text
Navigation, IntroBox, IntroBubble, IntroBouncyBall, Level01,
IntroSpider, IntroFan, Level02,
Level03-fire-rope, Level03-water, Level03-carrier, Level03-UCLA
```

`Level03-end` is disabled: the ending happens inside UCLA. Existing legacy/reference scenes remain disabled. Gameplay transitions use scene names.

`GoldReleaseBuild.Build` reuses the Beta validator through a parameterized internal method, preserving the historical Beta entry point. Gold validates its own twelve-scene list, GUIDs, missing scripts, existing Level01/Level02 references and the USC Navigation destination, exports current tracked maps, then invokes the existing map-hash-validating WebGL builder. These static checks do not prove physics traversal or every runtime handoff.

## Local artifact and result

- Output: `Builds/WebGL-Gold-0.1.1/` (ignored by Git).
- Build result: **Succeeded**, process exit 0; BuildReport size **52,470,606 bytes**, duration **1 minute 51 seconds**.
- Evidence: `Logs/Gold011-WebGL.log`, `Logs/GoldReleaseSceneVerification.json`, `Logs/Gold011-artifacts.json` (local, ignored by Git).
- Seven exported runtime files, **52,470,606 bytes** total. See exact SHA-256 list below.
- Unity cleared its dynamic TMP fallback glyph cache during export; that generated source-file churn was restored after building. No authored font change belongs to this release.

## Validation performed

- All twelve enabled scene files exist, agree with their GUIDs and have zero missing MonoBehaviour scripts. Required existing scene-reference checks passed.
- Unity WebGL compilation/linking/export passed. TMP large-method IL2CPP notices were non-fatal.
- Project reference checker: zero errors and six pre-existing class/file-name warnings. They are not new failures, and the enabled-scene missing-script check passed separately.
- Seven tracked analytics map entries were regenerated; catalog/manifest versions match and their source hashes match current scene files. Historical map entries/files retained.
- Local HTTP browser smoke: gold-0.1.1 launch page loaded, Play in Window opened Navigation, USC entered Fire Rope with its welcome art, Home opened Paused, Main Menu confirmation returned to Navigation. No error-level browser console entries were captured during these checks. All seven runtime files returned HTTP 200; the optional favicon request returned 404.

Not performed for this published update: complete Kindergarten-to-finale or Fire Rope-to-UCLA Web playthrough, Level02 completion-button traversal in the exported build, every checkpoint/death/order permutation, touch-device acceptance, performance profiling, production analytics delivery, backend catalog deployment or a complete hosted gameplay regression. Prior developer Unity acceptance is recorded separately in scene docs; it does not substitute for these release-specific checks.

## Safari loading report and follow-up

After publication, the developer reported “The game could not load” on both URLs in Safari. Both failed tabs were observed directly. A normal reload on each tab reached “Ready for a new adventure?”, and Play in Window successfully opened Navigation on both sites. The Gold tab was left at the game menu.

A further check of the normal root resource URLs (without the earlier verification query parameter) returned HTTP 200 and the expected bytes for all seven files. No code change, browser-setting change, cache clearing or redeployment was needed for this recovery. A transient loading or cache issue is plausible, but the original browser error was not captured and the cause remains unconfirmed. This verifies Safari startup after reload, not permanent resolution of every loading failure or full USC traversal.

## Reproduce locally

Close the Editor for this checkout first. Choose a new unused output path; preserve this verified export.

```sh
cd /path/to/StarFormer
release_output="$PWD/Builds/WebGL-Gold-0.1.1-recheck"
if [ -e "$release_output" ]; then
  echo 'Choose an unused output directory.'
else
  /Applications/Unity/Hub/Editor/6000.3.22f1/Unity.app/Contents/MacOS/Unity \
    -batchmode -quit -projectPath "$PWD" -buildTarget WebGL \
    -executeMethod GoldReleaseBuild.Build -customBuildPath "$release_output" \
    -logFile "$PWD/Logs/Gold011-WebGL-recheck.log"
fi
```

Use a graphics-enabled batch invocation because analytics map export renders preview scenes. Serve a completed export over local HTTP rather than opening index.html as a file. Check the log and process result before treating a new output as usable.

## Source records and future updates

Level Three documentation was committed as `ca0b3bc`, and Gold build/version/map preparation as `2e37f4d`. The separate Pages commit above contains the exported website. Builds/Logs remain local artifacts, not source-repository deliverables.

For future publications, use a fresh version/output directory, retain earlier verification evidence, and check the exact destination scope before copying. Verify both committed bytes and hosted files, then run actual browser startup checks; file hashes alone do not establish successful initialization. Publishing the Web player and deploying the Apps Script map catalog are separate operations. The seven-scene analytics coverage is unchanged, and Level Three is not claimed as instrumented.

## Runtime file hashes

| File | Bytes | SHA-256 |
| --- | ---: | --- |
| `Build/2c92c2f4ca497161ca8fc1d1f2e829a0.loader.js` | 47867 | `fea6c5ce45f619ddb27bb12bd2fbe8a16a46089f9ddd6342f5ca669e892409c8` |
| `Build/62e468a2f07ae50b36bae940077e36e7.data.unityweb` | 39332920 | `83c4409421e85346eeed775888a9f455a56d84af25908a8e212d46953a93185c` |
| `Build/8b8aec53f3c20b4ecefd02ddd0bddf71.framework.js.unityweb` | 90090 | `2f56a9071ccd7370a250dbb9885b2908bcc49168181005781c837eec9e610365` |
| `Build/e99738e915a71a6c42943ec00660a5a2.wasm.unityweb` | 12985401 | `0197d3c636a150b4d704af424d2d21b1cf726a1a7106c5015cb82ae1b49a9e2b` |
| `TemplateData/alpha.css` | 2780 | `b0517c74f155f77bce54cc3ee8a54202e6b53bc1490ecfc5c11079ae08ed0ceb` |
| `TemplateData/alpha.js` | 8837 | `578cffa707e5a37150c03050def2c165cc947137b3d5c38e73d1e5cff7c3e2dc` |
| `index.html` | 2711 | `1c13724014fb0766977152b579a05011bca5bda9fd1cd32f9adc32f663774f47` |
