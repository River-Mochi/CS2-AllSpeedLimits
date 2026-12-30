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
#if DEBUG && ASL_MARKINGS_DIAGNOSTICS
using System.Globalization;
#endif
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
        // Vanilla BatchInstanceSystem supplies exactly one traffic-side
        // bit and requires all SubMesh flags to match. Requiring both excludes the
        // mesh in either traffic region without changing mesh indices or deleting it.
        // SubMesh is IEmptySerializable: these are runtime prefab flags, not save data.
        private const SubMeshFlags kHideFlags =
            SubMeshFlags.RequireLeftHandTraffic | SubMeshFlags.RequireRightHandTraffic;
        private const byte kPaint = 1;
        private const byte kStreet = 2;
        private const byte kRoadsideSpeed = 3;
        private const byte kArrow = 4;

        private PrefabSystem m_Prefabs = null!;
        private EntityQuery m_SignPrefabs;
        private EntityQuery m_ArrowPrefabs;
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
        private bool m_HideArrows;

        // Snapshot counts from the existing refresh queue, never a separate scan.
        private int m_InitialPaintInstances;
        private int m_InitialStreetInstances;
        private int m_InitialRoadsideInstances;
        private int m_InitialArrowInstances;
        internal int InitialAffectedCount { get; private set; }

        [Preserve]
        protected override void OnCreate()
        {
            base.OnCreate();
            m_Prefabs = World.GetOrCreateSystemManaged<PrefabSystem>();
            m_SignPrefabs = SystemAPI.QueryBuilder()
                .WithAll<TrafficSignData, Game.Prefabs.SubMesh>()
                .WithNone<Deleted>()
                .Build();
            m_ArrowPrefabs = SystemAPI.QueryBuilder()
                .WithAll<LaneDirectionData, Game.Prefabs.SubMesh>()
                .WithNone<Deleted>()
                .Build();
            // Prefab flags affect all instances using that exact prefab, including
            // manually placed instances and temporary previews, not just Secondary.
            m_Instances = SystemAPI.QueryBuilder()
                .WithAll<Game.Objects.Object, PrefabRef, CullingInfo, MeshBatch>()
                .WithNone<Deleted>()
                .Build();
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
                 m_HideRoadsideSpeed != (Mod.Settings?.HideRoadsideSpeedSigns == true) ||
                 m_HideArrows != (Mod.Settings?.HideLaneArrows == true));
        }

        [Preserve]
        protected override void OnUpdate()
        {
            try
            {
                SetVisibility(Mod.Settings?.HideSpeedPaint == true, Mod.Settings?.HideStreetNameSigns == true,
                    Mod.Settings?.HideRoadsideSpeedSigns == true, Mod.Settings?.HideLaneArrows == true);
                DrainRefresh(kRefreshPerFrame);
            }
            catch (Exception exception)
            {
                LogUtils.Error("[ASL] Markings: update failed; attempting to restore modified prefab flags.", exception);
                try
                {
                    SetVisibility(false, false, false, false);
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

        internal void SetVisibility(bool hidePaint, bool hideNames, bool hideRoadsideSpeed, bool hideArrows)
        {
            bool paintChanged = hidePaint != m_HidePaint;
            bool namesChanged = hideNames != m_HideNames;
            bool roadsideChanged = hideRoadsideSpeed != m_HideRoadsideSpeed;
            bool arrowsChanged = hideArrows != m_HideArrows;
            if (!paintChanged && !namesChanged && !roadsideChanged && !arrowsChanged &&
                !(m_Owned.Count > 0 && !hidePaint && !hideNames && !hideRoadsideSpeed && !hideArrows))
            {
                return;
            }

#if DEBUG && ASL_MARKINGS_DIAGNOSTICS
            long start = Stopwatch.GetTimestamp();
#endif
            Dependency.Complete();
#if DEBUG && ASL_MARKINGS_DIAGNOSTICS
            long synced = Stopwatch.GetTimestamp();
#endif
            Dictionary<Entity, byte> changed = new Dictionary<Entity, byte>();
            int paintMeshes = 0;
            int streetMeshes = 0;
            int roadsideMeshes = 0;
            int arrowMeshes = 0;

            RestoreUnwanted(hidePaint, hideNames, hideRoadsideSpeed, hideArrows, changed, ref paintMeshes, ref streetMeshes, ref roadsideMeshes, ref arrowMeshes);
            if ((hidePaint && paintChanged) || (hideNames && namesChanged) || (hideRoadsideSpeed && roadsideChanged))
            {
                HidePrefabs(hidePaint && paintChanged, hideNames && namesChanged, hideRoadsideSpeed && roadsideChanged,
                    changed, ref paintMeshes, ref streetMeshes, ref roadsideMeshes);
            }

            if (hideArrows && arrowsChanged)
            {
                HideArrowPrefabs(changed, ref arrowMeshes);
            }

            m_HideArrows = hideArrows;
            m_HidePaint = hidePaint;
            m_HideNames = hideNames;
            m_HideRoadsideSpeed = hideRoadsideSpeed;
#if DEBUG && ASL_MARKINGS_DIAGNOSTICS
            long prefabsDone = Stopwatch.GetTimestamp();
#endif
            RefreshInstances(changed, out int scanned, out int paintInstances, out int streetInstances, out int roadsideInstances, out int arrowInstances,
                out int redrawCount, out double gatherMs, out double markMs);

            // The count for each category is replaced only when that switch changes.
            // New roads inherit prefab visibility without any further counting.
            List<string> summaries = new List<string>(4);
            if (namesChanged)
            {
                m_InitialStreetInstances = hideNames ? streetInstances : 0;
                summaries.Add(DescribeVisibilityChange("street name signs", hideNames, streetInstances));
            }
            if (roadsideChanged)
            {
                m_InitialRoadsideInstances = hideRoadsideSpeed ? roadsideInstances : 0;
                summaries.Add(DescribeVisibilityChange("speed signs", hideRoadsideSpeed, roadsideInstances));
            }
            if (paintChanged)
            {
                m_InitialPaintInstances = hidePaint ? paintInstances : 0;
                summaries.Add(DescribeVisibilityChange("painted speeds", hidePaint, paintInstances));
            }
            if (arrowsChanged)
            {
                m_InitialArrowInstances = hideArrows ? arrowInstances : 0;
                summaries.Add(DescribeVisibilityChange("painted arrows", hideArrows, arrowInstances));
            }
            InitialAffectedCount = m_InitialStreetInstances + m_InitialRoadsideInstances + m_InitialPaintInstances + m_InitialArrowInstances;
            if (summaries.Count > 0)
            {
                LogUtils.Info("[ASL] Roadside visibility: " + string.Join("; ", summaries) +
                    $". Initial affected total for enabled switches: {InitialAffectedCount:N0}." +
                    (PendingRefreshCount > 0 ? " Render refresh queued." : " No render refresh needed; idle."));
            }

#if DEBUG && ASL_MARKINGS_DIAGNOSTICS
            int paintPrefabs = 0;
            int streetPrefabs = 0;
            int roadsidePrefabs = 0;
            int arrowPrefabs = 0;
            foreach (byte category in changed.Values)
            {
                if (category == kPaint) paintPrefabs++;
                else if (category == kStreet) streetPrefabs++;
                else if (category == kRoadsideSpeed) roadsidePrefabs++;
                else if (category == kArrow) arrowPrefabs++;
            }

            LogUtils.Info(string.Format(CultureInfo.InvariantCulture,
                "[ASL] Markings one-shot: hidePaint={0} hideStreetNames={1} " +
                "paintPrefabs={2} streetPrefabs={3} paintMeshes={4} streetMeshes={5} " +
                "scanned={6} paintInstances={7} streetInstances={8} redraw={9} " +
                "syncMs={10:F2} prefabMs={11:F2} gatherMs={12:F2} markMs={13:F2} totalMs={14:F2} hideRoadsideSpeed={15} roadsidePrefabs={16} roadsideMeshes={17} roadsideInstances={18} hideArrows={19} arrowPrefabs={20} arrowMeshes={21} arrowInstances={22}; refresh queued",
                hidePaint, hideNames, paintPrefabs, streetPrefabs, paintMeshes, streetMeshes,
                scanned, paintInstances, streetInstances, redrawCount, ElapsedMs(start, synced),
                ElapsedMs(synced, prefabsDone), gatherMs, markMs, ElapsedMs(start, Stopwatch.GetTimestamp()),
                hideRoadsideSpeed, roadsidePrefabs, roadsideMeshes, roadsideInstances, hideArrows, arrowPrefabs, arrowMeshes, arrowInstances));
#endif
        }

        private static string DescribeVisibilityChange(string category, bool hide, int instances)
        {
            return hide
                ? $"Hide {category} ({instances:N0} initial matching instances)"
                : $"Restore {category} ({instances:N0} matching instances)";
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
            using NativeArray<Entity> entities = m_SignPrefabs.ToEntityArray(Allocator.Temp);
            using NativeArray<TrafficSignData> signs = m_SignPrefabs.ToComponentDataArray<TrafficSignData>(Allocator.Temp);
            for (int i = 0; i < entities.Length; i++)
            {
                Entity entity = entities[i];
                uint mask = signs[i].m_TypeMask;
                byte category = 0;
                if (names && mask == streetMask)
                {
                    category = kStreet;
                }
                else if (paintGroupFound && mask == paintMask)
                {
                    if (paintCandidates.Contains(entity))
                    {
                        if (paint) category = kPaint;
                    }
                    else if (roadsideSpeed && IsNonDecalStaticPrefab(entity))
                    {
                        category = kRoadsideSpeed;
                    }
                }
                if (category == 0) continue;
                int count = HidePrefab(entity, category, changed);
                if (category == kPaint) paintMeshes += count;
                else if (category == kStreet) streetMeshes += count;
                else roadsideMeshes += count;
            }
        }

        // Only dedicated static arrow decals. Never alter a physical sign or a
        // prefab classified by another visibility switch. The flags are on the
        // prefab's SubMesh buffer, not on the shared MeshData entity.
        private void HideArrowPrefabs(Dictionary<Entity, byte> changed, ref int arrowMeshes)
        {
            uint speedMask = TrafficSignData.GetTypeMask(TrafficSignType.SpeedLimit);
            uint streetMask = TrafficSignData.GetTypeMask(TrafficSignType.Street);
#if DEBUG && ASL_MARKINGS_DIAGNOSTICS
            int arrowPrefabs = 0;
#endif
            using NativeArray<Entity> entities = m_ArrowPrefabs.ToEntityArray(Allocator.Temp);
            foreach (Entity entity in entities)
            {
                if (!m_Prefabs.TryGetPrefab(entity, out StaticObjectPrefab prefab) || prefab == null)
                {
                    continue;
                }

                if (EntityManager.HasComponent<TrafficSignData>(entity))
                {
                    uint mask = EntityManager.GetComponentData<TrafficSignData>(entity).m_TypeMask;
                    if ((mask & (speedMask | streetMask)) != 0) continue;
                }

                DynamicBuffer<Game.Prefabs.SubMesh> meshes = EntityManager.GetBuffer<Game.Prefabs.SubMesh>(entity, true);
                bool pureDecal = meshes.Length > 0;
                for (int i = 0; i < meshes.Length && pureDecal; i++)
                {
                    Entity mesh = meshes[i].m_SubMesh;
                    pureDecal = EntityManager.HasComponent<MeshData>(mesh) &&
                        (EntityManager.GetComponentData<MeshData>(mesh).m_State & MeshFlags.Decal) != 0;
                }

                if (!pureDecal) continue;

                int count = HidePrefab(entity, kArrow, changed);
                if (count > 0)
                {
#if DEBUG && ASL_MARKINGS_DIAGNOSTICS
                    arrowPrefabs++;
#endif
                    arrowMeshes += count;
                }
            }

#if DEBUG && ASL_MARKINGS_DIAGNOSTICS
            // One line on the toggle, never per frame.
            LogUtils.Info("[ASL] Painted arrows: hidden prefabs=" + arrowPrefabs + " meshes=" + arrowMeshes);
#endif
        }

        private int HidePrefab(Entity entity, byte category, Dictionary<Entity, byte> changed)
        {
            if (m_Owned.ContainsKey(entity)) return 0;
            DynamicBuffer<Game.Prefabs.SubMesh> meshes = EntityManager.GetBuffer<Game.Prefabs.SubMesh>(entity);
            List<MeshChange> original = new List<MeshChange>(meshes.Length);
            for (int j = 0; j < meshes.Length; j++)
            {
                Game.Prefabs.SubMesh mesh = meshes[j];
                SubMeshFlags added = kHideFlags & ~mesh.m_Flags;
                if (added != 0) original.Add(new MeshChange(j, mesh.m_SubMesh, added));
            }
            if (original.Count == 0) return 0;

            // Record ownership before writing so rollback can restore only our bits.
            m_Owned.Add(entity, new HiddenPrefab(category, original));
            foreach (MeshChange entry in original)
            {
                Game.Prefabs.SubMesh mesh = meshes[entry.Index];
                mesh.m_Flags |= entry.Added;
                meshes[entry.Index] = mesh;
            }
            changed[entity] = category;
            return original.Count;
        }

        // Only concrete static objects with real, non-decal meshes.
        private bool IsNonDecalStaticPrefab(Entity entity)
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

        private void RestoreUnwanted(bool hidePaint, bool hideNames, bool hideRoadsideSpeed, bool hideArrows, Dictionary<Entity, byte> changed,
            ref int paintMeshes, ref int streetMeshes, ref int roadsideMeshes, ref int arrowMeshes)
        {
            List<Entity> restored = new List<Entity>();
            foreach (KeyValuePair<Entity, HiddenPrefab> pair in m_Owned)
            {
                byte category = pair.Value.Category;
                if (category == kPaint ? hidePaint : category == kStreet ? hideNames : category == kRoadsideSpeed ? hideRoadsideSpeed : hideArrows)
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
                else if (category == kRoadsideSpeed) roadsideMeshes += count;
                else if (category == kArrow) arrowMeshes += count;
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
            Dependency.Complete();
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
            m_HideArrows = false;
            m_InitialPaintInstances = m_InitialStreetInstances = m_InitialRoadsideInstances = m_InitialArrowInstances = 0;
            InitialAffectedCount = 0;
        }

        private void RefreshInstances(Dictionary<Entity, byte> changed, out int scanned,
            out int paintInstances, out int streetInstances, out int roadsideInstances, out int arrowInstances, out int redrawCount, out double gatherMs, out double markMs)
        {
            scanned = paintInstances = streetInstances = roadsideInstances = arrowInstances = redrawCount = 0;
            gatherMs = markMs = 0;
            if (changed.Count == 0)
            {
                return;
            }

#if DEBUG && ASL_MARKINGS_DIAGNOSTICS
            long start = Stopwatch.GetTimestamp();
            scanned = m_Instances.CalculateEntityCount();
#endif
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
                TempType = GetComponentTypeHandle<Game.Tools.Temp>(true),
                Targets = targets,
                Matches = matches.AsParallelWriter()
            }.ScheduleParallel(m_Instances, Dependency);
            Dependency.Complete();

            using NativeList<Entity> redraw = new NativeList<Entity>(Allocator.Temp);
            while (matches.TryDequeue(out RefreshMatch match))
            {
                // Temporary previews still need their batches refreshed, but are not city objects.
                if (match.Countable != 0)
                {
                    if (match.Category == kPaint) paintInstances++;
                    else if (match.Category == kStreet) streetInstances++;
                    else if (match.Category == kRoadsideSpeed) roadsideInstances++;
                    else if (match.Category == kArrow) arrowInstances++;
                }
                if (match.NeedsRedraw != 0)
                {
                    redraw.Add(match.Entity);
                }
            }

#if DEBUG && ASL_MARKINGS_DIAGNOSTICS
            long gathered = Stopwatch.GetTimestamp();
#endif
            redrawCount = redraw.Length;
            if (redrawCount > 0)
            {
                // One structural batch, before vanilla PreCullingSystem. Never mark
                // road owners Updated; only these render instances need new batches.
                for (int i = 0; i < redraw.Length; i++) m_PendingRefresh.Add(redraw[i]);
            }

#if DEBUG && ASL_MARKINGS_DIAGNOSTICS
            gatherMs = ElapsedMs(start, gathered);
            markMs = ElapsedMs(gathered, Stopwatch.GetTimestamp());
#endif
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
                LogUtils.Info("[ASL] Roadside visibility refresh complete; idle.");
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
            public byte Countable;
        }

        [BurstCompile]
        private struct GatherRefreshJob : IJobChunk
        {
            [ReadOnly] public EntityTypeHandle Entities;
            [ReadOnly] public ComponentTypeHandle<PrefabRef> Prefabs;
            [ReadOnly] public ComponentTypeHandle<BatchesUpdated> BatchesUpdatedType;
            [ReadOnly] public ComponentTypeHandle<Game.Tools.Temp> TempType;
            [ReadOnly] public NativeParallelHashMap<Entity, byte> Targets;
            public NativeQueue<RefreshMatch>.ParallelWriter Matches;

            public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
            {
                NativeArray<Entity> entities = chunk.GetNativeArray(Entities);
                NativeArray<PrefabRef> prefabs = chunk.GetNativeArray(ref Prefabs);
                byte needsRedraw = chunk.Has(ref BatchesUpdatedType) ? (byte)0 : (byte)1;
                byte countable = chunk.Has(ref TempType) ? (byte)0 : (byte)1;
                for (int i = 0; i < chunk.Count; i++)
                {
                    if (Targets.TryGetValue(prefabs[i].m_Prefab, out byte category))
                    {
                        Matches.Enqueue(new RefreshMatch { Entity = entities[i], Category = category, NeedsRedraw = needsRedraw, Countable = countable });
                    }
                }
            }
        }
    }
}
