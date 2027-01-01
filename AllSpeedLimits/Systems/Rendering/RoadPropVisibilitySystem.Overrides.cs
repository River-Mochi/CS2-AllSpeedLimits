// <copyright file="RoadPropVisibilitySystem.Overrides.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// Purpose: The one place that changes per-road and per-junction overrides. Only the props of
// the changed road are redrawn. Nothing here runs unless an override is changed or loaded.

using System.Collections.Generic;
using Game.Common;
using Game.Prefabs;
using RoadRailSpeeds.Components;
using Unity.Collections;
using Unity.Entities;

namespace RoadRailSpeeds.Systems
{
    public partial class RoadPropVisibilitySystem
    {
        private EntityQuery m_OverriddenRoads;
        private RoadPropOverrideSystem m_OverrideCleanup = null!;
        private bool m_HasOverrides;
        private byte m_ManualHides;

        private void CreateOverrideQueries()
        {
            m_OverrideCleanup = World.GetOrCreateSystemManaged<RoadPropOverrideSystem>();
            m_OverriddenRoads = SystemAPI.QueryBuilder()
                .WithAll<RoadPropOverride>()
                .WithNone<Deleted, Game.Tools.Temp>()
                .Build();
        }

        // One user action may affect several segments and their shared end nodes. Null leaves
        // that category alone. Complete filter jobs and rebuild the summary once for the batch.
        internal int SetOverrides(IEnumerable<Entity> roads, PropVisibility? hydrants,
            PropVisibility? electricalBoxes, PropVisibility? streetLamps)
        {
            if (!m_GameLoaded)
            {
                return 0;
            }

            HashSet<Entity> seen = new HashSet<Entity>();
            bool completed = false;
            int changed = 0;
            foreach (Entity road in roads)
            {
                if (!seen.Add(road) || !IsOverrideTarget(road))
                {
                    continue;
                }

                bool exists = EntityManager.HasComponent<RoadPropOverride>(road);
                RoadPropOverride previous = exists
                    ? EntityManager.GetComponentData<RoadPropOverride>(road) : default;
                RoadPropOverride next = previous;
                if (hydrants.HasValue) next.m_Hydrants = hydrants.Value;
                if (electricalBoxes.HasValue) next.m_ElectricalBoxes = electricalBoxes.Value;
                if (streetLamps.HasValue) next.m_StreetLamps = streetLamps.Value;

                byte categories = ChangedCategories(previous, next);
                if (categories == 0)
                {
                    continue;
                }

                if (!completed)
                {
                    CompleteFilterJobs();
                    completed = true;
                }

                if (next.IsDefault)
                {
                    EntityManager.RemoveComponent<RoadPropOverride>(road);
                }
                else if (exists)
                {
                    EntityManager.SetComponentData(road, next);
                }
                else
                {
                    EntityManager.AddComponentData(road, next);
                }

                QueueRoad(road, categories);
                changed++;
            }

            if (changed != 0)
            {
                OverridesChanged(redraw: false);
            }

            return changed;
        }

        internal bool IsOverrideTarget(Entity road)
        {
            if (!EntityManager.Exists(road) || EntityManager.HasComponent<Deleted>(road) ||
                EntityManager.HasComponent<Game.Tools.Temp>(road))
            {
                return false;
            }

            if (EntityManager.HasComponent<Game.Net.Road>(road) &&
                EntityManager.HasComponent<Game.Net.Edge>(road))
            {
                return true;
            }

            if (!EntityManager.HasComponent<Game.Net.Node>(road) ||
                !EntityManager.HasBuffer<Game.Net.ConnectedEdge>(road))
            {
                return false;
            }

            DynamicBuffer<Game.Net.ConnectedEdge> edges =
                EntityManager.GetBuffer<Game.Net.ConnectedEdge>(road, true);
            for (int i = 0; i < edges.Length; i++)
            {
                Entity edge = edges[i].m_Edge;
                if (EntityManager.HasComponent<Game.Net.Road>(edge) &&
                    !EntityManager.HasComponent<Deleted>(edge) &&
                    !EntityManager.HasComponent<Game.Tools.Temp>(edge))
                {
                    return true;
                }
            }

            return false;
        }

