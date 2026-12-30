// <copyright file="HydrantVisibilityFilterSystem.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// Purpose: Research prototype (Debug only). Hides road-generated fire hydrants by clearing
// NearCamera on the culling system's transient change list before BatchInstanceSystem reads it.
// Nothing is saved; no prefab, object or simulation data is changed.

#if DEBUG
using Game;
using Game.Common;
using Game.Prefabs;
using Game.Rendering;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Entities;
using Unity.Jobs;
using Unity.Jobs.LowLevel.Unsafe;
using UnityEngine.Scripting;

namespace RoadRailSpeeds.Systems
{
    internal enum HydrantKind
    {
        NotHydrant,
        Road,
        NotSecondary,
        Building,
        OtherOwner,
    }

    /// <summary>
    /// Ownership test shared by the filter job and the Debug inspection.
    /// </summary>
    internal struct HydrantClassifier
    {
        private const int kMaxOwnerDepth = 8;

        public Entity m_EuPrefab;
        public Entity m_NaPrefab;

        [ReadOnly] public ComponentLookup<PrefabRef> m_PrefabRef;
        [ReadOnly] public ComponentLookup<Game.Objects.Secondary> m_Secondary;
        [ReadOnly] public ComponentLookup<Owner> m_Owner;
        [ReadOnly] public ComponentLookup<Game.Net.Edge> m_Edge;
        [ReadOnly] public ComponentLookup<Game.Net.Road> m_Road;
        [ReadOnly] public ComponentLookup<Game.Buildings.Building> m_Building;
        [ReadOnly] public BufferLookup<Game.Net.ConnectedEdge> m_ConnectedEdges;

        public bool IsHydrantPrefab(Entity prefab)
        {
            return prefab != Entity.Null && (prefab == m_EuPrefab || prefab == m_NaPrefab);
        }

        public HydrantKind Classify(Entity entity)
        {
            if (!m_PrefabRef.TryGetComponent(entity, out PrefabRef prefabRef) || !IsHydrantPrefab(prefabRef.m_Prefab))
            {
                return HydrantKind.NotHydrant;
            }

            if (!m_Secondary.HasComponent(entity) || !m_Owner.TryGetComponent(entity, out Owner owner))
            {
                // Hand-placed hydrants end up here.
                return HydrantKind.NotSecondary;
            }

            Entity direct = owner.m_Owner;
            if (IsBuildingOwned(direct))
            {
                return HydrantKind.Building;
            }

            if (m_Edge.HasComponent(direct))
            {
                return m_Road.HasComponent(direct) ? HydrantKind.Road : HydrantKind.OtherOwner;
            }

            // Junction, dead end or segment joint: require a connected public road segment.
            if (m_ConnectedEdges.TryGetBuffer(direct, out DynamicBuffer<Game.Net.ConnectedEdge> edges))
            {
                for (int i = 0; i < edges.Length; i++)
                {
                    Entity edge = edges[i].m_Edge;
                    if (m_Road.HasComponent(edge) && !IsBuildingOwned(edge))
                    {
                        return HydrantKind.Road;
                    }
                }
            }

            return HydrantKind.OtherOwner;
        }

        // True when the entity or anything above it is a building. An owner chain deeper
        // than the limit is also treated as building-owned, so the hydrant stays visible.
        private bool IsBuildingOwned(Entity entity)
        {
            for (int depth = 0; depth < kMaxOwnerDepth; depth++)
            {
                if (m_Building.HasComponent(entity))
                {
                    return true;
                }

                if (!m_Owner.TryGetComponent(entity, out Owner owner))
                {
                    return false;
                }

                entity = owner.m_Owner;
            }

            return true;
        }
    }

    /// <summary>
    /// Counter slots written by the filter job (Debug instrumentation only).
    /// </summary>
    internal static class HydrantFilterStats
    {
        public const int kEntries = 0;
        public const int kFiltered = 1;
        public const int kFilteredNew = 2;
        public const int kKept = 3;
        public const int kCount = 4;

        // One cache line of ints per worker thread.
        public const int kStride = 16;
    }

    [Preserve]
    public partial class HydrantVisibilityFilterSystem : GameSystemBase
    {
        private const int kBatchSize = 64;

        private PreCullingSystem m_PreCulling = null!;
        private NativeArray<int> m_ThreadStats;
        private JobHandle m_FilterHandle;

        internal Entity EuPrefab { get; set; }

        internal Entity NaPrefab { get; set; }

        internal int ScheduledFrames { get; private set; }

