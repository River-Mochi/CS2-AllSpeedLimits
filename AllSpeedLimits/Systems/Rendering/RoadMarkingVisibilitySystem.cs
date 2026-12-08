// <copyright file="RoadMarkingVisibilitySystem.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using Colossal.Serialization.Entities;
using CS2Shared.RiverMochi;
using Game;
using Game.Common;
using Game.Prefabs;
using Game.Rendering;
using Unity.Burst;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using UnityEngine.Scripting;

namespace RoadRailSpeeds.Systems
{
    [Preserve]
    public partial class RoadMarkingVisibilitySystem : GameSystemBase
    {
        // Experimental: vanilla BatchInstanceSystem supplies exactly one traffic-side
        // bit and requires all SubMesh flags to match. Requiring both excludes the
        // mesh in either traffic region without changing mesh indices or deleting it.
        // SubMesh is IEmptySerializable: these are runtime prefab flags, not save data.
        private const SubMeshFlags kHideFlags =
            SubMeshFlags.RequireLeftHandTraffic | SubMeshFlags.RequireRightHandTraffic;
        private const byte kPaint = 1;
        private const byte kStreet = 2;

        private PrefabSystem m_Prefabs = null!;
        private EntityQuery m_SignPrefabs;
        private EntityQuery m_Instances;
        private readonly Dictionary<Entity, HiddenPrefab> m_Owned = new Dictionary<Entity, HiddenPrefab>();
        private bool m_GameLoaded;
        private bool m_HidePaint;
        private bool m_HideNames;

        [Preserve]
        protected override void OnCreate()
        {
            base.OnCreate();
            m_Prefabs = World.GetOrCreateSystemManaged<PrefabSystem>();
            m_SignPrefabs = GetEntityQuery(
                ComponentType.ReadOnly<TrafficSignData>(), ComponentType.ReadOnly<Game.Prefabs.SubMesh>(),
                ComponentType.Exclude<Deleted>());
            // Prefab flags affect all instances using that exact prefab, including
            // manually placed instances and temporary previews, not just Secondary.
            m_Instances = GetEntityQuery(
                ComponentType.ReadOnly<Game.Objects.Object>(), ComponentType.ReadOnly<PrefabRef>(),
                ComponentType.ReadOnly<CullingInfo>(), ComponentType.ReadOnly<MeshBatch>(),
                ComponentType.Exclude<Deleted>());
            Enabled = false;
        }

        protected override void OnGamePreload(Purpose purpose, GameMode mode)
        {
            base.OnGamePreload(purpose, mode);
            m_GameLoaded = false;
            Enabled = false;
            // A new city may reuse the prefab world. Restore our runtime changes
            // before it starts; new instances will build their render batches normally.
            RestoreAllBeforeLoad();
        }

        protected override void OnGameLoadingComplete(Purpose purpose, GameMode mode)
        {
            base.OnGameLoadingComplete(purpose, mode);
            m_GameLoaded = mode == GameMode.Game;
            RequestRefresh();
        }

        internal void RequestRefresh()
        {
            Enabled = m_GameLoaded &&
                (m_HidePaint != (Mod.Settings?.HideSpeedPaint == true) ||
                 m_HideNames != (Mod.Settings?.HideStreetNameSigns == true));
        }

        [Preserve]
        protected override void OnUpdate()
        {
            try
            {
                SetVisibility(Mod.Settings?.HideSpeedPaint == true, Mod.Settings?.HideStreetNameSigns == true);
            }
            catch (Exception exception)
            {
                LogUtils.Error("[ASL] Markings: update failed; attempting to restore modified prefab flags.", exception);
                try
                {
                    SetVisibility(false, false);
                }
                catch (Exception restoreException)
                {
                    LogUtils.Error("[ASL] Markings: rollback failed; reload the city before further testing.", restoreException);
                }
            }
            finally
            {
                // No ASL rendering job or city query between changes.
                Enabled = false;
            }
        }

