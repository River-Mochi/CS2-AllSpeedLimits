// <copyright file="SegmentSpeedToolSystem.Apply.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// File: Systems/Tool/SegmentSpeedToolSystem.Apply.cs
// Purpose: Apply and reset segment speed values.

using Game.Net;
using Game.Tools;
using RoadRailSpeeds.Components;
using RoadRailSpeeds.Data;
using Unity.Collections;
using Unity.Entities;
using CarLane = Game.Net.CarLane;
using PrefabBase = Game.Prefabs.PrefabBase;
using PrefabRef = Game.Prefabs.PrefabRef;
using PrefabSystem = Game.Prefabs.PrefabSystem;
using RoadPrefab = Game.Prefabs.RoadPrefab;
using SubLane = Game.Net.SubLane;
using TrackPrefab = Game.Prefabs.TrackPrefab;
using WaterwayPrefab = Game.Prefabs.WaterwayPrefab;

namespace RoadRailSpeeds.Systems
{

    public partial class SegmentSpeedToolSystem
    {
        public void ApplySpeedToSelection(float speedKmh)
        {
            if (m_SelectedEdges.Count == 0)
            {
                return;
            }

            // Game lane speed uses 2x m/s; km/h converts by / 1.8.
            float speedGameUnits = speedKmh / 1.8f;
            bool storageChanged = false;
            PrefabSystem prefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();

            using (NativeList<Entity> toAdd =
                new NativeList<Entity>(m_SelectedEdges.Count, Allocator.Temp))
            {
                foreach (Entity edge in m_SelectedEdges)
                {
                    Entity targetEdge = EntityManager.HasComponent<Temp>(edge)
                        ? EntityManager.GetComponentData<Temp>(edge).m_Original
                        : edge;

                    if (!EntityManager.HasComponent<CustomSpeed>(targetEdge))
                    {
                        toAdd.Add(targetEdge);
                    }
                }

                if (toAdd.Length > 0)
                {
                    // Mark all newly changed segments together so a large drag selection does not
                    // pause once for every segment.
                    EntityManager.AddComponent<CustomSpeed>(toAdd.AsArray());
                }
            }

            foreach (Entity edge in m_SelectedEdges)
            {
                Entity targetEdge = edge;

                if (EntityManager.HasComponent<Temp>(edge))
                {
                    Temp temp = EntityManager.GetComponentData<Temp>(edge);
                    targetEdge = temp.m_Original;
                }

                SpeedLimitEntry? existingEntry = PersistentSpeedLimitStorage.GetSpeedLimit(targetEdge.Index);
                float originalSpeed = 0f;

                if (existingEntry == null)
                {
                    originalSpeed = GetPrefabSpeedKmh(targetEdge, prefabSystem);

                    if (originalSpeed <= 0f && EntityManager.HasBuffer<SubLane>(edge))
                    {
                        DynamicBuffer<SubLane> subLanes = EntityManager.GetBuffer<SubLane>(edge);
                        CarLaneFlags ignore = CarLaneFlags.Unsafe | CarLaneFlags.SideConnection;

                        float totalSpeed = 0f;
                        int count = 0;

                        foreach (SubLane subLane in subLanes)
                        {
                            if (EntityManager.HasComponent<CarLane>(subLane.m_SubLane))
                            {
                                CarLane carLane = EntityManager.GetComponentData<CarLane>(subLane.m_SubLane);

                                if ((carLane.m_Flags & ignore) != 0)
                                {
                                    continue;
                                }

                                totalSpeed += carLane.m_SpeedLimit * 1.8f;
                                count++;
                            }
                            else if (EntityManager.HasComponent<Game.Net.TrackLane>(subLane.m_SubLane))
                            {
                                TrackLane trackLane = EntityManager.GetComponentData<Game.Net.TrackLane>(subLane.m_SubLane);

                                totalSpeed += trackLane.m_SpeedLimit * 1.8f;
                                count++;
                            }
                        }

                        if (count > 0)
                        {
                            originalSpeed = totalSpeed / count;
                        }
                    }
                }
                else
                {
                    originalSpeed = existingEntry.DefaultSpeedKmh;
                }

                // Store original and custom speed for reset.
                PersistentSpeedLimitStorage.StoreSpeedLimit(
                    targetEdge.Index,
                    originalSpeed,
                    speedKmh);
                storageChanged = true;

                EntityManager.SetComponentData(targetEdge, new CustomSpeed(speedKmh));

                SetCarLaneSpeedsImmediate(edge, speedGameUnits);
            }

            // Serializing the whole map once per selected edge can freeze the game for seconds
            // after a city has many saved limits. Persist the completed selection as one write.
            if (storageChanged)
            {
                PersistentSpeedLimitStorage.Save();
                MarkSelectionEdited();
            }
        }

