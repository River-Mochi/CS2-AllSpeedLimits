// <copyright file="RoadsideHiddenSystem.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

using System;
using System.Collections.Generic;
using System.Diagnostics;
using Colossal.Serialization.Entities;
using CS2Shared.RiverMochi;
using Game;
using Game.Common;
using Game.Prefabs;
using Game.Rendering;
using Game.Serialization;
using Unity.Burst;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using UnityEngine.Scripting;

namespace RoadRailSpeeds.Systems
{
    // Runtime only: neither this marker nor native Hidden is serialized.
    public struct AslHiddenRoadside : IComponentData
    {
        public Entity Owner;
        public Entity Prefab;
        public byte Kind;
    }

    [Preserve]
    public partial class RoadsideHiddenSystem : GameSystemBase, IPreSerialize
    {
        private const byte kHydrant = 1;
        private const byte kBox = 2;
        private const byte kArrow = 4;
        private const int kPerFrame = 128;
        private PrefabSystem m_Prefabs = null!;
        private SaveGameSystem m_Save = null!;
        private EntityQuery m_Candidates;
        private EntityQuery m_ArrowPrefabs;
        private EntityQuery m_Owned;
        private EntityQuery m_ChangedOwned;
        private EntityQuery m_Revealed;
        private EntityQuery m_DeletedOwned;
        private readonly Dictionary<Entity, byte> m_Targets = new Dictionary<Entity, byte>();
        private readonly List<Entity> m_Pending = new List<Entity>();
        private int m_PendingIndex;
        private int PendingCount => m_Pending.Count - m_PendingIndex;
        private readonly HashSet<Entity> m_Queued = new HashSet<Entity>();
        private bool m_Loaded;
        private bool m_FullRefresh = true;
        private byte m_Applied;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_Prefabs = World.GetOrCreateSystemManaged<PrefabSystem>();
            m_Save = World.GetOrCreateSystemManaged<SaveGameSystem>();
            m_Candidates = SystemAPI.QueryBuilder()
                .WithAll<Owner, PrefabRef, CullingInfo, MeshBatch>()
                .WithNone<Deleted, Game.Tools.Temp, Game.Tools.Hidden, AslHiddenRoadside>()
                .Build();
            m_ArrowPrefabs = SystemAPI.QueryBuilder()
                .WithAll<LaneDirectionData, Game.Prefabs.SubMesh>()
                .WithNone<Deleted>()
                .Build();
            m_Owned = SystemAPI.QueryBuilder()
                .WithAll<AslHiddenRoadside>()
                .Build();
            m_ChangedOwned = SystemAPI.QueryBuilder()
                .WithAll<AslHiddenRoadside, Owner, PrefabRef>()
                .Build();
            m_ChangedOwned.SetChangedVersionFilter(new[] { ComponentType.ReadOnly<Owner>(), ComponentType.ReadOnly<PrefabRef>() });
            m_Revealed = SystemAPI.QueryBuilder()
                .WithAll<AslHiddenRoadside>()
                .WithNone<Game.Tools.Hidden>()
                .Build();
            m_DeletedOwned = SystemAPI.QueryBuilder()
                .WithAll<AslHiddenRoadside, Deleted>()
                .Build();
            Enabled = false;
        }

        protected override void OnGamePreload(Purpose purpose, GameMode mode)
        {
            base.OnGamePreload(purpose, mode);
            Restore();
            m_Loaded = false;
            Enabled = false;
        }

        protected override void OnGameLoadingComplete(Purpose purpose, GameMode mode)
        {
            base.OnGameLoadingComplete(purpose, mode);
            m_Loaded = mode == GameMode.Game;
            m_FullRefresh = true;
            RequestRefresh();
        }

        internal void RequestRefresh()
        {
            Enabled = m_Loaded && (Requested() != 0 || m_Applied != 0 || !m_Owned.IsEmptyIgnoreFilter);
        }

        private static byte Requested()
        {
            return (byte)((Mod.Settings?.HideFireHydrants == true ? kHydrant : 0) |
                (Mod.Settings?.HideElectricalBoxes == true ? kBox : 0) |
                (Mod.Settings?.HideLaneArrows == true ? kArrow : 0));
        }

        private bool Live(Entity entity)
        {
            return EntityManager.Exists(entity) && !EntityManager.HasComponent<Deleted>(entity) &&
                !EntityManager.HasComponent<Game.Tools.Temp>(entity);
        }

        private void AddTarget(string name, byte kind)
        {
            if (m_Prefabs.TryGetPrefab(new PrefabID(nameof(StaticObjectPrefab), name), out PrefabBase prefab) &&
                m_Prefabs.TryGetEntity(prefab, out Entity entity))
                m_Targets[entity] = kind;
        }

