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
        private const byte kRoadsideSpeed = 3;

        private PrefabSystem m_Prefabs = null!;
        private EntityQuery m_SignPrefabs;
        private EntityQuery m_DecorationPrefabs;
        private bool m_LoggedDecorationCandidates;
        private EntityQuery m_Instances;
        private readonly Dictionary<Entity, HiddenPrefab> m_Owned = new Dictionary<Entity, HiddenPrefab>();
        private const int kRefreshPerFrame = 256;
        private readonly List<Entity> m_PendingRefresh = new List<Entity>();
        private int m_PendingRefreshIndex;
        private int PendingRefreshCount => m_PendingRefresh.Count - m_PendingRefreshIndex;
        private bool m_GameLoaded;
        private bool m_HidePaint;
        private bool m_HideNames;
        private bool m_HideRoadsideSpeed;
        private bool m_LoggedSignCandidates;

        [Preserve]
        protected override void OnCreate()
        {
            base.OnCreate();
            m_Prefabs = World.GetOrCreateSystemManaged<PrefabSystem>();
            m_SignPrefabs = GetEntityQuery(
                ComponentType.ReadOnly<TrafficSignData>(), ComponentType.ReadOnly<Game.Prefabs.SubMesh>(),
                ComponentType.Exclude<Deleted>());
            m_DecorationPrefabs = GetEntityQuery(
                ComponentType.ReadOnly<StaticObjectData>(), ComponentType.ReadOnly<Game.Prefabs.SubMesh>(),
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
                (PendingRefreshCount > 0 || m_HidePaint != (Mod.Settings?.HideSpeedPaint == true) ||
                 m_HideNames != (Mod.Settings?.HideStreetNameSigns == true) ||
                 m_HideRoadsideSpeed != (Mod.Settings?.HideRoadsideSpeedSigns == true));
        }

        [Preserve]
        protected override void OnUpdate()
        {
            try
            {
                if (!m_LoggedDecorationCandidates)
                {
                    m_LoggedDecorationCandidates = true;
                    LogDecorationCandidates();
                }
                SetVisibility(Mod.Settings?.HideSpeedPaint == true, Mod.Settings?.HideStreetNameSigns == true,
                    Mod.Settings?.HideRoadsideSpeedSigns == true);
                DrainRefresh(kRefreshPerFrame);
            }
            catch (Exception exception)
            {
                LogUtils.Error("[ASL] Markings: update failed; attempting to restore modified prefab flags.", exception);
                try
                {
                    SetVisibility(false, false, false);
                }
                catch (Exception restoreException)
                {
                    LogUtils.Error("[ASL] Markings: rollback failed; reload the city before further testing.", restoreException);
                }
            }
            finally
            {
                // No ASL rendering job or city query between changes.
                Enabled = PendingRefreshCount > 0;
            }
        }

        internal void SetVisibility(bool hidePaint, bool hideNames, bool hideRoadsideSpeed)
        {
            bool paintChanged = hidePaint != m_HidePaint;
            bool namesChanged = hideNames != m_HideNames;
            bool roadsideChanged = hideRoadsideSpeed != m_HideRoadsideSpeed;
            if (!paintChanged && !namesChanged && !roadsideChanged &&
                !(m_Owned.Count > 0 && !hidePaint && !hideNames && !hideRoadsideSpeed))
            {
                return;
            }

            long start = Stopwatch.GetTimestamp();
            Dependency.Complete();
            long synced = Stopwatch.GetTimestamp();
            Dictionary<Entity, byte> changed = new Dictionary<Entity, byte>();
            int paintMeshes = 0;
            int streetMeshes = 0;
            int roadsideMeshes = 0;

            RestoreUnwanted(hidePaint, hideNames, hideRoadsideSpeed, changed, ref paintMeshes, ref streetMeshes, ref roadsideMeshes);
            if ((hidePaint && paintChanged) || (hideNames && namesChanged) || (hideRoadsideSpeed && roadsideChanged))
            {
                HidePrefabs(hidePaint && paintChanged, hideNames && namesChanged, hideRoadsideSpeed && roadsideChanged,
                    changed, ref paintMeshes, ref streetMeshes, ref roadsideMeshes);
            }

            m_HidePaint = hidePaint;
            m_HideNames = hideNames;
            m_HideRoadsideSpeed = hideRoadsideSpeed;
            long prefabsDone = Stopwatch.GetTimestamp();
            RefreshInstances(changed, out int scanned, out int paintInstances, out int streetInstances, out int roadsideInstances,
                out int redrawCount, out double gatherMs, out double markMs);

            World.GetExistingSystemManaged<SegmentSpeedToolUISystem>()?.PublishMarkingCounts(
                paintChanged ? (hidePaint ? paintInstances : -1) : (int?)null,
                namesChanged ? (hideNames ? streetInstances : -1) : (int?)null,
                roadsideChanged ? (hideRoadsideSpeed ? roadsideInstances : -1) : (int?)null);

            int paintPrefabs = 0;
            int streetPrefabs = 0;
            int roadsidePrefabs = 0;
            foreach (byte category in changed.Values)
            {
                if (category == kPaint) paintPrefabs++;
                else if (category == kStreet) streetPrefabs++;
                else if (category == kRoadsideSpeed) roadsidePrefabs++;
            }

            LogUtils.Info(string.Format(CultureInfo.InvariantCulture,
                "[ASL] Markings one-shot: hidePaint={0} hideStreetNames={1} " +
                "paintPrefabs={2} streetPrefabs={3} paintMeshes={4} streetMeshes={5} " +
                "scanned={6} paintInstances={7} streetInstances={8} redraw={9} " +
                "syncMs={10:F2} prefabMs={11:F2} gatherMs={12:F2} markMs={13:F2} totalMs={14:F2} hideRoadsideSpeed={15} roadsidePrefabs={16} roadsideMeshes={17} roadsideInstances={18}; refresh queued",
                hidePaint, hideNames, paintPrefabs, streetPrefabs, paintMeshes, streetMeshes,
                scanned, paintInstances, streetInstances, redrawCount, ElapsedMs(start, synced),
                ElapsedMs(synced, prefabsDone), gatherMs, markMs, ElapsedMs(start, Stopwatch.GetTimestamp()),
                hideRoadsideSpeed, roadsidePrefabs, roadsideMeshes, roadsideInstances));
        }

        // Temporary read-only inventory for identifying sidewalk decoration prefabs.
        // Runs once per city, on the first existing visibility request.
        private void LogDecorationCandidates()
        {
            using NativeArray<Entity> entities = m_DecorationPrefabs.ToEntityArray(Allocator.Temp);
            foreach (Entity entity in entities)
            {
                if (!m_Prefabs.TryGetPrefab(entity, out StaticObjectPrefab prefab) || prefab == null)
                {
                    continue;
                }

                string name = prefab.name;
                if (name.IndexOf("hydrant", StringComparison.OrdinalIgnoreCase) < 0 &&
                    name.IndexOf("cabinet", StringComparison.OrdinalIgnoreCase) < 0 &&
                    name.IndexOf("electric", StringComparison.OrdinalIgnoreCase) < 0 &&
                    name.IndexOf("utility", StringComparison.OrdinalIgnoreCase) < 0 &&
                    name.IndexOf("box", StringComparison.OrdinalIgnoreCase) < 0 &&
                    name.IndexOf("transformer", StringComparison.OrdinalIgnoreCase) < 0 &&
                    name.IndexOf("power", StringComparison.OrdinalIgnoreCase) < 0 &&
                    name.IndexOf("switch", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                string utility = EntityManager.HasComponent<UtilityObjectData>(entity)
                    ? EntityManager.GetComponentData<UtilityObjectData>(entity).m_UtilityTypes.ToString()
                    : "none";
                LogUtils.Info("[ASL] Roadside candidate: " + name + "; utility=" + utility +
                    "; meshes=" + EntityManager.GetBuffer<Game.Prefabs.SubMesh>(entity, true).Length);
            }
            LogUtils.Info("[ASL] Roadside candidate inventory complete.");
        }

        private void HidePrefabs(bool paint, bool names, bool roadsideSpeed, Dictionary<Entity, byte> changed,
            ref int paintMeshes, ref int streetMeshes, ref int roadsideMeshes)
        {
            HashSet<Entity> paintCandidates = new HashSet<Entity>();
            bool paintGroupFound = false;
            if (paint || roadsideSpeed)
            {
                PrefabID id = new PrefabID(nameof(StaticObjectPrefab), "LaneMarkings Placeholder");
                if (m_Prefabs.TryGetPrefab(id, out PrefabBase prefab) &&
                    m_Prefabs.TryGetEntity(prefab, out Entity group) &&
                    EntityManager.HasBuffer<PlaceholderObjectElement>(group))
                {
                    paintGroupFound = true;
                    DynamicBuffer<PlaceholderObjectElement> members = EntityManager.GetBuffer<PlaceholderObjectElement>(group, true);
                    for (int i = 0; i < members.Length; i++)
                    {
                        paintCandidates.Add(members[i].m_Object);
                    }
                }
                else
                {
                    LogUtils.Warn("[ASL] Markings: LaneMarkings Placeholder not found; speed paint and roadside sign classification skipped.");
                }
            }

            uint paintMask = TrafficSignData.GetTypeMask(TrafficSignType.SpeedLimit);
            uint streetMask = TrafficSignData.GetTypeMask(TrafficSignType.Street);
            uint parkingMask = TrafficSignData.GetTypeMask(TrafficSignType.Parking);
            // One-time prefab inventory for the new feature test and the ParkingControl investigation.
            bool logCandidates = roadsideSpeed && !m_LoggedSignCandidates;
            List<string>? parkingCandidates = logCandidates ? new List<string>() : null;
            List<string>? roadsideCandidates = logCandidates ? new List<string>() : null;
            using NativeArray<Entity> entities = m_SignPrefabs.ToEntityArray(Allocator.Temp);
            using NativeArray<TrafficSignData> signs = m_SignPrefabs.ToComponentDataArray<TrafficSignData>(Allocator.Temp);
            for (int i = 0; i < entities.Length; i++)
            {
                Entity entity = entities[i];
                uint mask = signs[i].m_TypeMask;
                if (parkingCandidates != null && (mask & parkingMask) != 0 &&
                    m_Prefabs.TryGetPrefab(entity, out PrefabBase parkingPrefab))
                {
                    parkingCandidates.Add(parkingPrefab.name);
                }
                byte category = 0;
                if (names && mask == streetMask)
                {
                    category = kStreet;
                    if (m_Prefabs.TryGetPrefab(entity, out PrefabBase streetPrefab)) LogUtils.Info("[ASL] Street name sign prefab: " + streetPrefab.name);
                }
                else if (paintGroupFound && mask == paintMask)
                {
                    if (paintCandidates.Contains(entity))
                    {
                        if (paint) category = kPaint;
                    }
                    else if (roadsideSpeed && IsRoadsideSpeedPrefab(entity))
                    {
                        category = kRoadsideSpeed;
                        if (roadsideCandidates != null && m_Prefabs.TryGetPrefab(entity, out PrefabBase roadsidePrefab))
                        {
                            roadsideCandidates.Add(roadsidePrefab.name);
                        }
                    }
                }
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
                else if (category == kStreet) streetMeshes += original.Count;
                else roadsideMeshes += original.Count;
            }

            if (logCandidates)
            {
                m_LoggedSignCandidates = true;
                LogUtils.Info("[ASL] Markings prefab inventory: roadside speed signs: " +
                    string.Join(", ", roadsideCandidates!) + "; parking signs: " + string.Join(", ", parkingCandidates!));
            }
        }

        // A roadside speed sign must be a concrete static object with real
        // non-decal meshes, never a lane marking or a multi-purpose traffic sign.
        private bool IsRoadsideSpeedPrefab(Entity entity)
        {
            if (!m_Prefabs.TryGetPrefab(entity, out StaticObjectPrefab prefab) || prefab == null)
            {
                return false;
            }

            DynamicBuffer<Game.Prefabs.SubMesh> meshes = EntityManager.GetBuffer<Game.Prefabs.SubMesh>(entity, true);
            if (meshes.Length == 0)
            {
                return false;
            }

            for (int i = 0; i < meshes.Length; i++)
            {
                if (!EntityManager.HasComponent<MeshData>(meshes[i].m_SubMesh) ||
                    (EntityManager.GetComponentData<MeshData>(meshes[i].m_SubMesh).m_State & MeshFlags.Decal) != 0)
                {
                    return false;
                }
            }

            return true;
        }

        private void RestoreUnwanted(bool hidePaint, bool hideNames, bool hideRoadsideSpeed, Dictionary<Entity, byte> changed,
            ref int paintMeshes, ref int streetMeshes, ref int roadsideMeshes)
        {
            List<Entity> restored = new List<Entity>();
            foreach (KeyValuePair<Entity, HiddenPrefab> pair in m_Owned)
            {
                byte category = pair.Value.Category;
                if (category == kPaint ? hidePaint : category == kStreet ? hideNames : hideRoadsideSpeed)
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
                else if (category == kStreet) streetMeshes += count;
                else roadsideMeshes += count;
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
            m_PendingRefresh.Clear();
            m_PendingRefreshIndex = 0;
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
            m_HideRoadsideSpeed = false;
            m_LoggedSignCandidates = false;
            m_LoggedDecorationCandidates = false;
            World.GetExistingSystemManaged<SegmentSpeedToolUISystem>()?.PublishMarkingCounts(-1, -1, -1);
        }

        private void RefreshInstances(Dictionary<Entity, byte> changed, out int scanned,
            out int paintInstances, out int streetInstances, out int roadsideInstances, out int redrawCount, out double gatherMs, out double markMs)
        {
            scanned = paintInstances = streetInstances = roadsideInstances = redrawCount = 0;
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
                else if (match.Category == kStreet) streetInstances++;
                else roadsideInstances++;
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
                for (int i = 0; i < redraw.Length; i++) m_PendingRefresh.Add(redraw[i]);
            }

            gatherMs = ElapsedMs(start, gathered);
            markMs = ElapsedMs(gathered, Stopwatch.GetTimestamp());
        }

        internal void DrainRefresh(int limit)
        {
            if (PendingRefreshCount == 0) return;
            long start = Stopwatch.GetTimestamp();
            using NativeList<Entity> batch = new NativeList<Entity>(Allocator.Temp);
            HashSet<Entity> seen = new HashSet<Entity>();
            int checkedCount = 0;
            while (PendingRefreshCount > 0 && checkedCount < limit)
            {
                Entity entity = m_PendingRefresh[m_PendingRefreshIndex++];
                checkedCount++;
                if (EntityManager.Exists(entity) && EntityManager.HasComponent<MeshBatch>(entity) &&
                    !EntityManager.HasComponent<Deleted>(entity) && !EntityManager.HasComponent<BatchesUpdated>(entity))
                {
                    // Duplicate entries can occur after a rapid toggle.
                    if (seen.Add(entity)) batch.Add(entity);
                }
                if (limit != int.MaxValue && ElapsedMs(start, Stopwatch.GetTimestamp()) >= 1.0) break;
            }
            if (batch.Length > 0) EntityManager.AddComponent<BatchesUpdated>(batch.AsArray());
            if (PendingRefreshCount == 0)
            {
                m_PendingRefresh.Clear();
                m_PendingRefreshIndex = 0;
                LogUtils.Info("[ASL] Markings refresh complete; idle");
            }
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
