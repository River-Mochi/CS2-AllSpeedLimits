// <copyright file="RoadPropVisibilitySystem.Overrides.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// Purpose: The one place that changes per-road and per-junction overrides. Only the props of
// the changed road are redrawn. Nothing here runs unless an override is changed or loaded.

using Game.Common;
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

        // road must be a built road segment or a junction node. All Default removes the component.
        // No transfer to other entities is attempted when a road is replaced or split.
        internal bool SetOverride(Entity road, RoadPropOverride value)
        {
            if (!m_GameLoaded || !EntityManager.Exists(road) ||
                EntityManager.HasComponent<Deleted>(road) || EntityManager.HasComponent<Game.Tools.Temp>(road) ||
                !(EntityManager.HasComponent<Game.Net.Road>(road) || EntityManager.HasComponent<Game.Net.Node>(road)))
            {
                return false;
            }

            bool exists = EntityManager.HasComponent<RoadPropOverride>(road);
            if (value.IsDefault)
            {
                if (!exists)
                {
                    return true;
                }

                CompleteFilterJobs();
                EntityManager.RemoveComponent<RoadPropOverride>(road);
            }
            else
            {
                CompleteFilterJobs();
                if (exists)
                {
                    EntityManager.SetComponentData(road, value);
                }
                else
                {
                    EntityManager.AddComponentData(road, value);
                }
            }

            QueueRoad(road);
            OverridesChanged(redraw: false);
            return true;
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
                        QueueRoad(road);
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
        private void QueueRoad(Entity road)
        {
            if (!EntityManager.HasBuffer<Game.Objects.SubObject>(road))
            {
                return;
            }

            DynamicBuffer<Game.Objects.SubObject> objects = EntityManager.GetBuffer<Game.Objects.SubObject>(road, true);
            for (int i = 0; i < objects.Length; i++)
            {
                Entity prop = objects[i].m_SubObject;
                if (EntityManager.HasComponent<Game.Objects.Secondary>(prop))
                {
                    m_PendingRefresh.Add(prop);
                }
            }

            Enabled = true;
        }
    }
}
