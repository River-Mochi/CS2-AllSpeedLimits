// <copyright file="VanillaRoadGroups.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// Purpose: One definition of the vanilla road-size groups, shared by the speed filters and
// the street lamp scopes.

using Game.Prefabs;
using Unity.Entities;

namespace RoadRailSpeeds.Systems
{
    internal static class VanillaRoadGroups
    {
        public const string Small = "RoadsSmallRoads";
        public const string Medium = "RoadsMediumRoads";
        public const string Large = "RoadsLargeRoads";
        public const string Highway = "RoadsHighways";

        // The build menu group of a prefab, or empty when it is not in one.
        public static string GetGroupName(EntityManager entityManager, PrefabSystem prefabs, Entity prefab)
        {
            if (prefab == Entity.Null || !entityManager.HasComponent<UIObjectData>(prefab))
            {
                return string.Empty;
            }

            Entity group = entityManager.GetComponentData<UIObjectData>(prefab).m_Group;
            if (group == Entity.Null || !prefabs.TryGetPrefab(group, out PrefabBase groupPrefab) || groupPrefab == null)
            {
                return string.Empty;
            }

            return groupPrefab.name ?? string.Empty;
        }

        public static bool IsHighway(RoadPrefab road, string groupName)
        {
            return road.m_HighwayRules || groupName == Highway;
        }
    }
}
