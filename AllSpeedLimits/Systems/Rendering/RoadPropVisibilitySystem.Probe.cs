// <copyright file="RoadPropVisibilitySystem.Probe.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// Purpose: One-shot diagnostics for per-road overrides, sign masks and stop/yield line prefabs.
// Runs only from the Options Debug button.

using System.Collections.Generic;
using System.Text;
using Colossal.Mathematics;
using CS2Shared.RiverMochi;
using Game.Common;
using Game.Prefabs;
using RoadRailSpeeds.Components;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace RoadRailSpeeds.Systems
{
    public partial class RoadPropVisibilitySystem
    {
        private const int kProbeMaxRows = 300;
        private const float kNearbyEdgeMeters = 32f;
        private const float kNearbyNodeMeters = 8f;

        private struct ProbeTarget
        {
            public Entity m_Entity;
            public Entity m_Prefab;
            public float3 m_Position;
            public bool m_Node;
        }

        private readonly List<ProbeTarget> m_Probe = new List<ProbeTarget>();
        private EntityQuery m_SignPrefabs;
        private EntityQuery m_MarkingSourcePrefabs;
        private EntityQuery m_Tagged;
        private EntityQuery m_Edges;
        private EntityQuery m_Nodes;

        private void CreateProbeQueries()
        {
            m_SignPrefabs = GetEntityQuery(ComponentType.ReadOnly<TrafficSignData>(), ComponentType.ReadOnly<PrefabData>());
            m_MarkingSourcePrefabs = GetEntityQuery(ComponentType.ReadOnly<SecondaryNetLane>(), ComponentType.ReadOnly<PrefabData>());
            m_Tagged = GetEntityQuery(ComponentType.ReadOnly<RoadProbeTag>());
            m_Edges = SystemAPI.QueryBuilder()
                .WithAll<Game.Net.Edge, Game.Net.Curve, PrefabRef>()
                .WithNone<Deleted, Game.Tools.Temp>()
                .Build();
            m_Nodes = SystemAPI.QueryBuilder()
                .WithAll<Game.Net.Node, PrefabRef>()
                .WithNone<Deleted, Game.Tools.Temp>()
                .Build();
        }

        // First press records and tags the last selected roads; second press reports what survived.
        internal void LogOverrideProbe()
        {
            if (!m_GameLoaded)
            {
                LogUtils.Info("[ASL] Override probe: load a city first.");
                return;
            }

            EntityManager.CompleteAllTrackedJobs();
            if (m_Probe.Count > 0)
            {
                CompareProbe();
                return;
            }

            Dictionary<Entity, int> signCounts = LogOwnershipSummary();
            LogSignPrefabs(signCounts);
            HashSet<Entity> markings = LogMarkingPrefabs();
            ArmProbe(markings);
        }

        // Road-generated props by owner kind. Returns instance counts per sign prefab.
        private Dictionary<Entity, int> LogOwnershipSummary()
        {
            if (m_RoadClasses.IsEmpty)
            {
                BuildRoadClasses();
            }

            RoadPropClassifier classifier = CreateClassifier(this);
            RoadPropConfig everything = Everything();
            Dictionary<string, int> rows = new Dictionary<string, int>(System.StringComparer.Ordinal);
            Dictionary<Entity, int> signs = new Dictionary<Entity, int>();
            using (NativeArray<Entity> entities = m_AllObjects.ToEntityArray(Allocator.Temp))
            {
                foreach (Entity entity in entities)
                {
                    Entity prefab = EntityManager.GetComponentData<PrefabRef>(entity).m_Prefab;
                    if (EntityManager.HasComponent<TrafficSignData>(prefab))
                    {
                        signs.TryGetValue(prefab, out int instances);
                        signs[prefab] = instances + 1;
                    }

                    PropInfo info = classifier.Classify(entity, everything);
                    if (info.m_Category == PropCategory.None)
                    {
                        continue;
                    }

                    string row = $"{info.m_Category} {info.m_Ownership} directOwner={OwnerKind(entity)}";
                    rows.TryGetValue(row, out int count);
                    rows[row] = count + 1;
                }
            }

            StringBuilder report = new StringBuilder("[ASL] Override probe: road prop ownership (citywide)");
            List<string> keys = new List<string>(rows.Keys);
            keys.Sort(System.StringComparer.Ordinal);
            foreach (string key in keys)
            {
                report.Append("\n  ").Append(key).Append(" = ").Append(rows[key]);
            }

            LogUtils.Info(report.ToString());
            return signs;
        }

        private void LogSignPrefabs(Dictionary<Entity, int> instances)
        {
            uint wanted = TrafficSignData.GetTypeMask(TrafficSignType.Stop) |
                TrafficSignData.GetTypeMask(TrafficSignType.Yield);
            StringBuilder report = new StringBuilder("[ASL] Override probe: Stop/Yield sign prefabs");
            using (NativeArray<Entity> prefabs = m_SignPrefabs.ToEntityArray(Allocator.Temp))
            {
                foreach (Entity prefab in prefabs)
                {
                    uint mask = EntityManager.GetComponentData<TrafficSignData>(prefab).m_TypeMask;
                    if ((mask & wanted) == 0)
                    {
                        continue;
                    }

                    instances.TryGetValue(prefab, out int count);
                    report.Append("\n  ").Append(Id(prefab)).Append(' ').Append(m_Prefabs.GetPrefabName(prefab))
                        .Append($" mask=0x{mask:X} instances={count} types=");
                    for (TrafficSignType type = TrafficSignType.Stop; type < TrafficSignType.Count; type++)
                    {
                        if ((mask & TrafficSignData.GetTypeMask(type)) != 0)
                        {
                            report.Append(type).Append(',');
                        }
                    }
                }
            }

            LogUtils.Info(report.ToString());
        }

        // Marking lanes that vanilla creates only for stop or yield lanes.
        private HashSet<Entity> LogMarkingPrefabs()
        {
            const SecondaryNetLaneFlags wanted = SecondaryNetLaneFlags.RequireStop | SecondaryNetLaneFlags.RequireYield;
            Dictionary<Entity, SecondaryNetLaneFlags> flags = new Dictionary<Entity, SecondaryNetLaneFlags>();
            Dictionary<Entity, int> sources = new Dictionary<Entity, int>();
            using (NativeArray<Entity> prefabs = m_MarkingSourcePrefabs.ToEntityArray(Allocator.Temp))
            {
                foreach (Entity source in prefabs)
                {
                    DynamicBuffer<SecondaryNetLane> lanes = EntityManager.GetBuffer<SecondaryNetLane>(source, true);
                    for (int i = 0; i < lanes.Length; i++)
                    {
                        if ((lanes[i].m_Flags & wanted) == 0)
                        {
                            continue;
                        }

                        flags.TryGetValue(lanes[i].m_Lane, out SecondaryNetLaneFlags existing);
                        flags[lanes[i].m_Lane] = existing | lanes[i].m_Flags;
                        sources.TryGetValue(lanes[i].m_Lane, out int count);
                        sources[lanes[i].m_Lane] = count + 1;
                    }
                }
            }

            StringBuilder report = new StringBuilder("[ASL] Override probe: stop/yield line prefabs. ")
                .Append("RequireStop lines also appear for traffic lights and level crossings.");
            foreach (KeyValuePair<Entity, SecondaryNetLaneFlags> pair in flags)
            {
                bool mesh = EntityManager.HasBuffer<SubMesh>(pair.Key);
                report.Append("\n  ").Append(Id(pair.Key)).Append(' ').Append(m_Prefabs.GetPrefabName(pair.Key))
                    .Append($" flags=[{pair.Value}] sourceEntries={sources[pair.Key]} hasMesh={mesh}");
            }

            LogUtils.Info(report.ToString());
            return new HashSet<Entity>(flags.Keys);
        }

        private void ArmProbe(HashSet<Entity> markings)
        {
            IReadOnlyList<Entity>? selected =
                World.GetExistingSystemManaged<SegmentSpeedToolUISystem>()?.LastSelectedEdges;
            HashSet<Entity> targets = new HashSet<Entity>();
            if (selected != null)
            {
                foreach (Entity edge in selected)
                {
                    if (EntityManager.Exists(edge) && EntityManager.HasComponent<Game.Net.Edge>(edge) &&
                        !EntityManager.HasComponent<Deleted>(edge))
                    {
                        Game.Net.Edge ends = EntityManager.GetComponentData<Game.Net.Edge>(edge);
                        targets.Add(edge);
                        targets.Add(ends.m_Start);
                        targets.Add(ends.m_End);
                    }
                }
            }

            if (targets.Count == 0)
            {
                LogUtils.Info("[ASL] Override probe: not armed. Select roads with the speed tool, then press again.");
                return;
            }

            RoadPropClassifier classifier = CreateClassifier(this);
            RoadPropConfig everything = Everything();
            StringBuilder report = new StringBuilder("[ASL] Override probe armed. Edit these roads ")
                .Append("(upgrade, replace, split, merge), then press the button again. IDs are index:version.");
            int rows = 0;
            foreach (Entity entity in targets)
            {
                bool node = EntityManager.HasComponent<Game.Net.Node>(entity);
                Entity prefab = EntityManager.GetComponentData<PrefabRef>(entity).m_Prefab;
                m_Probe.Add(new ProbeTarget
                {
                    m_Entity = entity,
                    m_Prefab = prefab,
                    m_Node = node,
                    m_Position = PositionOf(entity, node),
                });
                EntityManager.AddComponentData(entity, new RoadProbeTag { m_Original = entity.Index });
                if (rows++ >= kProbeMaxRows)
                {
                    continue;
                }

                report.Append("\n  ").Append(node ? "node " : "segment ").Append(Id(entity)).Append(' ')
                    .Append(m_Prefabs.GetPrefabName(prefab));
                AppendProps(report, entity, classifier, everything);
                AppendMarkings(report, entity, markings);
            }

            LogUtils.Info(report.ToString());
        }

        private void AppendProps(StringBuilder report, Entity road, RoadPropClassifier classifier, RoadPropConfig everything)
        {
            if (!EntityManager.HasBuffer<Game.Objects.SubObject>(road))
            {
                return;
            }

            DynamicBuffer<Game.Objects.SubObject> objects = EntityManager.GetBuffer<Game.Objects.SubObject>(road, true);
            for (int i = 0; i < objects.Length; i++)
            {
                Entity prop = objects[i].m_SubObject;
                if (!EntityManager.HasComponent<PrefabRef>(prop))
                {
                    continue;
                }

                Entity prefab = EntityManager.GetComponentData<PrefabRef>(prop).m_Prefab;
                PropInfo info = classifier.Classify(prop, everything);
                if (info.m_Category == PropCategory.None && !EntityManager.HasComponent<TrafficSignData>(prefab))
                {
                    continue;
                }

                string kind = info.m_Category == PropCategory.None ? "Sign" : info.m_Category.ToString();
                report.Append("\n    ").Append(kind).Append(' ').Append(Id(prop)).Append(' ')
                    .Append(m_Prefabs.GetPrefabName(prefab));
            }
        }

        private void AppendMarkings(StringBuilder report, Entity road, HashSet<Entity> markings)
        {
            if (!EntityManager.HasBuffer<Game.Net.SubLane>(road))
            {
                return;
            }

            const Game.Net.CarLaneFlags control = Game.Net.CarLaneFlags.Stop | Game.Net.CarLaneFlags.Yield |
                Game.Net.CarLaneFlags.TrafficLights | Game.Net.CarLaneFlags.LevelCrossing;
            Game.Net.CarLaneFlags seen = 0;
            DynamicBuffer<Game.Net.SubLane> lanes = EntityManager.GetBuffer<Game.Net.SubLane>(road, true);
            for (int i = 0; i < lanes.Length; i++)
            {
                Entity lane = lanes[i].m_SubLane;
                if (EntityManager.HasComponent<Game.Net.CarLane>(lane))
                {
                    seen |= EntityManager.GetComponentData<Game.Net.CarLane>(lane).m_Flags & control;
                }

                if (EntityManager.HasComponent<PrefabRef>(lane))
                {
                    Entity prefab = EntityManager.GetComponentData<PrefabRef>(lane).m_Prefab;
                    if (markings.Contains(prefab))
                    {
                        report.Append("\n    Line ").Append(Id(lane)).Append(' ').Append(m_Prefabs.GetPrefabName(prefab));
                    }
                }
            }

            if (seen != 0)
            {
                report.Append("\n    carLaneControl=[").Append(seen).Append(']');
            }
        }

        private void CompareProbe()
        {
            StringBuilder report = new StringBuilder("[ASL] Override probe result");
            for (int i = 0; i < m_Probe.Count && i < kProbeMaxRows; i++)
            {
                ProbeTarget target = m_Probe[i];
                Entity entity = target.m_Entity;
                bool alive = EntityManager.Exists(entity) && !EntityManager.HasComponent<Deleted>(entity);
                report.Append("\n  ").Append(target.m_Node ? "node " : "segment ").Append(Id(entity));
                if (alive)
                {
                    Entity prefab = EntityManager.GetComponentData<PrefabRef>(entity).m_Prefab;
                    if (EntityManager.HasComponent<RoadPropOverride>(entity))
                    {
                        RoadPropOverride manual = EntityManager.GetComponentData<RoadPropOverride>(entity);
                        report.Append($" override={manual.m_Hydrants}/{manual.m_ElectricalBoxes}/{manual.m_StreetLamps}");
                    }

                    report.Append($" kept tag={EntityManager.HasComponent<RoadProbeTag>(entity)}")
                        .Append($" prefabChanged={prefab != target.m_Prefab}")
                        .Append($" movedMeters={math.distance(PositionOf(entity, target.m_Node), target.m_Position):0.#}");
                    continue;
                }

                report.Append(" removed; now nearby:");
                using NativeArray<Entity> current =
                    (target.m_Node ? m_Nodes : m_Edges).ToEntityArray(Allocator.Temp);
                float range = target.m_Node ? kNearbyNodeMeters : kNearbyEdgeMeters;
                foreach (Entity other in current)
                {
                    if (math.distance(PositionOf(other, target.m_Node), target.m_Position) <= range)
                    {
                        report.Append(' ').Append(Id(other))
                            .Append(EntityManager.HasComponent<RoadProbeTag>(other) ? "(tagged)" : "(untagged)");
                    }
                }
            }

            using (NativeArray<Entity> tagged = m_Tagged.ToEntityArray(Allocator.Temp))
            {
                report.Append("\n  entities still tagged: ").Append(tagged.Length);
                for (int i = 0; i < tagged.Length && i < kProbeMaxRows; i++)
                {
                    int original = EntityManager.GetComponentData<RoadProbeTag>(tagged[i]).m_Original;
                    report.Append("\n    ").Append(Id(tagged[i])).Append(" from index ").Append(original);
                }
            }

            EntityManager.RemoveComponent<RoadProbeTag>(m_Tagged);
            m_Probe.Clear();
            LogUtils.Info(report.ToString());
        }

#if DEBUG || ASL_PERF_TEST
        // Test entry point until the selection UI exists: last selected segments and their
        // junction nodes step together through Default, Hide and Show.
        internal void CycleTestOverride()
        {
            IReadOnlyList<Entity>? selected =
                World.GetExistingSystemManaged<SegmentSpeedToolUISystem>()?.LastSelectedEdges;
            if (!m_GameLoaded || selected == null || selected.Count == 0)
            {
                LogUtils.Info("[ASL] Override test: select roads with the speed tool first.");
                return;
            }

            EntityManager.CompleteAllTrackedJobs();
            HashSet<Entity> targets = new HashSet<Entity>();
            PropVisibility next = PropVisibility.Hide;
            foreach (Entity edge in selected)
            {
                if (!EntityManager.Exists(edge) || !EntityManager.HasComponent<Game.Net.Edge>(edge))
                {
                    continue;
                }

                if (targets.Count == 0 && EntityManager.HasComponent<RoadPropOverride>(edge))
                {
                    next = EntityManager.GetComponentData<RoadPropOverride>(edge).m_Hydrants == PropVisibility.Hide
                        ? PropVisibility.Show : PropVisibility.Default;
                }

                Game.Net.Edge ends = EntityManager.GetComponentData<Game.Net.Edge>(edge);
                targets.Add(edge);
                targets.Add(ends.m_Start);
                targets.Add(ends.m_End);
            }

            int changed = 0;
            RoadPropOverride value = new RoadPropOverride
            {
                m_Hydrants = next,
                m_ElectricalBoxes = next,
                m_StreetLamps = next,
            };
            foreach (Entity target in targets)
            {
                if (SetOverride(target, value))
                {
                    changed++;
                }
            }

            LogUtils.Info($"[ASL] Override test: {next} on {changed} segments and junction nodes.");
        }
#endif

        private static RoadPropConfig Everything()
        {
            return new RoadPropConfig
            {
                m_Hydrants = true,
                m_ElectricalBoxes = true,
                m_LampClasses = RoadClass.Street | RoadClass.Small | RoadClass.Alley,
            };
        }

        private string OwnerKind(Entity entity)
        {
            if (!EntityManager.HasComponent<Owner>(entity))
            {
                return "none";
            }

            Entity owner = EntityManager.GetComponentData<Owner>(entity).m_Owner;
            return EntityManager.HasComponent<Game.Net.Edge>(owner) ? "segment"
                : EntityManager.HasComponent<Game.Net.Node>(owner) ? "junctionNode" : "other";
        }

        private float3 PositionOf(Entity entity, bool node)
        {
            return node
                ? EntityManager.GetComponentData<Game.Net.Node>(entity).m_Position
                : MathUtils.Position(EntityManager.GetComponentData<Game.Net.Curve>(entity).m_Bezier, 0.5f);
        }
    }
}
