// <copyright file="ClearCustomSpeedsSystem.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// File: Systems/Citywide/ClearCustomSpeedsSystem.cs
// Purpose: Restores selected network types to their original speeds without freezing large cities.

using System.Collections.Generic;
using CS2Shared.RiverMochi;
using Game;
using Game.Net;
using RoadRailSpeeds.Components;
using RoadRailSpeeds.Data;
using Unity.Collections;
using Unity.Entities;
using UnityEngine.Scripting;
using Temp = Game.Tools.Temp;

namespace RoadRailSpeeds.Systems
{

    public partial class ClearCustomSpeedsSystem : GameSystemBase
    {
        public enum ClearScope
        {
            All,
            Roads,
            Rails,
            Waterways,
            Paths
        }

        // Tweak this if citywide reset feels too slow or too bursty on low-end pc.
        private const int kClearCustomSpeedsBatchSize = 96;

        private bool m_ClearRequested;
        private bool m_ClearInProgress;
        private int m_ClearIndex;
        private int m_ClearTotal;
        private int m_ClearedCount;
        private int m_ClearNoOriginalCount;
        private ClearScope m_ClearScope = ClearScope.All;
        private readonly List<Entity> m_PendingClearEntities = new();

        public bool IsClearInProgress => m_ClearInProgress;

        public int ClearTotal => m_ClearTotal;

        public int ClearedCount => m_ClearedCount;

        [Preserve]
        protected override void OnCreate()
        {
            base.OnCreate();

            // Keep enabled so the settings button can request work at any time.
            Enabled = true;
        }

        public void RequestClearAllCustomSpeeds()
        {
            RequestClearCustomSpeeds(ClearScope.All);
        }

        public void RequestClearCustomSpeeds(ClearScope scope)
        {
            if (m_ClearInProgress)
            {
                LogUtils.Info(() => $"{Mod.ModTag} Clear custom speeds already in progress.");
                return;
            }

            m_ClearScope = scope;
            m_ClearRequested = true;
            LogUtils.Info(() => $"{Mod.ModTag} Requested reset of custom speeds ({scope}).");
        }

        [Preserve]
        protected override void OnUpdate()
        {
            if (!m_ClearRequested && !m_ClearInProgress)
            {
                return;
            }

            try
            {
                if (m_ClearRequested)
                {
                    m_ClearRequested = false;
                    BeginClearCustomSpeeds();
                }

                ProcessClearBatch();
            }
            catch (System.Exception ex)
            {
                ResetClearState();
                LogUtils.Error(() => $"{Mod.ModTag} Failed to clear custom speeds: {ex.GetType().Name}: {ex.Message}", ex);
            }
        }

        private void BeginClearCustomSpeeds()
        {
            m_PendingClearEntities.Clear();

            // Collect the affected segments first, then reset them in small groups so a large city
            // does not pause when the player chooses a whole-city reset.
            foreach ((RefRO<CustomSpeed> _, Entity entity) in SystemAPI
                .Query<RefRO<CustomSpeed>>()
                .WithAll<Edge>()
                .WithEntityAccess())
            {
                if (MatchesScope(entity, m_ClearScope))
                {
                    m_PendingClearEntities.Add(entity);
                }
            }

            if (m_PendingClearEntities.Count == 0)
            {
                LogUtils.Info(() => $"{Mod.ModTag} No custom speeds to reset ({m_ClearScope}).");
                ResetClearState();
                return;
            }

            m_ClearIndex = 0;
            m_ClearTotal = m_PendingClearEntities.Count;
            m_ClearedCount = 0;
            m_ClearInProgress = true;

#if DEBUG
            LogUtils.Info(
                () => $"{Mod.ModTag} Clearing {m_ClearTotal} custom-speed segments in batches of {kClearCustomSpeedsBatchSize}. scope={m_ClearScope}");
#endif
        }

        private void ProcessClearBatch()
        {
            if (!m_ClearInProgress)
            {
                return;
            }

            int endIndex = System.Math.Min(
                m_PendingClearEntities.Count,
                m_ClearIndex + kClearCustomSpeedsBatchSize);

            // Reset this group, then remove its custom-speed markers in one step. Doing that once
            // per segment would repeatedly rebuild game data and cause visible stutter.
            using (NativeList<Entity> toRemove = new NativeList<Entity>(kClearCustomSpeedsBatchSize, Allocator.Temp))
            {
                for (; m_ClearIndex < endIndex; m_ClearIndex++)
                {
                    Entity entity = m_PendingClearEntities[m_ClearIndex];
                    if (!EntityManager.Exists(entity))
                    {
                        continue;
                    }

                    RestoreOriginalSpeedIfKnown(entity);
                    ClearCustomSpeedTracking(entity);
                    if (EntityManager.HasComponent<CustomSpeed>(entity))
                    {
                        toRemove.Add(entity);
                    }

                    m_ClearedCount++;
                }

                if (toRemove.Length > 0)
                {
                    EntityManager.RemoveComponent<CustomSpeed>(toRemove.AsArray());
                }
            }

            if (m_ClearIndex < m_PendingClearEntities.Count)
            {
                return;
            }

            PersistentSpeedLimitStorage.Save();

            int clearedCount = m_ClearedCount;
            int noOriginalCount = m_ClearNoOriginalCount;
            ClearScope scope = m_ClearScope;
            ResetClearState();

            LogUtils.Info(() => $"{Mod.ModTag} Reset custom speeds on {clearedCount:N0} segments ({scope}).");

            // Summarize instead of logging one WARN per segment (was flooding the log on big resets).
            if (noOriginalCount > 0)
            {
                LogUtils.Info(() => $"{Mod.ModTag} {noOriginalCount} segment(s) had no stored original speed; removed the custom speed and left the game default.");
            }
        }

