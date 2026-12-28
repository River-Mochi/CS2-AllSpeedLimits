# Markings — experimental large-city test (1.7.0f1)

**Test copies only.** Use the Release build for visual and persistence tests; use the opt-in Debug build below only for diagnostics. The visibility technique is experimental: vanilla object batching selects exactly one left/right traffic flag and checks that every required prefab SubMesh flag is present. ASL temporarily requires both, leaving the mesh, entity and lane data intact. It restores the bits it added. This is not a documented visibility API.

The system wakes on a preference change or city load, then disables itself. It does not schedule a culling job each rendering frame. The refresh scans concrete render instances once in a Burst parallel chunk job and tags only matching instances with BatchesUpdated. Existing tags are not duplicated. Rendering refresh is queued in batches of at most 256 candidates per PreCulling update, with a 1 ms soft preparation budget. Vanilla rebuild time is additional and must be measured. All instances sharing a matching prefab are affected, including manually placed copies and tool previews; verify whether that is acceptable.

## A. Functional and persistence tests (10–15 minutes per city)

1. Make a separate named save of a large city, ideally with speed paint, roadside speed signs and street name signs. Note region, population, mods, game version and approximate hardware. If available, repeat on a different traffic side and theme. Do not overwrite the original save.
2. Start with all three Markings options OFF. Pause the game, choose a close road view containing painted numbers, street name signs, speed-limit poles, and other traffic signs. Record a few custom lane speeds in ASL.
3. Toggle painted speed limits ON: numeric paint should vanish, but roadside speed-limit signs, street name signs, arrows and crossings should remain. Pan away/back, zoom, then switch OFF. Record any delay or missing visuals.
4. First toggle roadside speed signs ON independently: only standalone speed limit signs should vanish, not painted numbers, street names, yield/stop or parking signs. Toggle OFF and verify restoration. Then toggle street name signs ON: verify the whole pole and sign face vanish, including different orientations. Speed-limit poles, traffic lights and road markings must remain. Pan away/back, zoom and switch OFF. Each category should return without a road update.
5. Turn all three ON, close the ASL panel, unpause, create and upgrade a few roads, and verify that newly generated signs remain hidden. Test a junction update and a different camera view. Check the custom lane speeds again. Toggle each category OFF independently, then all OFF. Repeat OFF/ON quickly to detect stale state.
6. Enable all three, save to a new slot, return to menu and reload. Then fully restart the game with ASL installed and reload. All three should be hidden. Load a different city with the preferences still ON.
7. With all three still ON, exit the game, disable ASL in the test playset, restart, and load the separate save WITHOUT ASL. Vanilla signage and paint should be visible without upgrading roads; the existing custom-speed retention should be unchanged from ASL's normal uninstall behavior. Do not overwrite the test save without ASL. Re-enable ASL and check the log.
8. Test coexistence with Better Bulldozer on a separate copy, if installed: ASL must not recreate objects deliberately removed by BB. Verify manual sign objects and placement previews if used.

9. Click each tab, then drag from each tab without switching it. Verify the bottom grip and blank header still drag. On a fresh settings profile, open the toolbar and confirm the hint appears below the GTL row on the left. Move the hint, restart and check that its position is retained.

Fail this experimental technique for wrong signs hidden, incomplete poles, signs reappearing while enabled, other visual damage, save/load errors, or lane speed changes. Do not publish until resolved.

## B. Toggle cost — one-shot log (opt-in Debug only)

```bash
dotnet build AllSpeedLimits/AllSpeedLimits.csproj -c Debug -t:Rebuild -p:ASLMarkingsDiagnostics=true
```

Normal Debug and all Release builds omit verbose counts and timing logs. Use Release for real gameplay performance comparisons.

In Git Bash (Windows):

```bash
LOG="$HOME/AppData/LocalLow/Colossal Order/Cities Skylines II/Logs/AllSpeedLimits.log"
grep -F 'Markings one-shot:' "$LOG"
```

If your profile is located elsewhere, use the corresponding absolute path. Capture the whole ASL log on failures (and Player.log if needed). In the opt-in Debug build, each real change logs:

- paintPrefabs/streetPrefabs/roadsidePrefabs and paintMeshes/streetMeshes/roadsideMeshes: number actually changed (or restored) on this action.
- scanned: number of eligible concrete render entities considered, not the number of signs.
- paintInstances/streetInstances/roadsideInstances: number of matching instances for the changed categories.
- redraw: number newly tagged for vanilla batch refresh; instances already marked BatchesUpdated are included in the matching counts but not redraw.
- syncMs: initial ASL dependency completion. prefabMs: classification/flag restoration or changes, including relevant ECS syncs. gatherMs: query, parallel job, wait and collection. markMs: bulk structural tagging. totalMs: ASL's entire one-shot operation through these stages. The numbers do NOT include later vanilla batch rebuilding, GPU work, or UI/settings save overhead.

