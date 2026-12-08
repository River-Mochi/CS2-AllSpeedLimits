// <copyright file="RoadSignRefreshProbeSystem.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

using System.Collections.Generic;
using Colossal.Serialization.Entities;
using CS2Shared.RiverMochi;
using Game;
using Game.Common;
using Game.Net;
using Game.Objects;
using Game.Prefabs;
using Game.Tools;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

namespace RoadRailSpeeds.Systems
{
    // Branch-only experiment. Probe the first placed road edited in each update.
    internal sealed partial class RoadSignRefreshProbeSystem : GameSystemBase
    {
        private const string kLogPrefix = "[ASL] [Road sign probe]";

        private readonly HashSet<Entity> m_Owners = new HashSet<Entity>();
        private Entity m_Road;
        private float m_RequestedSpeed;
        private bool m_RefreshRequested;
        private UpdateSystem m_UpdateSystem = null!;
        private PrefabSystem m_PrefabSystem = null!;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_UpdateSystem = World.GetOrCreateSystemManaged<UpdateSystem>();
            m_PrefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
        }

        protected override void OnGamePreload(Purpose purpose, GameMode mode)
        {
            base.OnGamePreload(purpose, mode);
            ClearProbe();
        }

        internal void QueueRoad(Entity road, float speedGameUnits)
        {
            if (m_Road != Entity.Null || !IsPlaced(road) ||
                !EntityManager.HasComponent<Game.Net.Road>(road) ||
                !EntityManager.HasComponent<Game.Net.Edge>(road))
            {
                return;
            }

            m_Road = road;
            m_RequestedSpeed = speedGameUnits;
            Game.Net.Edge edge = EntityManager.GetComponentData<Game.Net.Edge>(road);
            m_Owners.Add(road);
            AddEndpointOwners(edge.m_Start);
            AddEndpointOwners(edge.m_End);
            LogUtils.Info($"{kLogPrefix} BEGIN road={road} start={edge.m_Start} end={edge.m_End} " +
                $"requestedKmh={speedGameUnits * 1.8f:F1}");
            LogSnapshot("before-apply");
        }

        protected override void OnUpdate()
        {
            if (m_Road == Entity.Null)
            {
                return;
            }

            if (m_UpdateSystem.currentPhase == SystemUpdatePhase.Modification4B)
            {
                LogSnapshot("before-refresh");
                using NativeList<Entity> toMark = new NativeList<Entity>(m_Owners.Count, Allocator.Temp);
                foreach (Entity owner in m_Owners)
                {
                    if (IsPlaced(owner) && EntityManager.HasBuffer<Game.Objects.SubObject>(owner) &&
                        !EntityManager.HasComponent<Updated>(owner))
                    {
                        toMark.Add(owner);
                    }
                }

                // LaneSystem has already run. Use the game's normal Updated cleanup.
                if (toMark.Length > 0)
                {
                    EntityManager.AddComponent<Updated>(toMark.AsArray());
                }

                LogUtils.Info($"{kLogPrefix} markedUpdated={toMark.Length}");
                m_RefreshRequested = true;
            }
            else if (m_RefreshRequested)
            {
                // Vanilla sign playback and LaneDataSystem have run. ASL reapply is next.
                LogSnapshot("after-refresh");
                LogUtils.Info($"{kLogPrefix} END road={m_Road}");
                ClearProbe();
            }
        }

        private void AddEndpointOwners(Entity node)
        {
            if (!IsPlaced(node))
            {
                return;
            }

            m_Owners.Add(node);
            if (!EntityManager.HasBuffer<ConnectedEdge>(node))
            {
                return;
            }

            DynamicBuffer<ConnectedEdge> edges = EntityManager.GetBuffer<ConnectedEdge>(node, true);
            foreach (ConnectedEdge connection in edges)
            {
                if (IsPlaced(connection.m_Edge) && EntityManager.HasComponent<Game.Net.Road>(connection.m_Edge))
                {
                    m_Owners.Add(connection.m_Edge);
                }
            }
        }

