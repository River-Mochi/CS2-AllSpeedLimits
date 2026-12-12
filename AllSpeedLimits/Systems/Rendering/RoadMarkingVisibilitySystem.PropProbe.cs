// <copyright file="RoadMarkingVisibilitySystem.PropProbe.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// </copyright>

using System.Collections.Generic;
using System.Diagnostics;
using CS2Shared.RiverMochi;
using Game.Common;
using Game.Prefabs;
using Game.Rendering;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;

namespace RoadRailSpeeds.Systems
{
    public partial class RoadMarkingVisibilitySystem
    {
        // Research only. CullingInfo is IEmptySerializable in the game; its mask
        // is reconstructed on load. Do not edit the prefab, road, owner or transform.
        // Vanilla may also reconstruct this mask on Updated: deliberately do not
        // enforce it every frame. This test determines whether that is a blocker.
        private EntityQuery m_RoadPropCandidates;
        private readonly Dictionary<Entity, PropMaskState> m_PropMasks = new Dictionary<Entity, PropMaskState>();
        private readonly List<PropMaskRequest> m_PropMaskQueue = new List<PropMaskRequest>();
        private int m_PropMaskIndex;
        private const int kPropMasksPerFrame = 128;
        private int PendingPropMasks => m_PropMaskQueue.Count - m_PropMaskIndex;
        private int m_PropMaskApplied;
        private int m_PropMaskRestored;
        private int m_PropMaskSkipped;

        private struct PropMaskState
        {
            internal Entity Prefab;
            internal BoundsMask Original;
            internal byte Category;
        }

        private struct PropMaskRequest
        {
            internal Entity Entity;
            internal Entity Prefab;
            internal byte Category;
            internal bool Hide;
        }

        private void CreatePropMaskQuery()
        {
            m_RoadPropCandidates = GetEntityQuery(
                ComponentType.ReadOnly<Game.Objects.Secondary>(),
                ComponentType.ReadOnly<Owner>(), ComponentType.ReadOnly<PrefabRef>(),
                ComponentType.ReadOnly<CullingInfo>(), ComponentType.ReadOnly<MeshBatch>(),
                ComponentType.Exclude<Game.Tools.Temp>(), ComponentType.Exclude<Deleted>());
        }

        private bool IsRoadProp(Entity entity, Entity prefab)
        {
            if (!EntityManager.Exists(entity) || EntityManager.HasComponent<Deleted>(entity) ||
                EntityManager.HasComponent<Game.Tools.Temp>(entity) ||
                !EntityManager.HasComponent<Game.Objects.Secondary>(entity) ||
                !EntityManager.HasComponent<Owner>(entity) ||
                !EntityManager.HasComponent<PrefabRef>(entity) ||
                EntityManager.GetComponentData<PrefabRef>(entity).m_Prefab != prefab)
                return false;
            Entity owner = EntityManager.GetComponentData<Owner>(entity).m_Owner;
            return EntityManager.Exists(owner) && EntityManager.HasComponent<Game.Net.Road>(owner) &&
                !EntityManager.HasComponent<Deleted>(owner) && !EntityManager.HasComponent<Game.Tools.Temp>(owner);
        }

        private void QueuePropMaskChanges(bool hydrants, bool boxes)
        {
            // Rebuild only on a user toggle/load. Cancels stale queued requests
            // on rapid toggles; already applied masks are restored as necessary.
            m_PropMaskQueue.Clear();
            m_PropMaskIndex = 0;
            m_PropMaskApplied = m_PropMaskRestored = m_PropMaskSkipped = 0;
            foreach (KeyValuePair<Entity, PropMaskState> pair in m_PropMasks)
            {
                if (pair.Value.Category == kHydrant ? !hydrants : !boxes)
                    m_PropMaskQueue.Add(new PropMaskRequest
                    {
                        Entity = pair.Key, Prefab = pair.Value.Prefab, Category = pair.Value.Category, Hide = false
                    });
            }

            if (!hydrants && !boxes) return;
            using NativeParallelHashMap<Entity, byte> targets = new NativeParallelHashMap<Entity, byte>(4, Allocator.TempJob);
            string[] names = { "EU_FireHydrant01", "NA_FireHydrant01", "ElectricalBox01", "ElectricalBox02" };
            for (int i = 0; i < names.Length; i++)
            {
                byte category = i < 2 ? kHydrant : kElectricalBox;
                if (category == kHydrant ? !hydrants : !boxes) continue;
                if (m_Prefabs.TryGetPrefab(new PrefabID(nameof(StaticObjectPrefab), names[i]), out PrefabBase prefab) &&
                    m_Prefabs.TryGetEntity(prefab, out Entity entity))
                    targets.TryAdd(entity, category);
            }

            // Reuse the existing Burst gather. Only matching prop instances reach
            // the main thread for the owner check, not the entire city.
            using NativeQueue<RefreshMatch> matches = new NativeQueue<RefreshMatch>(Allocator.TempJob);
            Dependency = new GatherRefreshJob
            {
                Entities = GetEntityTypeHandle(),
                Prefabs = GetComponentTypeHandle<PrefabRef>(true),
                BatchesUpdatedType = GetComponentTypeHandle<BatchesUpdated>(true),
                Targets = targets,
                Matches = matches.AsParallelWriter()
            }.ScheduleParallel(m_RoadPropCandidates, Dependency);
            Dependency.Complete();

            while (matches.TryDequeue(out RefreshMatch match))
            {
                Entity prefab = EntityManager.GetComponentData<PrefabRef>(match.Entity).m_Prefab;
                if (!IsRoadProp(match.Entity, prefab)) continue;
                if (m_PropMasks.ContainsKey(match.Entity)) continue;
                m_PropMaskQueue.Add(new PropMaskRequest
                {
                    Entity = match.Entity, Prefab = prefab, Category = match.Category, Hide = true
                });
            }
            LogUtils.Info("[ASL prop mask probe] queued=" + PendingPropMasks +
                " hydrants=" + hydrants + " boxes=" + boxes);
        }