        private static byte ChangedCategories(RoadPropOverride previous, RoadPropOverride next)
        {
            byte mask = 0;
            if (previous.m_Hydrants != next.m_Hydrants) mask |= (byte)(1 << (int)PropCategory.Hydrant);
            if (previous.m_ElectricalBoxes != next.m_ElectricalBoxes) mask |= (byte)(1 << (int)PropCategory.ElectricalBox);
            if (previous.m_StreetLamps != next.m_StreetLamps) mask |= (byte)(1 << (int)PropCategory.StreetLamp);
            return mask;
        }

        // Rebuilds the summary from overridden roads only; redraw is for a newly loaded city.
        internal void OverridesChanged(bool redraw)
        {
            if (!m_GameLoaded)
            {
                return;
            }

            m_HasOverrides = false;
            m_ManualHides = 0;
            using (NativeArray<Entity> roads = m_OverriddenRoads.ToEntityArray(Allocator.Temp))
            {
                foreach (Entity road in roads)
                {
                    RoadPropOverride value = EntityManager.GetComponentData<RoadPropOverride>(road);
                    m_HasOverrides = true;
                    AddHide(value.m_Hydrants, PropCategory.Hydrant);
                    AddHide(value.m_ElectricalBoxes, PropCategory.ElectricalBox);
                    AddHide(value.m_StreetLamps, PropCategory.StreetLamp);
                    if (redraw)
                    {
                        QueueRoad(road, ChangedCategories(default, value));
                    }
                }
            }

            m_OverrideCleanup.Enabled = m_HasOverrides;
            RequestRefresh();
        }

        private void AddHide(PropVisibility value, PropCategory category)
        {
            if (value == PropVisibility.Hide)
            {
                m_ManualHides |= (byte)(1 << (int)category);
            }
        }

        // Redrawn by the next update, which runs before culling.
        private void QueueRoad(Entity road, byte categories)
        {
            if (categories == 0 || !EntityManager.HasBuffer<Game.Objects.SubObject>(road))
            {
                return;
            }

            DynamicBuffer<Game.Objects.SubObject> objects = EntityManager.GetBuffer<Game.Objects.SubObject>(road, true);
            for (int i = 0; i < objects.Length; i++)
            {
                Entity prop = objects[i].m_SubObject;
                if (!EntityManager.HasComponent<Game.Objects.Secondary>(prop) ||
                    !EntityManager.HasComponent<PrefabRef>(prop) ||
                    !EntityManager.HasComponent<Owner>(prop) ||
                    EntityManager.GetComponentData<Owner>(prop).m_Owner != road ||
                    EntityManager.HasComponent<Deleted>(prop))
                {
                    continue;
                }

                Entity prefab = EntityManager.GetComponentData<PrefabRef>(prop).m_Prefab;
                PropCategory category = PropCategory.None;
                if (prefab != Entity.Null)
                {
                    if (prefab == m_PropPrefabs.m_EuHydrant || prefab == m_PropPrefabs.m_NaHydrant)
                    {
                        category = PropCategory.Hydrant;
                    }
                    else if (prefab == m_PropPrefabs.m_ElectricalBox01 || prefab == m_PropPrefabs.m_ElectricalBox02)
                    {
                        category = PropCategory.ElectricalBox;
                    }
                    else if (EntityManager.HasComponent<Game.Objects.StreetLight>(prop) &&
                        !EntityManager.HasComponent<Game.Objects.TrafficLight>(prop) &&
                        !EntityManager.HasComponent<Game.Objects.UtilityObject>(prop))
                    {
                        category = PropCategory.StreetLamp;
                    }
                }

                if ((categories & (1 << (int)category)) != 0)
                {
                    m_PendingRefresh.Add(prop);
                }
            }

            Enabled = true;
        }
    }
}
