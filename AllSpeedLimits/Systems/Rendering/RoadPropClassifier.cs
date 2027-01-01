// <copyright file="RoadPropClassifier.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// Purpose: Decides whether an object is a road-generated prop that ASL may hide.

using RoadRailSpeeds.Components;
using Game.Common;
using Game.Prefabs;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace RoadRailSpeeds.Systems
{
    internal enum PropCategory : byte
    {
        None,
        Hydrant,
        ElectricalBox,
        StreetLamp,
    }

    internal enum PropOwnership : byte
    {
        Road,
        NotSecondary,
        Building,
        OtherOwner,
        ExcludedType,
    }

    // A lamp is hidden only when every class it touches is selected.
    [System.Flags]
    internal enum RoadClass : byte
    {
        None = 0,
        Excluded = 1, // Highways, and road prefabs that could not be classified. Never selected.
        Street = 2,
        Small = 4,
        Alley = 8,
    }

    internal struct PropInfo
    {
        public PropCategory m_Category;
        public PropOwnership m_Ownership;
        public RoadClass m_RoadClasses;
        public PropVisibility m_Override;
    }

    internal struct RoadPropConfig
    {
        public bool m_Hydrants;
        public bool m_ElectricalBoxes;
        public RoadClass m_LampClasses;

        // Manual overrides in this city. m_ManualHides has one bit per PropCategory.
        public bool m_HasOverrides;
        public byte m_ManualHides;

        public readonly bool Any => m_Hydrants || m_ElectricalBoxes || m_LampClasses != RoadClass.None ||
            m_ManualHides != 0;

        public readonly bool LampsActive => m_LampClasses != RoadClass.None || ManuallyHidden(PropCategory.StreetLamp);

        public readonly bool ManuallyHidden(PropCategory category) => (m_ManualHides & (1 << (int)category)) != 0;

        public readonly bool SameCitywide(RoadPropConfig other)
        {
            return m_Hydrants == other.m_Hydrants && m_ElectricalBoxes == other.m_ElectricalBoxes &&
                m_LampClasses == other.m_LampClasses;
        }

        public readonly bool Wants(PropCategory category)
        {
            if (ManuallyHidden(category))
            {
                return true;
            }

            switch (category)
            {
                case PropCategory.Hydrant:
                    return m_Hydrants;
                case PropCategory.ElectricalBox:
                    return m_ElectricalBoxes;
                case PropCategory.StreetLamp:
                    return m_LampClasses != RoadClass.None;
                default:
                    return false;
            }
        }

        public readonly bool Equals(RoadPropConfig other)
        {
            return SameCitywide(other) && m_HasOverrides == other.m_HasOverrides &&
                m_ManualHides == other.m_ManualHides;
        }

        public readonly bool Hides(PropInfo info)
        {
            if (info.m_Ownership != PropOwnership.Road)
            {
                return false;
            }

            if (m_HasOverrides && info.m_Override != PropVisibility.Default)
            {
                // Highway and unclassified lamps stay visible even when a road is set to Hide.
                return info.m_Override == PropVisibility.Hide && (info.m_Category != PropCategory.StreetLamp ||
                    (info.m_RoadClasses != RoadClass.None && (info.m_RoadClasses & RoadClass.Excluded) == 0));
            }

            switch (info.m_Category)
            {
                case PropCategory.Hydrant:
                    return m_Hydrants;
                case PropCategory.ElectricalBox:
                    return m_ElectricalBoxes;
                case PropCategory.StreetLamp:
                    return info.m_RoadClasses != RoadClass.None &&
                        (info.m_RoadClasses & ~m_LampClasses) == RoadClass.None;
                default:
                    return false;
            }
        }
    }

    internal struct RoadPropPrefabs
    {
        public Entity m_EuHydrant;
        public Entity m_NaHydrant;
        public Entity m_ElectricalBox01;
        public Entity m_ElectricalBox02;
    }

    internal struct RoadPropClassifier
    {
        private const int kMaxOwnerDepth = 8;

        public RoadPropPrefabs m_Prefabs;

        // Road prefab -> size class. Written only while no filter job is running.
        [ReadOnly] public NativeHashMap<Entity, byte> m_RoadClasses;

        [ReadOnly] public ComponentLookup<PrefabRef> m_PrefabRef;
        [ReadOnly] public ComponentLookup<Game.Objects.Secondary> m_Secondary;
        [ReadOnly] public ComponentLookup<Game.Objects.StreetLight> m_StreetLight;
        [ReadOnly] public ComponentLookup<Game.Objects.TrafficLight> m_TrafficLight;
        [ReadOnly] public ComponentLookup<Game.Objects.UtilityObject> m_UtilityObject;
        [ReadOnly] public ComponentLookup<Owner> m_Owner;
        [ReadOnly] public ComponentLookup<Game.Net.Edge> m_Edge;
        [ReadOnly] public ComponentLookup<Game.Net.Road> m_Road;
        [ReadOnly] public ComponentLookup<Game.Buildings.Building> m_Building;
        [ReadOnly] public BufferLookup<Game.Net.ConnectedEdge> m_ConnectedEdges;
        [ReadOnly] public ComponentLookup<RoadPropOverride> m_Overrides;

        // Lookups created through the calling system register its job dependencies.
        public static RoadPropClassifier Create(
            ComponentSystemBase system, RoadPropPrefabs prefabs, NativeHashMap<Entity, byte> roadClasses)
        {
            return new RoadPropClassifier
            {
                m_Prefabs = prefabs,
                m_RoadClasses = roadClasses,
                m_PrefabRef = system.GetComponentLookup<PrefabRef>(true),
                m_Secondary = system.GetComponentLookup<Game.Objects.Secondary>(true),
                m_StreetLight = system.GetComponentLookup<Game.Objects.StreetLight>(true),
                m_TrafficLight = system.GetComponentLookup<Game.Objects.TrafficLight>(true),
                m_UtilityObject = system.GetComponentLookup<Game.Objects.UtilityObject>(true),
                m_Owner = system.GetComponentLookup<Owner>(true),
                m_Edge = system.GetComponentLookup<Game.Net.Edge>(true),
                m_Road = system.GetComponentLookup<Game.Net.Road>(true),
                m_Building = system.GetComponentLookup<Game.Buildings.Building>(true),
                m_ConnectedEdges = system.GetBufferLookup<Game.Net.ConnectedEdge>(true),
                m_Overrides = system.GetComponentLookup<RoadPropOverride>(true),
            };
        }

        // Cheap early exit for filter jobs: every road-generated prop is Secondary.
        public bool IsSecondary(Entity entity)
        {
            return m_Secondary.HasComponent(entity);
        }

        // Categories that are not wanted return early, before any ownership lookups.
        public PropInfo Classify(Entity entity, in RoadPropConfig wanted)
        {
            PropInfo info = default;
            if (!m_PrefabRef.TryGetComponent(entity, out PrefabRef prefabRef))
            {
                return info;
            }

            Entity prefab = prefabRef.m_Prefab;
            if (prefab == Entity.Null)
            {
                return info;
            }

            if (prefab == m_Prefabs.m_EuHydrant || prefab == m_Prefabs.m_NaHydrant)
            {
                info.m_Category = PropCategory.Hydrant;
            }
            else if (prefab == m_Prefabs.m_ElectricalBox01 || prefab == m_Prefabs.m_ElectricalBox02)
            {
                info.m_Category = PropCategory.ElectricalBox;
            }
            else if (m_StreetLight.HasComponent(entity))
            {
                info.m_Category = PropCategory.StreetLamp;

                // Keep traffic lights, and utility poles whose wires would be left floating.
                if (m_TrafficLight.HasComponent(entity) || m_UtilityObject.HasComponent(entity))
                {
                    info.m_Ownership = PropOwnership.ExcludedType;
                    return info;
                }
            }
            else
            {
                return info;
            }

            if (!wanted.Wants(info.m_Category))
            {
                info.m_Category = PropCategory.None;
                return info;
            }

            if (!m_Secondary.HasComponent(entity) || !m_Owner.TryGetComponent(entity, out Owner owner))
            {
                // Hand-placed props end up here.
                info.m_Ownership = PropOwnership.NotSecondary;
                return info;
            }

            Entity direct = owner.m_Owner;
            if (IsBuildingOwned(direct))
            {
                info.m_Ownership = PropOwnership.Building;
                return info;
            }

            info.m_Ownership = PropOwnership.OtherOwner;
            if (m_Edge.HasComponent(direct))
            {
                if (m_Road.HasComponent(direct))
                {
                    info.m_Ownership = PropOwnership.Road;
                    info.m_RoadClasses = GetRoadClass(direct);
                }
            }
            else if (m_ConnectedEdges.TryGetBuffer(direct, out DynamicBuffer<Game.Net.ConnectedEdge> edges))
            {
                // Junction or dead end. Vanilla merges the lamps of all connected roads and
                // records no source road, so each lamp takes every connected road's class.
                for (int i = 0; i < edges.Length; i++)
                {
                    Entity edge = edges[i].m_Edge;
                    if (m_Road.HasComponent(edge) && !IsBuildingOwned(edge))
                    {
                        info.m_Ownership = PropOwnership.Road;
                        info.m_RoadClasses |= GetRoadClass(edge);
                    }
                }
            }

            if (wanted.m_HasOverrides && info.m_Ownership == PropOwnership.Road &&
                m_Overrides.TryGetComponent(direct, out RoadPropOverride manual))
            {
                info.m_Override = info.m_Category == PropCategory.Hydrant ? manual.m_Hydrants
                    : info.m_Category == PropCategory.ElectricalBox ? manual.m_ElectricalBoxes
                    : manual.m_StreetLamps;
            }

            return info;
        }

        private RoadClass GetRoadClass(Entity edge)
        {
            return m_PrefabRef.TryGetComponent(edge, out PrefabRef prefabRef) &&
                m_RoadClasses.TryGetValue(prefabRef.m_Prefab, out byte roadClass)
                    ? (RoadClass)roadClass
                    : RoadClass.Excluded;
        }

        // An owner chain deeper than the limit also counts as building-owned, so it stays visible.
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
}
