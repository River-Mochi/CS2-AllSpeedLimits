// <copyright file="GlobalPathSpeedSystem.Diagnostics.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

namespace RoadRailSpeeds.Systems
{
    using System.Collections.Generic;
    using System.Globalization;
    using CS2Shared.RiverMochi;
    using Game.Net;
    using Game.Prefabs;
    using Unity.Entities;

    public partial class GlobalPathSpeedSystem
    {
        private const int kMaxPedestrianSamples = 12;
        private bool m_ReportPedestrianPaths;

        private void LogPedestrianSamples(Dictionary<Entity, Entity>? samples, string phase)
        {
            if (samples == null)
            {
                return;
            }

            if (samples.Count == 0 && phase == "before")
            {
                LogUtils.Info($"{Mod.ModTag} PedPath probe: no eligible placed pedestrian path with sublanes.");
            }

            foreach (KeyValuePair<Entity, Entity> sample in samples)
            {
                try
                {
                    LogPedestrianSample(sample.Key, sample.Value, phase);
                }
                catch (System.Exception exception)
                {
                    LogUtils.Warn($"{Mod.ModTag} PedPath probe {phase} edge={sample.Value}: {exception.Message}");
                }
            }
        }

        private void LogPedestrianSample(Entity prefab, Entity edge, string phase)
        {
            float prefabSpeed = EntityManager.GetComponentData<PathwayData>(prefab).m_SpeedLimit;
            float? compositionSpeed = null;
            if (EntityManager.HasComponent<Composition>(edge))
            {
                Entity composition = EntityManager.GetComponentData<Composition>(edge).m_Edge;
                if (EntityManager.HasComponent<PathwayComposition>(composition))
                {
                    compositionSpeed = EntityManager.GetComponentData<PathwayComposition>(composition).m_SpeedLimit;
                }
            }

            int pedestrianCount = 0;
            int carCount = 0;
            int trackCount = 0;
            Entity walkLane = Entity.Null;
            float? walkRoutingCap = null;
            Game.Net.CarLane? firstCar = null;
            Game.Net.TrackLane? firstTrack = null;
            DynamicBuffer<Game.Net.SubLane> lanes = EntityManager.GetBuffer<Game.Net.SubLane>(edge, true);
            for (int i = 0; i < lanes.Length; i++)
            {
                Entity lane = lanes[i].m_SubLane;
                if (EntityManager.HasComponent<Game.Net.PedestrianLane>(lane))
                {
                    pedestrianCount++;
                    if (!walkRoutingCap.HasValue)
                    {
                        walkRoutingCap = GetWalkRoutingCap(lane);
                        if (walkRoutingCap.HasValue)
                        {
                            walkLane = lane;
                        }
                    }
                }

                if (EntityManager.HasComponent<Game.Net.CarLane>(lane))
                {
                    carCount++;
                    firstCar ??= EntityManager.GetComponentData<Game.Net.CarLane>(lane);
                }

                if (EntityManager.HasComponent<Game.Net.TrackLane>(lane))
                {
                    trackCount++;
                    firstTrack ??= EntityManager.GetComponentData<Game.Net.TrackLane>(lane);
                }
            }

            LogUtils.Info($"{Mod.ModTag} PedPath probe {phase} requested={m_PendingPedestrianPercent}% " +
                $"prefab={m_PrefabSystem.GetPrefabName(prefab)} edge={edge} sublanes={lanes.Length} " +
                $"ped={pedestrianCount} car={carCount} track={trackCount} walkLane={walkLane} " +
                $"prefabKmh={FormatKmh(prefabSpeed)} compositionKmh={FormatKmh(compositionSpeed)} " +
                $"walkSpecKmh={FormatKmh(walkRoutingCap)} firstCarDefaultKmh={FormatKmh(firstCar?.m_DefaultSpeedLimit)} " +
                $"firstCarKmh={FormatKmh(firstCar?.m_SpeedLimit)} firstTrackKmh={FormatKmh(firstTrack?.m_SpeedLimit)}");
        }

        // Rebuild the walking specification with the same inputs as LanesModifiedSystem.
        // This samples the vanilla calculation, not the cached graph or a citizen's velocity.
        private float? GetWalkRoutingCap(Entity lane)
        {
            if (!EntityManager.HasComponent<Curve>(lane) || !EntityManager.HasComponent<PrefabRef>(lane))
            {
                return null;
            }

            Entity lanePrefab = EntityManager.GetComponentData<PrefabRef>(lane).m_Prefab;
            if (!EntityManager.HasComponent<NetLaneData>(lanePrefab))
            {
                return null;
            }

            Entity pathfindPrefab = EntityManager.GetComponentData<NetLaneData>(lanePrefab).m_PathfindPrefab;
            if (!EntityManager.HasComponent<PathfindPedestrianData>(pathfindPrefab))
            {
                return null;
            }

            return Game.Pathfind.PathUtils.GetSpecification(
                EntityManager.GetComponentData<Curve>(lane),
                EntityManager.GetComponentData<Game.Net.PedestrianLane>(lane),
                EntityManager.GetComponentData<PathfindPedestrianData>(pathfindPrefab)).m_MaxSpeed;
        }

        private static string FormatKmh(float? speedMs)
        {
            return speedMs.HasValue
                ? (speedMs.Value * 3.6f).ToString("0.###", CultureInfo.InvariantCulture)
                : "n/a";
        }
    }
}