        private void BuildTargets(byte mask)
        {
            m_Targets.Clear();
            if ((mask & kHydrant) != 0) { AddTarget("EU_FireHydrant01", kHydrant); AddTarget("NA_FireHydrant01", kHydrant); }
            if ((mask & kBox) != 0) { AddTarget("ElectricalBox01", kBox); AddTarget("ElectricalBox02", kBox); }
            if ((mask & kArrow) == 0) return;
            using NativeArray<Entity> prefabs = m_ArrowPrefabs.ToEntityArray(Allocator.Temp);
            foreach (Entity prefab in prefabs)
            {
                DynamicBuffer<Game.Prefabs.SubMesh> meshes = EntityManager.GetBuffer<Game.Prefabs.SubMesh>(prefab, true);
                bool pureDecal = meshes.Length > 0;
                for (int i = 0; i < meshes.Length && pureDecal; i++)
                {
                    Entity mesh = meshes[i].m_SubMesh;
                    pureDecal = EntityManager.HasComponent<MeshData>(mesh) &&
                        (EntityManager.GetComponentData<MeshData>(mesh).m_State & MeshFlags.Decal) != 0;
                }
                if (pureDecal) m_Targets[prefab] = kArrow;
            }
        }

        private bool TryTarget(Entity entity, out AslHiddenRoadside state)
        {
            state = default;
            if (!Live(entity) || !EntityManager.HasComponent<Owner>(entity) ||
                !EntityManager.HasComponent<PrefabRef>(entity)) return false;
            Entity prefab = EntityManager.GetComponentData<PrefabRef>(entity).m_Prefab;
            if (!m_Targets.TryGetValue(prefab, out byte kind)) return false;
            Entity owner = EntityManager.GetComponentData<Owner>(entity).m_Owner;
            if (!Live(owner) || EntityManager.HasComponent<Game.Tools.Hidden>(owner)) return false;
            bool road = EntityManager.HasComponent<Game.Net.Road>(owner);
            if (kind == kArrow)
            {
                if (!road && EntityManager.HasComponent<Game.Net.Node>(owner) &&
                    EntityManager.HasBuffer<Game.Net.ConnectedEdge>(owner))
                {
                    foreach (Game.Net.ConnectedEdge edge in EntityManager.GetBuffer<Game.Net.ConnectedEdge>(owner, true))
                        if (Live(edge.m_Edge) && EntityManager.HasComponent<Game.Net.Road>(edge.m_Edge)) { road = true; break; }
                }
            }
            else if (!EntityManager.HasComponent<Game.Objects.Secondary>(entity)) return false;
            if (!road) return false;
            state = new AslHiddenRoadside { Owner = owner, Prefab = prefab, Kind = kind };
            return true;
        }

        private void RefreshRender(Entity entity)
        {
            if (Live(entity) && !EntityManager.HasComponent<BatchesUpdated>(entity))
                EntityManager.AddComponent<BatchesUpdated>(entity);
        }

        private void Release(Entity entity)
        {
            if (!EntityManager.Exists(entity) || !EntityManager.HasComponent<AslHiddenRoadside>(entity)) return;
            bool parentHidden = EntityManager.HasComponent<Owner>(entity) &&
                EntityManager.HasComponent<Game.Tools.Hidden>(EntityManager.GetComponentData<Owner>(entity).m_Owner);
            if (!parentHidden && EntityManager.HasComponent<Game.Tools.Hidden>(entity))
                EntityManager.RemoveComponent<Game.Tools.Hidden>(entity);
            EntityManager.RemoveComponent<AslHiddenRoadside>(entity);
            RefreshRender(entity);
        }

        private void Reconcile(EntityQuery query)
        {
            if (query.IsEmpty) return;
            using NativeArray<Entity> entities = query.ToEntityArray(Allocator.Temp);
            foreach (Entity entity in entities)
            {
                if (!TryTarget(entity, out AslHiddenRoadside state)) { Release(entity); continue; }
                AslHiddenRoadside previous = EntityManager.GetComponentData<AslHiddenRoadside>(entity);
                if (previous.Owner != state.Owner || previous.Prefab != state.Prefab || previous.Kind != state.Kind)
                {
                    Release(entity);
                    Enqueue(entity);
                }
                else if (!EntityManager.HasComponent<Game.Tools.Hidden>(entity))
                {
                    EntityManager.AddComponent<Game.Tools.Hidden>(entity);
                    RefreshRender(entity);
                }
            }
        }

        private void Gather(EntityQuery query)
        {
            if (m_Targets.Count == 0 || query.IsEmpty) return;
            using NativeParallelHashMap<Entity, byte> targets = new NativeParallelHashMap<Entity, byte>(m_Targets.Count, Allocator.TempJob);
            foreach (KeyValuePair<Entity, byte> entry in m_Targets) targets.TryAdd(entry.Key, entry.Value);
            using NativeQueue<Entity> matches = new NativeQueue<Entity>(Allocator.TempJob);
            Dependency = new GatherJob
            {
                Entities = GetEntityTypeHandle(), Prefabs = GetComponentTypeHandle<PrefabRef>(true),
                Targets = targets, Matches = matches.AsParallelWriter()
            }.ScheduleParallel(query, Dependency);
            Dependency.Complete();
            while (matches.TryDequeue(out Entity entity)) Enqueue(entity);
        }

