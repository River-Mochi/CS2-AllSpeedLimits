# Roadside prop follow-up (after ASL 1.4.0)

The working experiment is preserved on [feat/roadside-owner-probe at 87f0af6](https://github.com/River-Mochi/CS2-AllSpeedLimits/tree/87f0af66c2e0f19bc78b8651527ecf88cb0c755a). Existing road-owned hydrants and electrical boxes did not disappear after applying CullingInfo masks: 298 hydrants and 285 boxes were selected and restored mechanically, but the visual test failed. Don't repeat that unchanged test. Sidewalk selection pool removal affects subsequent generated objects, not existing ones, and is excluded from the release.

## Curbside lead

- [StreetLightingSystem.cs](https://github.com/RaftermanNZ/Curbside/blob/main/Systems/StreetLightingSystem.cs): per-entity Game.Tools.Hidden plus BatchesUpdated; adds its own ownership marker, releases only its own hidden lights, respects hidden parent, and reconciles explicitly hidden lamps. This is more relevant than decal/mesh tricks because lights are static road props.
- [DecalVisibilitySystem.cs](https://github.com/RaftermanNZ/Curbside/blob/main/Systems/DecalVisibilitySystem.cs): records road, owner, prefab and category in its marker, refuses foreign Hidden, refreshes batches, revalidates owner/prefab, has changed/revealed queries, save hold and restoration. Curbside's lane visibility interception is not required evidence for static props and should not be copied wholesale.
- [PreviewOwnerHideSystem.cs](https://github.com/RaftermanNZ/Curbside/blob/main/Systems/PreviewOwnerHideSystem.cs): TempFlags.Hidden is for temporary preview actors only, not a committed-prop solution.
- [Hidden](https://github.com/River-Mochi/decomp-game/blob/main/Game.Tools/Hidden.cs) is a plain ECS tag; [Unspawned](https://github.com/River-Mochi/decomp-game/blob/main/Game.Objects/Unspawned.cs) is an IEmptySerializable tag with explicit vanilla culling behavior in [PreCullingSystem](https://github.com/River-Mochi/decomp-game/blob/main/Game.Rendering/PreCullingSystem.cs). Neither alone guarantees cosmetic safety. Unspawned is used for lifecycle/spawn logic, not proven appropriate for static decoration.

## Proposed next test (not in 1.4.0)

Review the native Hidden consumers, including search, tool handling, road regeneration, save/load and any reveal systems, plus Curbside's related static light save lifecycle. Keep owner/prefab validation, do not change generation pools or shared prefab flags. In a test copy: add Hidden + BatchesUpdated to a handful of confirmed road-owned static props, only if not already Hidden; track ownership in memory. Check visual disappearance, immediate restore, manually placed and building-owned instances unaffected; confirm road selection, upgrades and save/reload. Test new props/reveal paths only if the first test passes. No direct shared culling tree changes, no Harmony, no ongoing whole-city scan. If Hidden is unsafe, stop and assess another native invalidation route.

No Curbside code imported; research references only. Keep ASL 1.4.0 at the three tested sign/paint features.