        internal void SetVisibility(bool hidePaint, bool hideNames)
        {
            bool paintChanged = hidePaint != m_HidePaint;
            bool namesChanged = hideNames != m_HideNames;
            if (!paintChanged && !namesChanged && !(m_Owned.Count > 0 && !hidePaint && !hideNames))
            {
                return;
            }

            long start = Stopwatch.GetTimestamp();
            Dependency.Complete();
            long synced = Stopwatch.GetTimestamp();
            Dictionary<Entity, byte> changed = new Dictionary<Entity, byte>();
            int paintMeshes = 0;
            int streetMeshes = 0;

            RestoreUnwanted(hidePaint, hideNames, changed, ref paintMeshes, ref streetMeshes);
            if ((hidePaint && paintChanged) || (hideNames && namesChanged))
            {
                HidePrefabs(hidePaint && paintChanged, hideNames && namesChanged,
                    changed, ref paintMeshes, ref streetMeshes);
            }

            m_HidePaint = hidePaint;
            m_HideNames = hideNames;
            long prefabsDone = Stopwatch.GetTimestamp();
            RefreshInstances(changed, out int scanned, out int paintInstances, out int streetInstances,
                out int redrawCount, out double gatherMs, out double markMs);

            int paintPrefabs = 0;
            int streetPrefabs = 0;
            foreach (byte category in changed.Values)
            {
                if (category == kPaint) paintPrefabs++;
                else if (category == kStreet) streetPrefabs++;
            }

            LogUtils.Info(string.Format(CultureInfo.InvariantCulture,
                "[ASL] Markings one-shot: hidePaint={0} hideStreetNames={1} " +
                "paintPrefabs={2} streetPrefabs={3} paintMeshes={4} streetMeshes={5} " +
                "scanned={6} paintInstances={7} streetInstances={8} redraw={9} " +
                "syncMs={10:F2} prefabMs={11:F2} gatherMs={12:F2} markMs={13:F2} totalMs={14:F2}; idle",
                hidePaint, hideNames, paintPrefabs, streetPrefabs, paintMeshes, streetMeshes,
                scanned, paintInstances, streetInstances, redrawCount, ElapsedMs(start, synced),
                ElapsedMs(synced, prefabsDone), gatherMs, markMs, ElapsedMs(start, Stopwatch.GetTimestamp())));
        }

        private void HidePrefabs(bool paint, bool names, Dictionary<Entity, byte> changed,
            ref int paintMeshes, ref int streetMeshes)
        {
            HashSet<Entity> paintCandidates = new HashSet<Entity>();
            if (paint)
            {
                PrefabID id = new PrefabID(nameof(StaticObjectPrefab), "LaneMarkings Placeholder");
                if (m_Prefabs.TryGetPrefab(id, out PrefabBase prefab) &&
                    m_Prefabs.TryGetEntity(prefab, out Entity group) &&
                    EntityManager.HasBuffer<PlaceholderObjectElement>(group))
                {
                    DynamicBuffer<PlaceholderObjectElement> members = EntityManager.GetBuffer<PlaceholderObjectElement>(group, true);
                    for (int i = 0; i < members.Length; i++)
                    {
                        paintCandidates.Add(members[i].m_Object);
                    }
                }
                else
                {
                    LogUtils.Warn("[ASL] Markings: LaneMarkings Placeholder not found; no painted speed prefabs changed.");
                }
            }

            uint paintMask = TrafficSignData.GetTypeMask(TrafficSignType.SpeedLimit);
            uint streetMask = TrafficSignData.GetTypeMask(TrafficSignType.Street);
            using NativeArray<Entity> entities = m_SignPrefabs.ToEntityArray(Allocator.Temp);
            using NativeArray<TrafficSignData> signs = m_SignPrefabs.ToComponentDataArray<TrafficSignData>(Allocator.Temp);
            for (int i = 0; i < entities.Length; i++)
            {
                Entity entity = entities[i];
                uint mask = signs[i].m_TypeMask;
                byte category = names && mask == streetMask ? kStreet :
                    paint && mask == paintMask && paintCandidates.Contains(entity) ? kPaint : (byte)0;
                if (category == 0 || m_Owned.ContainsKey(entity))
                {
                    continue;
                }

                DynamicBuffer<Game.Prefabs.SubMesh> meshes = EntityManager.GetBuffer<Game.Prefabs.SubMesh>(entity);
                List<MeshChange> original = new List<MeshChange>(meshes.Length);
                for (int j = 0; j < meshes.Length; j++)
                {
                    Game.Prefabs.SubMesh mesh = meshes[j];
                    SubMeshFlags added = kHideFlags & ~mesh.m_Flags;
                    if (added == 0)
                    {
                        continue;
                    }

                    original.Add(new MeshChange(j, mesh.m_SubMesh, added));
                }

                if (original.Count == 0)
                {
                    continue;
                }

                // Record ownership before making any writes so a partial failure
                // can still restore the flags that we intended to change.
                m_Owned.Add(entity, new HiddenPrefab(category, original));
                foreach (MeshChange entry in original)
                {
                    Game.Prefabs.SubMesh mesh = meshes[entry.Index];
                    mesh.m_Flags |= entry.Added;
                    meshes[entry.Index] = mesh;
                }

                changed[entity] = category;
                if (category == kPaint) paintMeshes += original.Count;
                else streetMeshes += original.Count;
            }
        }