        private void Enqueue(Entity entity)
        {
            if (m_Queued.Add(entity)) m_Pending.Add(entity);
        }

        protected override void OnUpdate()
        {
            if (!m_Loaded || m_Save.Enabled) return;
            try
            {
                byte mask = Requested();
                if (m_FullRefresh || mask != m_Applied)
                {
                    m_Pending.Clear();
                    m_PendingIndex = 0;
                    m_Queued.Clear();
                    BuildTargets(mask);
                    Reconcile(m_Owned);
                    m_Candidates.ResetFilter();
                    Gather(m_Candidates);
                    m_Candidates.SetOrderVersionFilter();
                    m_FullRefresh = false;
                    m_Applied = mask;
                    LogUtils.Info("[ASL] Roadside Hidden: mask=" + mask + " queued=" + PendingCount);
                }
                else if (mask != 0)
                {
                    Reconcile(m_DeletedOwned);
                    Reconcile(m_ChangedOwned);
                    Reconcile(m_Revealed);
                    // Native structural changes (new/rebuilt props or revealed objects).
                    Gather(m_Candidates);
                    // A prefab/owner change can also occur without moving archetypes.
                    m_Candidates.ResetFilter();
                    m_Candidates.SetChangedVersionFilter(new[] { ComponentType.ReadOnly<PrefabRef>(), ComponentType.ReadOnly<Owner>() });
                    Gather(m_Candidates);
                    m_Candidates.ResetFilter();
                    m_Candidates.SetOrderVersionFilter();
                }
                long start = Stopwatch.GetTimestamp();
                int count = 0;
                int hidden = 0;
                while (PendingCount > 0 && count++ < kPerFrame)
                {
                    Entity entity = m_Pending[m_PendingIndex++];
                    m_Queued.Remove(entity);
                    if (TryTarget(entity, out AslHiddenRoadside state) &&
                        !EntityManager.HasComponent<Game.Tools.Hidden>(entity) &&
                        !EntityManager.HasComponent<AslHiddenRoadside>(entity))
                    {
                        EntityManager.AddComponentData(entity, state);
                        EntityManager.AddComponent<Game.Tools.Hidden>(entity);
                        RefreshRender(entity);
                        hidden++;
                    }
                    if ((Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency >= 1.0) break;
                }
                if (PendingCount == 0)
                {
                    m_Pending.Clear();
                    m_PendingIndex = 0;
                    if (hidden > 0)
                        LogUtils.Info("[ASL] Roadside Hidden: batch complete; owned=" + m_Owned.CalculateEntityCount());
                    if (mask == 0) Enabled = false;
                }
                else if (m_PendingIndex >= 1024 && m_PendingIndex >= PendingCount)
                {
                    // Compact occasionally if new candidates arrive before the queue drains.
                    m_Pending.RemoveRange(0, m_PendingIndex);
                    m_PendingIndex = 0;
                }
            }
            catch (Exception exception)
            {
                LogUtils.Error("[ASL] Roadside Hidden failed; restoring owned props.", exception);
                Restore();
                Enabled = false;
            }
        }

        public void PreSerialize(Context context)
        {
            Restore();
            // SaveGameSystem.Enabled prevents reapplication during native writing.
            // A fresh gather runs after saving if any switch is still on.
            RequestRefresh();
        }

        internal void Restore()
        {
            Dependency.Complete();
            using NativeArray<Entity> owned = m_Owned.ToEntityArray(Allocator.Temp);
            foreach (Entity entity in owned) Release(entity);
            m_Pending.Clear();
            m_PendingIndex = 0;
            m_Queued.Clear();
            m_Targets.Clear();
            m_Applied = 0;
            m_FullRefresh = true;
        }

        [BurstCompile]
        private struct GatherJob : IJobChunk
        {
            [ReadOnly] public EntityTypeHandle Entities;
            [ReadOnly] public ComponentTypeHandle<PrefabRef> Prefabs;
            [ReadOnly] public NativeParallelHashMap<Entity, byte> Targets;
            public NativeQueue<Entity>.ParallelWriter Matches;

            public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
            {
                NativeArray<Entity> entities = chunk.GetNativeArray(Entities);
                NativeArray<PrefabRef> prefabs = chunk.GetNativeArray(ref Prefabs);
                for (int i = 0; i < chunk.Count; i++)
                    if (Targets.ContainsKey(prefabs[i].m_Prefab)) Matches.Enqueue(entities[i]);
            }
        }
    }
}