        private void SetCarLaneSpeedsImmediate(Entity edge, float speedGameUnits)
        {
            if (!EntityManager.HasBuffer<SubLane>(edge))
            {
                return;
            }

            World.GetOrCreateSystemManaged<RoadSignRefreshProbeSystem>()
                .QueueRoad(edge, speedGameUnits);

            DynamicBuffer<SubLane> subLanes = EntityManager.GetBuffer<SubLane>(edge);

            for (int i = 0; i < subLanes.Length; i++)
            {
                Entity laneEntity = subLanes[i].m_SubLane;

                if (EntityManager.HasComponent<CarLane>(laneEntity))
                {
                    CarLane carLane = EntityManager.GetComponentData<CarLane>(laneEntity);

                    // Preserve lane flags.
                    CarLaneFlags originalFlags = carLane.m_Flags;

                    // LaneDataSystem restores current from default during lane-data refreshes.
                    // Keep both fields custom so the simulation cannot silently revert this road.
                    carLane.m_DefaultSpeedLimit = speedGameUnits;
                    carLane.m_SpeedLimit = speedGameUnits;
                    carLane.m_Flags = originalFlags;

                    EntityManager.SetComponentData(laneEntity, carLane);
                }
                else if (EntityManager.HasComponent<Game.Net.TrackLane>(laneEntity))
                {
                    TrackLane trackLane = EntityManager.GetComponentData<Game.Net.TrackLane>(laneEntity);

                    trackLane.m_SpeedLimit = speedGameUnits;

                    EntityManager.SetComponentData(laneEntity, trackLane);
                }
            }
        }

        public void ResetSpeedToOriginal()
        {
            if (m_SelectedEdges.Count == 0)
            {
                return;
            }

            bool storageChanged = false;
            PrefabSystem prefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
            using NativeList<Entity> toRemove =
                new NativeList<Entity>(m_SelectedEdges.Count, Allocator.Temp);

            foreach (Entity edge in m_SelectedEdges)
            {
                Entity targetEdge = edge;

                if (EntityManager.HasComponent<Temp>(edge))
                {
                    Temp temp = EntityManager.GetComponentData<Temp>(edge);
                    targetEdge = temp.m_Original;
                }

                float? originalSpeed = PersistentSpeedLimitStorage.GetDefaultSpeedLimit(targetEdge.Index);

                if (!originalSpeed.HasValue || originalSpeed.Value <= 0f)
                {
                    float prefabSpeed = GetPrefabSpeedKmh(targetEdge, prefabSystem);
                    if (prefabSpeed > 0f)
                    {
                        originalSpeed = prefabSpeed;
                    }
                }

                // Clear the individual override back to the *current global
                // pathway scale*. Roads and rails still reset to original.
                bool activePath = SpeedNetworkUtils.TryGetActivePathSpeedGameUnits(
                    EntityManager, targetEdge, out float activePathSpeed);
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
                    continue;
                }

                if (EntityManager.HasBuffer<SubLane>(edge))
                {
                    DynamicBuffer<SubLane> subLanes = EntityManager.GetBuffer<SubLane>(edge);

                    foreach (SubLane subLane in subLanes)
                    {
                        if (EntityManager.HasComponent<CarLane>(subLane.m_SubLane))
                        {
                            CarLane carLane = EntityManager.GetComponentData<CarLane>(subLane.m_SubLane);

                            // Restore both values or a later road refresh can undo the reset.
                            carLane.m_DefaultSpeedLimit = speedGameUnits;
                            carLane.m_SpeedLimit = speedGameUnits;

                            EntityManager.SetComponentData(subLane.m_SubLane, carLane);
                        }
                        else if (EntityManager.HasComponent<Game.Net.TrackLane>(subLane.m_SubLane))
                        {
                            TrackLane trackLane = EntityManager.GetComponentData<Game.Net.TrackLane>(subLane.m_SubLane);

                            trackLane.m_SpeedLimit = speedGameUnits;

                            EntityManager.SetComponentData(subLane.m_SubLane, trackLane);
                        }
                    }
                }

                if (EntityManager.HasComponent<CustomSpeed>(targetEdge))
                {
                    toRemove.Add(targetEdge);
                }

                PersistentSpeedLimitStorage.RemoveSpeedLimit(targetEdge.Index);
                storageChanged = true;
            }

            if (toRemove.Length > 0)
            {
                EntityManager.RemoveComponent<CustomSpeed>(toRemove.AsArray());
            }

            if (storageChanged)
            {
                PersistentSpeedLimitStorage.Save();
                MarkSelectionEdited();
            }
        }

        private float GetPrefabSpeedKmh(Entity edge, PrefabSystem prefabSystem)
        {
            if (!EntityManager.HasComponent<PrefabRef>(edge))
            {
                return -1f;
            }

            PrefabRef prefabRef = EntityManager.GetComponentData<PrefabRef>(edge);
            if (!prefabSystem.TryGetPrefab(prefabRef, out PrefabBase prefabBase) ||
                prefabBase == null)
            {
                return -1f;
            }

            return SpeedNetworkUtils.GetPrefabSpeedKmh(prefabBase);
        }
    }
}