        private bool IsPlaced(Entity entity)
        {
            return EntityManager.Exists(entity) &&
                !EntityManager.HasComponent<Deleted>(entity) &&
                !EntityManager.HasComponent<Temp>(entity);
        }

        private void LogSnapshot(string stage)
        {
            if (IsPlaced(m_Road) && EntityManager.HasBuffer<Game.Net.SubLane>(m_Road))
            {
                DynamicBuffer<Game.Net.SubLane> lanes = EntityManager.GetBuffer<Game.Net.SubLane>(m_Road, true);
                foreach (Game.Net.SubLane lane in lanes)
                {
                    if (!IsPlaced(lane.m_SubLane) || !EntityManager.HasComponent<Game.Net.CarLane>(lane.m_SubLane))
                    {
                        continue;
                    }

                    Game.Net.CarLane car = EntityManager.GetComponentData<Game.Net.CarLane>(lane.m_SubLane);
                    bool matches = Mathf.Approximately(car.m_DefaultSpeedLimit, m_RequestedSpeed) &&
                        Mathf.Approximately(car.m_SpeedLimit, m_RequestedSpeed);
                    LogUtils.Info($"{kLogPrefix} {stage} lane={lane.m_SubLane} flags={car.m_Flags} " +
                        $"defaultRaw={car.m_DefaultSpeedLimit:F3} currentRaw={car.m_SpeedLimit:F3} " +
                        $"signTarget={Mathf.RoundToInt(car.m_DefaultSpeedLimit * 3.6f)} matchesRequest={matches}");
                }
            }
            else
            {
                LogUtils.Info($"{kLogPrefix} {stage} road={m_Road} has no live lane buffer");
            }

            foreach (Entity owner in m_Owners)
            {
                LogSigns(stage, owner);
            }
        }

        private void LogSigns(string stage, Entity owner)
        {
            if (!IsPlaced(owner) || !EntityManager.HasBuffer<Game.Objects.SubObject>(owner))
            {
                LogUtils.Info($"{kLogPrefix} {stage} owner={owner} has no live SubObject buffer");
                return;
            }

            DynamicBuffer<Game.Objects.SubObject> objects = EntityManager.GetBuffer<Game.Objects.SubObject>(owner, true);
            uint speedLimitMask = TrafficSignData.GetTypeMask(TrafficSignType.SpeedLimit);
            int count = 0;
            foreach (Game.Objects.SubObject subObject in objects)
            {
                Entity sign = subObject.m_SubObject;
                if (!IsPlaced(sign) || !EntityManager.HasComponent<PrefabRef>(sign))
                {
                    continue;
                }

                PrefabRef prefabRef = EntityManager.GetComponentData<PrefabRef>(sign);
                if (!EntityManager.HasComponent<TrafficSignData>(prefabRef.m_Prefab))
                {
                    continue;
                }

                TrafficSignData data = EntityManager.GetComponentData<TrafficSignData>(prefabRef.m_Prefab);
                if ((data.m_TypeMask & speedLimitMask) == 0)
                {
                    continue;
                }

                count++;
                string name = m_PrefabSystem.TryGetPrefab(prefabRef, out PrefabBase prefab) && prefab != null
                    ? prefab.name : "<unknown>";
                Entity signOwner = EntityManager.HasComponent<Owner>(sign)
                    ? EntityManager.GetComponentData<Owner>(sign).m_Owner : Entity.Null;
                string position = EntityManager.HasComponent<Game.Objects.Transform>(sign)
                    ? EntityManager.GetComponentData<Game.Objects.Transform>(sign).m_Position.ToString() : "<unknown>";
                LogUtils.Info($"{kLogPrefix} {stage} bufferOwner={owner} signOwner={signOwner} sign={sign} " +
                    $"secondary={EntityManager.HasComponent<Secondary>(sign)} prefab=\"{name}\" " +
                    $"metadata={data.m_SpeedLimit} position={position}");
            }

            LogUtils.Info($"{kLogPrefix} {stage} owner={owner} speedSigns={count}");
        }

        private void ClearProbe()
        {
            m_Road = Entity.Null;
            m_Owners.Clear();
            m_RefreshRequested = false;
        }
    }
}