        private void ResetClearState()
        {
            m_ClearRequested = false;
            m_ClearInProgress = false;
            m_ClearIndex = 0;
            m_ClearTotal = 0;
            m_ClearedCount = 0;
            m_ClearNoOriginalCount = 0;
            m_ClearScope = ClearScope.All;
            m_PendingClearEntities.Clear();
        }

        private void RestoreOriginalSpeedIfKnown(Entity entity)
        {
            float? originalSpeed = SpeedLimitDataManager.GetOriginalSpeed(entity.Index)
                ?? PersistentSpeedLimitStorage.GetDefaultSpeedLimit(entity.Index);

            if ((!originalSpeed.HasValue || originalSpeed.Value <= 0f) && EntityManager.HasComponent<Game.Prefabs.PrefabRef>(entity))
            {
                Game.Prefabs.PrefabSystem prefabs = World.GetOrCreateSystemManaged<Game.Prefabs.PrefabSystem>();
                if (prefabs.TryGetPrefab(EntityManager.GetComponentData<Game.Prefabs.PrefabRef>(entity), out Game.Prefabs.PrefabBase prefab))
                {
                    float vanilla = SpeedNetworkUtils.GetPrefabSpeedKmh(prefab);
                    if (vanilla > 0f)
                    {
                        originalSpeed = vanilla;
                    }
                }
            }

            // Whole-city Paths Reset clears individual overrides but must keep
            // the active global pathway scale for bike/mixed path lanes.
            bool activePath = SpeedNetworkUtils.TryGetActivePathSpeedGameUnits(
                EntityManager, GetBaseEntity(entity), out float activePathSpeed);
            float speedGameUnits;
            if (activePath)
            {
                speedGameUnits = activePathSpeed;
            }
            else if (originalSpeed.HasValue && originalSpeed.Value > 0f)
            {
                speedGameUnits = originalSpeed.Value / 1.8f;
            }
            else
            {
                // The original cannot be inferred for this entity.
                m_ClearNoOriginalCount++;
                return;
            }

            if (!EntityManager.HasBuffer<SubLane>(entity))
            {
                return;
            }

            DynamicBuffer<SubLane> subLanes = EntityManager.GetBuffer<SubLane>(entity);
            for (int i = 0; i < subLanes.Length; i++)
            {
                RestoreLaneSpeed(subLanes[i].m_SubLane, speedGameUnits);
            }
        }

        private void RestoreLaneSpeed(Entity laneEntity, float speedGameUnits)
        {
            if (EntityManager.HasComponent<CarLane>(laneEntity))
            {
                CarLane carLane = EntityManager.GetComponentData<CarLane>(laneEntity);
                // Restore both values or a later road refresh can put the custom speed back.
                carLane.m_DefaultSpeedLimit = speedGameUnits;
                carLane.m_SpeedLimit = speedGameUnits;
                EntityManager.SetComponentData(laneEntity, carLane);
                return;
            }

            if (EntityManager.HasComponent<TrackLane>(laneEntity))
            {
                TrackLane trackLane = EntityManager.GetComponentData<TrackLane>(laneEntity);
                trackLane.m_SpeedLimit = speedGameUnits;
                EntityManager.SetComponentData(laneEntity, trackLane);
            }
        }

        // Forget this segment in memory and in the recovery file. Its visible custom marker is
        // removed with the rest of the group to avoid a separate game-world rebuild per segment.
        private void ClearCustomSpeedTracking(Entity entity)
        {
            SpeedLimitDataManager.RemoveOriginalSpeed(entity.Index);
            SpeedLimitDataManager.RemoveCustomSpeedLimit(entity.Index);
            PersistentSpeedLimitStorage.RemoveSpeedLimit(entity.Index);
        }

        private bool MatchesScope(Entity entity, ClearScope scope)
        {
            if (scope == ClearScope.All)
            {
                return true;
            }

            Entity baseEntity = GetBaseEntity(entity);

            return scope switch
            {
                ClearScope.Roads => IsRoadOnly(baseEntity),
                ClearScope.Paths => SpeedNetworkUtils.GetKind(EntityManager, baseEntity) == SpeedNetworkKind.Path,
                ClearScope.Rails => IsRail(baseEntity),
                ClearScope.Waterways => IsWaterway(baseEntity),
                _ => true
            };
        }

        private Entity GetBaseEntity(Entity entity)
        {
            return EntityManager.HasComponent<Temp>(entity)
                ? EntityManager.GetComponentData<Temp>(entity).m_Original
                : entity;
        }

        private bool IsRoadOnly(Entity entity)
        {
            return SpeedNetworkUtils.GetKind(EntityManager, entity) == SpeedNetworkKind.Road &&
                !IsRail(entity) &&
                !IsWaterway(entity);
        }

        private bool IsRail(Entity entity)
        {
            if (EntityManager.HasComponent<TrainTrack>(entity) ||
                EntityManager.HasComponent<TramTrack>(entity) ||
                EntityManager.HasComponent<SubwayTrack>(entity))
            {
                return true;
            }

            if (!EntityManager.HasBuffer<SubLane>(entity))
            {
                return false;
            }

            DynamicBuffer<SubLane> subLanes = EntityManager.GetBuffer<SubLane>(entity);
            for (int i = 0; i < subLanes.Length; i++)
            {
                if (EntityManager.HasComponent<TrackLane>(subLanes[i].m_SubLane))
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsWaterway(Entity entity)
        {
            return EntityManager.HasComponent<Waterway>(entity);
        }
    }
}