        [Preserve]
        protected override void OnCreate()
        {
            base.OnCreate();
            m_PreCulling = World.GetOrCreateSystemManaged<PreCullingSystem>();
            m_ThreadStats = new NativeArray<int>(
                JobsUtility.MaxJobThreadCount * HydrantFilterStats.kStride, Allocator.Persistent);
            Enabled = false;
        }

        [Preserve]
        protected override void OnDestroy()
        {
            m_FilterHandle.Complete();
            m_ThreadStats.Dispose();
            base.OnDestroy();
        }

        [Preserve]
        protected override void OnUpdate()
        {
            NativeList<PreCullingData> updated =
                m_PreCulling.GetUpdatedData(false, out JobHandle cullingDependencies);

            FilterJob job = new FilterJob
            {
                m_Classifier = CreateClassifier(),
                m_Created = SystemAPI.GetComponentLookup<Created>(true),
                m_Data = updated,
                m_ThreadStats = m_ThreadStats,
            };

            JobHandle dependencies = JobHandle.CombineDependencies(Dependency, cullingDependencies, m_FilterHandle);
            m_FilterHandle = job.Schedule(updated, kBatchSize, dependencies);
            m_PreCulling.AddCullingDataWriter(m_FilterHandle);
            Dependency = m_FilterHandle;
            ScheduledFrames++;
        }

        internal HydrantClassifier CreateClassifier()
        {
            return new HydrantClassifier
            {
                m_EuPrefab = EuPrefab,
                m_NaPrefab = NaPrefab,
                m_PrefabRef = SystemAPI.GetComponentLookup<PrefabRef>(true),
                m_Secondary = SystemAPI.GetComponentLookup<Game.Objects.Secondary>(true),
                m_Owner = SystemAPI.GetComponentLookup<Owner>(true),
                m_Edge = SystemAPI.GetComponentLookup<Game.Net.Edge>(true),
                m_Road = SystemAPI.GetComponentLookup<Game.Net.Road>(true),
                m_Building = SystemAPI.GetComponentLookup<Game.Buildings.Building>(true),
                m_ConnectedEdges = SystemAPI.GetBufferLookup<Game.Net.ConnectedEdge>(true),
            };
        }

        // Debug instrumentation: adds up finished counters without ever waiting for a job.
        // Returns false while a filter job is still running; counts then carry over.
        internal bool TryHarvestStats(long[] totals)
        {
            if (!m_FilterHandle.IsCompleted)
            {
                return false;
            }

            m_FilterHandle.Complete(); // Already finished, so this does not stall.
            for (int offset = 0; offset < m_ThreadStats.Length; offset += HydrantFilterStats.kStride)
            {
                for (int slot = 0; slot < HydrantFilterStats.kCount; slot++)
                {
                    totals[slot] += m_ThreadStats[offset + slot];
                    m_ThreadStats[offset + slot] = 0;
                }
            }

            return true;
        }

        internal void ResetStats()
        {
            m_FilterHandle.Complete();
            for (int i = 0; i < m_ThreadStats.Length; i++)
            {
                m_ThreadStats[i] = 0;
            }

            ScheduledFrames = 0;
        }

        [BurstCompile]
        private struct FilterJob : IJobParallelForDefer
        {
            public HydrantClassifier m_Classifier;

            [ReadOnly] public ComponentLookup<Created> m_Created;

            // Each index only reads and writes its own element.
            [NativeDisableParallelForRestriction] public NativeList<PreCullingData> m_Data;

            [NativeDisableParallelForRestriction] public NativeArray<int> m_ThreadStats;

#pragma warning disable CS0649 // Assigned by the job system.
            [NativeSetThreadIndex] private int m_ThreadIndex;
#pragma warning restore CS0649

            public void Execute(int index)
            {
                Count(HydrantFilterStats.kEntries);

                PreCullingData item = m_Data[index];
                if ((item.m_Flags & PreCullingFlags.NearCamera) == 0)
                {
                    return;
                }

                HydrantKind kind = m_Classifier.Classify(item.m_Entity);
                if (kind == HydrantKind.NotHydrant)
                {
                    return;
                }

                if (kind != HydrantKind.Road)
                {
                    Count(HydrantFilterStats.kKept);
                    return;
                }

                item.m_Flags &= ~PreCullingFlags.NearCamera;
                m_Data[index] = item;

                Count(HydrantFilterStats.kFiltered);
                if (m_Created.HasComponent(item.m_Entity))
                {
                    Count(HydrantFilterStats.kFilteredNew);
                }
            }

            private void Count(int slot)
            {
                int offset = (m_ThreadIndex * HydrantFilterStats.kStride) + slot;
                m_ThreadStats[offset] = m_ThreadStats[offset] + 1;
            }
        }
    }
}
#endif