On a fixed camera with simulation paused:
- Run paint ON/OFF, street ON/OFF, roadside speed signs ON/OFF, all ON/OFF (the panel issues separate requests per toggle), with 5 seconds between actions; repeat 3 times.
- Keep the first pass separate (Burst compilation/cache warmup). Do not discard a genuine cold-start hitch.
- Record median and worst warm toggle time per category. Check for zero prefab/instance counts when visible signs exist.
- Repeat in the largest available city. Do not infer a threshold from population alone; log the actual instance count.

Wait for Markings refresh complete; idle. Verify that no additional one-shot lines appear while the panel is closed, the settings are unchanged or new roads are created (a city load is the exception).

## C. Steady-state FPS and simulation

Use the same save, graphics settings, weather/time, camera/view and playset for all comparisons. Disable ASL speed overlay and close ASL after setting each combination. Measure with a frame-time capture/overlay (e.g. PresentMon/CapFrameX if installed). Do not use only instantaneous FPS. Keep frame limit/VSync consistent; if measuring headroom, use uncapped FPS in every run.

For each of all OFF, paint only, street name signs only, roadside speed signs only, all ON:
1. Wait 10 seconds for redraw; capture 30 seconds stationary at the same dense road view, paused.
2. Repeat a reproducible camera pan/zoom for 30 seconds, paused.
3. For simulation, use the same saved starting point and camera, run at the same speed for 60 real seconds; compare simulated time elapsed. Restart from the same save for each configuration.
4. Repeat at least 3 times, alternate the order and finish with all OFF again. If runs vary, repeat or control the sources of variation.

Record frame-time median, p95 and p99 (ms, smaller is better), and simulation time elapsed. Average FPS is optional. If able to use the Unity profiler, also compare the CPU main thread, render thread, vanilla PreCullingSystem/BatchInstanceSystem and ASL RoadMarkingVisibilitySystem. After a change the latter should be disabled, not scheduling jobs. Compare against branch commit 805b41d (previous per-render filter) in a separate build if useful; use the same save for an apples-to-apples comparison.

Toggle capture: record 5 seconds before and at least 10 seconds after the toggle to see worst frame, number of slow frames and time to settle. Record ASL log timing separately; vanilla batch update can take longer than the logged ASL time.

## D. When to batch

These are proposed engineering targets, not measured claims or official game limits.

| Measurement (warm runs) | Decision |
| --- | --- |
| Toggle is visually instant (no noticeable hitch); ASL total generally <= 4 ms; frame spikes similar to baseline | Keep the existing one-shot bulk refresh. |
| Gather frequently exceeds ~4 ms | Inspect query/chunk/job profiler and allocations. Already parallel; reduce scan scope only if it preserves every affected instance. Do not throttle blindly. |
| Bulk marker step frequently exceeds ~4 ms, or visible toggle causes frame spikes | Profile marker tagging and vanilla batch build separately. Consider distributing refresh over frames using bounded batches of still-valid matching entities. |
| ASL or vanilla refresh repeatedly blocks a frame for > 33.3 ms at a 30 FPS budget (or > 16.7 ms at 60 FPS, or adds noticeable extra hitch at the player's baseline) | Treat as batching candidate even if average FPS is fine. Retest with a 2–4 ms refresh budget; tune from captured data. |
| Enabled-state median/p95 frame time or sim progress reproducibly regresses > ~3% versus OFF, beyond run-to-run noise | Investigate before release. The one-shot system should be idle; compare vanilla render workload and any other mod interactions. |

Chunk scheduling parallelizes the scan; it does not spread work across frames. If throttling becomes necessary, keep the prefab visibility change atomic and spread ONLY BatchesUpdated tagging across frames, coalesce rapid toggles, validate surviving entities and prefab identity, and discard pending work on city unload. Retest visual latency and worst frame. Avoid a permanent polling loop merely to enforce a cosmetic preference.

Report template:

| City / region / population | State/action | changed paint/street/roadside prefabs | matching paint/street/roadside instances | ASL total / gather / mark ms | median/p95/p99 frame ms | worst toggle frame ms | simulated time / 60 s | visual result |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |

Attach logs, note first toggle separately, and report whether the uninstall test passed.

The previous prefab inventory and experimental sidewalk-prop research are preserved on `feat/roadside-owner-probe` (87f0af6); neither runs in the release candidate. No count is shown on the panel.