        private void RestoreUnwanted(bool hidePaint, bool hideNames, Dictionary<Entity, byte> changed,
            ref int paintMeshes, ref int streetMeshes)
        {
            List<Entity> restored = new List<Entity>();
            foreach (KeyValuePair<Entity, HiddenPrefab> pair in m_Owned)
            {
                byte category = pair.Value.Category;
                if (category == kPaint ? hidePaint : hideNames)
                {
                    continue;
                }

                int count = RestorePrefab(pair.Key, pair.Value);
                restored.Add(pair.Key);
                if (count == 0)
                {
                    continue;
                }

                changed[pair.Key] = category;
                if (category == kPaint) paintMeshes += count;
                else streetMeshes += count;
            }

            foreach (Entity entity in restored)
            {
                m_Owned.Remove(entity);
            }
        }

        private int RestorePrefab(Entity entity, HiddenPrefab state)
        {
            if (!EntityManager.Exists(entity) || !EntityManager.HasBuffer<Game.Prefabs.SubMesh>(entity))
            {
                return 0;
            }

            DynamicBuffer<Game.Prefabs.SubMesh> meshes = EntityManager.GetBuffer<Game.Prefabs.SubMesh>(entity);
            int restored = 0;
            foreach (MeshChange original in state.Meshes)
            {
                if (original.Index >= meshes.Length || meshes[original.Index].m_SubMesh != original.Mesh)
                {
                    LogUtils.Warn("[ASL] Markings: prefab mesh layout changed; skipped restoring that slot.");
                    continue;
                }

                Game.Prefabs.SubMesh mesh = meshes[original.Index];
                if ((mesh.m_Flags & original.Added) != 0)
                {
                    // Only undo bits added by ASL; preserve other runtime flag changes.
                    mesh.m_Flags &= ~original.Added;
                    meshes[original.Index] = mesh;
                    restored++;
                }
            }

            return restored;
        }

        private void RestoreAllBeforeLoad()
        {
            if (m_Owned.Count > 0)
            {
                Dependency.Complete();
                foreach (KeyValuePair<Entity, HiddenPrefab> pair in m_Owned)
                {
                    RestorePrefab(pair.Key, pair.Value);
                }

                m_Owned.Clear();
            }

            m_HidePaint = false;
            m_HideNames = false;
        }