        private void DrainPropMasks(int limit)
        {
            if (PendingPropMasks == 0) return;
            long start = Stopwatch.GetTimestamp();
            int checkedCount = 0;
            while (PendingPropMasks > 0 && checkedCount++ < limit)
            {
                PropMaskRequest request = m_PropMaskQueue[m_PropMaskIndex++];
                if (request.Hide)
                {
                    if (IsRoadProp(request.Entity, request.Prefab) &&
                        EntityManager.HasComponent<CullingInfo>(request.Entity) &&
                        !EntityManager.HasComponent<Updated>(request.Entity))
                    {
                        CullingInfo info = EntityManager.GetComponentData<CullingInfo>(request.Entity);
                        if (info.m_Mask != 0)
                        {
                            m_PropMasks[request.Entity] = new PropMaskState
                            {
                                Prefab = request.Prefab, Original = info.m_Mask, Category = request.Category
                            };
                            info.m_Mask = 0;
                            EntityManager.SetComponentData(request.Entity, info);
                            m_PendingRefresh.Add(request.Entity);
                            m_PropMaskApplied++;
                        }
                        else m_PropMaskSkipped++;
                    }
                    else m_PropMaskSkipped++;
                }
                else if (m_PropMasks.TryGetValue(request.Entity, out PropMaskState state))
                {
                    if (RestorePropMask(request.Entity, state))
                    {
                        m_PendingRefresh.Add(request.Entity);
                        m_PropMaskRestored++;
                    }
                    m_PropMasks.Remove(request.Entity);
                }
                if (limit != int.MaxValue && ElapsedMs(start, Stopwatch.GetTimestamp()) >= 1.0) break;
            }

            if (PendingPropMasks != 0) return;
            m_PropMaskQueue.Clear();
            m_PropMaskIndex = 0;
            int hydrants = 0;
            int boxes = 0;
            foreach (PropMaskState state in m_PropMasks.Values)
            {
                if (state.Category == kHydrant) hydrants++;
                else boxes++;
            }
            World.GetExistingSystemManaged<SegmentSpeedToolUISystem>()?.PublishMarkingCounts(
                null, null, null, m_HideHydrants ? hydrants : -1, m_HideElectricalBoxes ? boxes : -1);
            LogUtils.Info("[ASL prop mask probe] applied=" + m_PropMaskApplied + " restored=" +
                m_PropMaskRestored + " skipped=" + m_PropMaskSkipped + " trackedHydrants=" + hydrants +
                " trackedBoxes=" + boxes + "; no ongoing mask enforcement");
        }

        private bool RestorePropMask(Entity entity, PropMaskState state)
        {
            if (!EntityManager.Exists(entity) || EntityManager.HasComponent<Deleted>(entity) ||
                !EntityManager.HasComponent<PrefabRef>(entity) ||
                EntityManager.GetComponentData<PrefabRef>(entity).m_Prefab != state.Prefab ||
                !EntityManager.HasComponent<CullingInfo>(entity)) return false;
            CullingInfo info = EntityManager.GetComponentData<CullingInfo>(entity);
            // Vanilla or another mod may have already recalculated it.
            if (info.m_Mask != 0) return false;
            info.m_Mask = state.Original;
            EntityManager.SetComponentData(entity, info);
            return true;
        }

        private void RestorePropMasksBeforeLoad()
        {
            foreach (KeyValuePair<Entity, PropMaskState> pair in m_PropMasks)
                RestorePropMask(pair.Key, pair.Value);
            m_PropMasks.Clear();
            m_PropMaskQueue.Clear();
            m_PropMaskIndex = 0;
        }
    }
}
