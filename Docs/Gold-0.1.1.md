# Gold 0.1.1 — local release candidate

Prepared November 30, 2026. **Not committed, pushed or published by this preparation.** Existing hosted Gold 0.1.0, the root index, X-MAGIC and the Pages checkout are unchanged.

## Source and scope

- Source: `main` at `6a99640c2d911be395f19534c8399ced55a7fbb1`, the merge of [PR #33](https://github.com/XtraLuck21/StarFormer/pull/33), plus the uncommitted release preparation documented here.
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

Not performed for this candidate: complete Kindergarten-to-finale or Fire Rope-to-UCLA Web playthrough, Level02 completion-button traversal in the exported build, every checkpoint/death/order permutation, touch-device acceptance, performance profiling, production analytics delivery, backend catalog deployment or hosted verification. Prior developer Unity acceptance is recorded separately in scene docs; it does not substitute for these candidate-specific checks.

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

## Commit groups and later publication

1. Level Three documentation: `level-3.md`, GameplaySpec, ScriptGuide, CheckpointGuidance, level-2 and UCLA rally notes.
2. Gold preparation: this record, README/publishing guide, version/build settings, Gold build helper and shared validator refactor, current map catalogs/manifest and seven generated map images.

Do not stage Builds/Logs or generated performance-test resources. Source commits will be created by the owner. The source revision above is the merged baseline, not a future commit hash containing preparation changes.

Before later publication, complete the desired browser/device acceptance, confirm publication destinations, commit the intended source changes, and compare the copied package against these hashes. Publishing the Web player and deploying the Apps Script map catalog are separate operations. Do not add an unpublished candidate to the published-release history or claim that refreshed local catalogs are live. Record eventual publishing commit/deployment/hosted checks only when performed.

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