        private void RefreshInstances(Dictionary<Entity, byte> changed, out int scanned,
            out int paintInstances, out int streetInstances, out int redrawCount, out double gatherMs, out double markMs)
        {
            scanned = paintInstances = streetInstances = redrawCount = 0;
            gatherMs = markMs = 0;
            if (changed.Count == 0)
            {
                return;
            }

            long start = Stopwatch.GetTimestamp();
            scanned = m_Instances.CalculateEntityCount();
            using NativeParallelHashMap<Entity, byte> targets =
                new NativeParallelHashMap<Entity, byte>(changed.Count, Allocator.TempJob);
            foreach (KeyValuePair<Entity, byte> pair in changed)
            {
                targets.TryAdd(pair.Key, pair.Value);
            }

            // Queue only matching instances, not an array sized to the whole city.
            using NativeQueue<RefreshMatch> matches = new NativeQueue<RefreshMatch>(Allocator.TempJob);
            Dependency = new GatherRefreshJob
            {
                Entities = GetEntityTypeHandle(),
                Prefabs = GetComponentTypeHandle<PrefabRef>(true),
                BatchesUpdatedType = GetComponentTypeHandle<BatchesUpdated>(true),
                Targets = targets,
                Matches = matches.AsParallelWriter()
            }.ScheduleParallel(m_Instances, Dependency);
            Dependency.Complete();

            using NativeList<Entity> redraw = new NativeList<Entity>(Allocator.Temp);
            while (matches.TryDequeue(out RefreshMatch match))
            {
                if (match.Category == kPaint) paintInstances++;
                else streetInstances++;
                if (match.NeedsRedraw != 0)
                {
                    redraw.Add(match.Entity);
                }
            }

            long gathered = Stopwatch.GetTimestamp();
            redrawCount = redraw.Length;
            if (redrawCount > 0)
            {
                // One structural batch, before vanilla PreCullingSystem. Never mark
                // road owners Updated; only these render instances need new batches.
                EntityManager.AddComponent<BatchesUpdated>(redraw.AsArray());
            }

            gatherMs = ElapsedMs(start, gathered);
            markMs = ElapsedMs(gathered, Stopwatch.GetTimestamp());
        }

        private static double ElapsedMs(long start, long end)
        {
            return (end - start) * 1000.0 / Stopwatch.Frequency;
        }

        private sealed class HiddenPrefab
        {
            public readonly byte Category;
            public readonly List<MeshChange> Meshes;

            public HiddenPrefab(byte category, List<MeshChange> meshes)
            {
                Category = category;
                Meshes = meshes;
            }
        }

        private readonly struct MeshChange
        {
            public readonly int Index;
            public readonly Entity Mesh;
            public readonly SubMeshFlags Added;

            public MeshChange(int index, Entity mesh, SubMeshFlags added)
            {
                Index = index;
                Mesh = mesh;
                Added = added;
            }
        }

        private struct RefreshMatch
        {
            public Entity Entity;
            public byte Category;
            public byte NeedsRedraw;
        }

        [BurstCompile]
        private struct GatherRefreshJob : IJobChunk
        {
            [ReadOnly] public EntityTypeHandle Entities;
            [ReadOnly] public ComponentTypeHandle<PrefabRef> Prefabs;
            [ReadOnly] public ComponentTypeHandle<BatchesUpdated> BatchesUpdatedType;
            [ReadOnly] public NativeParallelHashMap<Entity, byte> Targets;
            public NativeQueue<RefreshMatch>.ParallelWriter Matches;

            public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
            {
                NativeArray<Entity> entities = chunk.GetNativeArray(Entities);
                NativeArray<PrefabRef> prefabs = chunk.GetNativeArray(ref Prefabs);
                byte needsRedraw = chunk.Has(ref BatchesUpdatedType) ? (byte)0 : (byte)1;
                for (int i = 0; i < chunk.Count; i++)
                {
                    if (Targets.TryGetValue(prefabs[i].m_Prefab, out byte category))
                    {
                        Matches.Enqueue(new RefreshMatch { Entity = entities[i], Category = category, NeedsRedraw = needsRedraw });
                    }
                }
            }
        }
    }
}
