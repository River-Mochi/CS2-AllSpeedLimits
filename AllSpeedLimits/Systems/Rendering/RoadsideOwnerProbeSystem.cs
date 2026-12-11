// <copyright file="RoadsideOwnerProbeSystem.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

using Colossal.Serialization.Entities;
using CS2Shared.RiverMochi;
using Game;
using Game.Common;
using Game.Prefabs;
using Unity.Collections;
using Unity.Entities;
using UnityEngine.Scripting;

namespace RoadRailSpeeds.Systems
{
    // Research only. Reads entity ownership; never modifies entities or prefabs.
    [Preserve]
    public partial class RoadsideOwnerProbeSystem : GameSystemBase
    {
        private PrefabSystem m_Prefabs = null!;
        private EntityQuery m_Objects;
        private EntityQuery m_Changes;
        private bool m_Initial;
        private readonly string[] m_Names =
        {
            "EU_FireHydrant01", "NA_FireHydrant01", "ElectricalBox01", "ElectricalBox02"
        };
        private readonly Entity[] m_Targets = new Entity[4];

        protected override void OnCreate()
        {
            base.OnCreate();
            m_Prefabs = World.GetOrCreateSystemManaged<PrefabSystem>();
            m_Objects = GetEntityQuery(ComponentType.ReadOnly<Game.Objects.Object>(),
                ComponentType.ReadOnly<PrefabRef>(), ComponentType.Exclude<Deleted>(),
                ComponentType.Exclude<Game.Tools.Temp>());
            m_Changes = GetEntityQuery(new EntityQueryDesc
            {
                All = new[] { ComponentType.ReadOnly<Game.Objects.Object>(), ComponentType.ReadOnly<PrefabRef>() },
                Any = new[] { ComponentType.ReadOnly<Created>(), ComponentType.ReadOnly<Updated>() },
                None = new[] { ComponentType.ReadOnly<Deleted>(), ComponentType.ReadOnly<Game.Tools.Temp>() }
            });
            Enabled = false;
        }

        protected override void OnGamePreload(Purpose purpose, GameMode mode)
        {
            base.OnGamePreload(purpose, mode);
            Enabled = false;
        }

        protected override void OnGameLoadingComplete(Purpose purpose, GameMode mode)
        {
            base.OnGameLoadingComplete(purpose, mode);
            if (mode != GameMode.Game) return;
            for (int i = 0; i < m_Names.Length; i++)
            {
                m_Targets[i] = Entity.Null;
                if (m_Prefabs.TryGetPrefab(new PrefabID(nameof(StaticObjectPrefab), m_Names[i]), out PrefabBase prefab) &&
                    m_Prefabs.TryGetEntity(prefab, out Entity entity))
                    m_Targets[i] = entity;
                LogUtils.Info("[ASL owner probe] " + m_Names[i] + ": resolved=" + (m_Targets[i] != Entity.Null));
            }
            m_Initial = true;
            Enabled = true;
        }

        protected override void OnUpdate()
        {
            if (!m_Initial && m_Changes.IsEmptyIgnoreFilter) return;
            EntityQuery query = m_Initial ? m_Objects : m_Changes;
            // No structural changes or render writes. Initial scan only; subsequent
            // calls inspect transient vanilla creation/update archetypes.
            using NativeArray<Entity> entities = query.ToEntityArray(Allocator.Temp);
            using NativeArray<PrefabRef> prefabs = query.ToComponentDataArray<PrefabRef>(Allocator.Temp);
            int[,] counts = new int[4, 5];
            for (int i = 0; i < entities.Length; i++)
            {
                int target = -1;
                for (int j = 0; j < m_Targets.Length; j++)
                {
                    if (m_Targets[j] != Entity.Null && prefabs[i].m_Prefab == m_Targets[j])
                    {
                        target = j;
                        break;
                    }
                }
                if (target < 0) continue;

                Entity entity = entities[i];
                bool secondary = EntityManager.HasComponent<Game.Objects.Secondary>(entity);
                int group = 0; // unowned
                if (EntityManager.HasComponent<Owner>(entity))
                {
                    Entity owner = EntityManager.GetComponentData<Owner>(entity).m_Owner;
                    group = 4; // other or unresolved owner
                    if (EntityManager.Exists(owner))
                    {
                        if (EntityManager.HasComponent<Game.Buildings.Building>(owner)) group = 3;
                        else if (EntityManager.HasComponent<Game.Net.Road>(owner)) group = secondary ? 1 : 2;
                        else if (EntityManager.HasComponent<Game.Net.Node>(owner) ||
                                 EntityManager.HasComponent<Game.Net.Edge>(owner)) group = 2;
                    }
                }
                counts[target, group]++;
            }
            for (int i = 0; i < m_Targets.Length; i++)
            {
                int total = counts[i, 0] + counts[i, 1] + counts[i, 2] + counts[i, 3] + counts[i, 4];
                if (m_Initial || total > 0)
                    LogUtils.Info("[ASL owner probe] " + (m_Initial ? "initial " : "changed ") + m_Names[i] +
                        ": total=" + total + " unowned=" + counts[i, 0] + " roadSecondary=" + counts[i, 1] +
                        " otherNetwork=" + counts[i, 2] + " building=" + counts[i, 3] + " otherOwner=" + counts[i, 4]);
            }
            m_Initial = false;
        }
    }
}
