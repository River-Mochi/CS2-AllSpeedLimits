// <copyright file="RoadLampRefreshSystem.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// Purpose: Redraws road lamps next to a changed road. Vanilla does not re-list an unchanged
// lamp when a neighbouring road is upgraded, which can change whether a junction lamp is hidden.
// Runs only on frames where roads changed, and only while a lamp scope is selected.

using Game;
using Game.Common;
#if ASL_PERF_TEST
using System.Diagnostics;
#endif
using Unity.Collections;
using Unity.Entities;
using UnityEngine.Scripting;

namespace RoadRailSpeeds.Systems
{
    [Preserve]
    public partial class RoadLampRefreshSystem : GameSystemBase
    {
        private EntityQuery m_ChangedRoads;
#if ASL_PERF_TEST
        private int m_Runs;
        private int m_Roads;
        private int m_Lamps;
        private long m_Ticks;

        internal string DescribePerf()
        {
            return $"lampRefresh[runs={m_Runs} changedRoads={m_Roads} lamps={m_Lamps} " +
                $"mainThreadMs={m_Ticks * 1000.0 / Stopwatch.Frequency:F3}]";
        }

        internal void ClearPerf()
        {
            m_Runs = m_Roads = m_Lamps = 0;
            m_Ticks = 0;
        }
#endif

        [Preserve]
        protected override void OnCreate()
        {
            base.OnCreate();
            m_ChangedRoads = SystemAPI.QueryBuilder()
                .WithAll<Updated, Game.Objects.SubObject>()
                .WithAny<Game.Net.Edge, Game.Net.Node>()
                .WithNone<Deleted>()
                .Build();
            RequireForUpdate(m_ChangedRoads);
            Enabled = false;
        }

        [Preserve]
        protected override void OnUpdate()
        {
#if ASL_PERF_TEST
            long started = Stopwatch.GetTimestamp();
#endif
            using NativeArray<Entity> changed = m_ChangedRoads.ToEntityArray(Allocator.Temp);
            using NativeHashSet<Entity> lamps = new NativeHashSet<Entity>(64, Allocator.Temp);
            foreach (Entity entity in changed)
            {
                Collect(entity, lamps);
                if (EntityManager.HasComponent<Game.Net.Edge>(entity))
                {
                    Game.Net.Edge edge = EntityManager.GetComponentData<Game.Net.Edge>(entity);
                    Collect(edge.m_Start, lamps);
                    Collect(edge.m_End, lamps);
                }
            }

            if (!lamps.IsEmpty)
            {
                using NativeArray<Entity> batch = lamps.ToNativeArray(Allocator.Temp);
                EntityManager.AddComponent<BatchesUpdated>(batch);
            }

#if ASL_PERF_TEST
            m_Runs++;
            m_Roads += changed.Length; // segments and junction nodes
            m_Lamps += lamps.Count;
            m_Ticks += Stopwatch.GetTimestamp() - started;
#endif
        }

        private void Collect(Entity owner, NativeHashSet<Entity> lamps)
        {
            if (!EntityManager.HasBuffer<Game.Objects.SubObject>(owner))
            {
                return;
            }

            DynamicBuffer<Game.Objects.SubObject> objects =
                EntityManager.GetBuffer<Game.Objects.SubObject>(owner, true);
            for (int i = 0; i < objects.Length; i++)
            {
                Entity entity = objects[i].m_SubObject;
                if (EntityManager.HasComponent<Game.Objects.StreetLight>(entity) &&
                    EntityManager.HasComponent<Game.Objects.Secondary>(entity) &&
                    !EntityManager.HasComponent<BatchesUpdated>(entity) &&
                    !EntityManager.HasComponent<Deleted>(entity))
                {
                    lamps.Add(entity);
                }
            }
        }
    }
}
