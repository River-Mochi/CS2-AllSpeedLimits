// <copyright file="RoadPropVisibilitySystem.PlacementDump.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// Purpose: One-shot, read-only log of where vanilla put the props on the selected roads.

#if DEBUG || ASL_PERF_TEST
using System.Collections.Generic;
using System.Text;
using Colossal.Mathematics;
using CS2Shared.RiverMochi;
using Game.Common;
using Game.Net;
using Game.Prefabs;
using Unity.Entities;
using Unity.Mathematics;

namespace RoadRailSpeeds.Systems
{
    public partial class RoadPropVisibilitySystem
    {
        private const int kDumpMaxSegments = 6;
        private const int kDumpMaxProps = 240;

        // Button press only. Nothing here adds, removes or writes a component.
        internal void LogPlacementDump()
        {
            IReadOnlyList<Entity>? selected =
                World.GetExistingSystemManaged<SegmentSpeedToolUISystem>()?.LastSelectedEdges;
            if (!m_GameLoaded || selected == null || selected.Count == 0)
            {
                LogUtils.Info("[ASL] Prop placement dump: select roads with the speed tool first.");
                return;
            }

            EntityManager.CompleteAllTrackedJobs();
            if (m_RoadClasses.IsEmpty)
            {
                BuildRoadClasses();
            }

            List<Entity> segments = new List<Entity>();
            List<Entity> nodes = new List<Entity>();
            foreach (Entity edge in selected)
            {
                if (segments.Count == kDumpMaxSegments)
                {
                    break;
                }

                if (!IsOverrideTarget(edge) || !EntityManager.HasComponent<Edge>(edge) ||
                    !EntityManager.HasComponent<EdgeGeometry>(edge) || !EntityManager.HasComponent<Composition>(edge))
                {
                    continue;
                }

                segments.Add(edge);
                Edge ends = EntityManager.GetComponentData<Edge>(edge);
                if (!nodes.Contains(ends.m_Start)) nodes.Add(ends.m_Start);
                if (!nodes.Contains(ends.m_End)) nodes.Add(ends.m_End);
            }

            StringBuilder report = new StringBuilder("[ASL] Prop placement dump. segments=")
                .Append(segments.Count).Append('/').Append(selected.Count)
                .Append("\n  authoritative: ids, owner, prefab names, composition entries, prop transform.")
                .Append("\n  inferred: t, lateral, route, match, side.");
            RoadPropClassifier classifier = CreateClassifier(this);
            int props = 0;
            foreach (Entity segment in segments)
            {
                DumpSegment(report, segment, classifier, ref props);
            }

            foreach (Entity node in nodes)
            {
                DumpNode(report, node, classifier, ref props);
            }

            report.Append("\n  props logged=").Append(props)
                .Append(props >= kDumpMaxProps ? " (limit reached)" : string.Empty);
            LogUtils.Info(report.ToString());
        }

        private void DumpSegment(StringBuilder report, Entity segment, RoadPropClassifier classifier, ref int props)
        {
            Edge ends = EntityManager.GetComponentData<Edge>(segment);
            EdgeGeometry geometry = EntityManager.GetComponentData<EdgeGeometry>(segment);
            Composition composition = EntityManager.GetComponentData<Composition>(segment);
            float3 start = EntityManager.GetComponentData<Node>(ends.m_Start).m_Position;
            float3 end = EntityManager.GetComponentData<Node>(ends.m_End).m_Position;
            float2 direction = math.normalizesafe(end.xz - start.xz);
            report.Append("\n SEGMENT ").Append(Id(segment)).Append(' ').Append(PrefabName(segment))
                .Append(" startNode=").Append(Id(ends.m_Start)).Append(" endNode=").Append(Id(ends.m_End))
                .Append($" start=({start.x:0.0},{start.z:0.0}) end=({end.x:0.0},{end.z:0.0}) dirXZ=({direction.x:0.00},{direction.y:0.00})");
            AppendComposition(report, "edge", composition.m_Edge);

            List<Entity> owned = OwnedProps(segment, classifier, out List<PropInfo> infos);
            for (int p = 0; p < owned.Count; p++)
            {
                Entity prop = owned[p];
                if (props >= kDumpMaxProps)
                {
                    return;
                }

                float3 position = EntityManager.GetComponentData<Game.Objects.Transform>(prop).m_Position;
                AppendProp(report, prop, infos[p], position);
                props++;

                // Vanilla places a segment object at this parameter on Lerp(left, right, t).
                CrossSection(geometry, position, out float t, out float along, out float width);
                float compositionWidth = EntityManager.GetComponentData<NetCompositionData>(composition.m_Edge).m_Width;
                float lateral = (t - 0.5f) * compositionWidth;
                report.Append($" t={t:0.000} lateral={lateral:0.00} along={along:0.00} widthHere={width:0.0}")
                    .Append(" side=").Append(lateral < 0f ? "left" : "right");
                AppendMatch(report, prop, composition.m_Edge, segment, lateral);
            }
        }

        // Node props come from each arm's node composition and vanilla records no source arm.
        private void DumpNode(StringBuilder report, Entity node, RoadPropClassifier classifier, ref int props)
        {
            if (!EntityManager.Exists(node) || !EntityManager.HasBuffer<ConnectedEdge>(node))
            {
                return;
            }

            float3 center = EntityManager.GetComponentData<Node>(node).m_Position;
            report.Append("\n NODE ").Append(Id(node)).Append(' ').Append(PrefabName(node))
                .Append($" at=({center.x:0.0},{center.z:0.0})");
            List<Entity> arms = new List<Entity>();
            List<bool> atEnd = new List<bool>();
            DynamicBuffer<ConnectedEdge> connected = EntityManager.GetBuffer<ConnectedEdge>(node, true);
            for (int i = 0; i < connected.Length; i++)
            {
                Entity arm = connected[i].m_Edge;
                if (!EntityManager.HasComponent<Edge>(arm) || !EntityManager.HasComponent<Composition>(arm))
                {
                    continue;
                }

                Edge ends = EntityManager.GetComponentData<Edge>(arm);
                if (ends.m_Start != node && ends.m_End != node)
                {
                    report.Append("\n  passing edge (not an arm) ").Append(Id(arm));
                    continue;
                }

                arms.Add(arm);
                atEnd.Add(ends.m_End == node);
            }

            for (int i = 0; i < arms.Count; i++)
            {
                Composition composition = EntityManager.GetComponentData<Composition>(arms[i]);
                report.Append("\n  arm ").Append(Id(arms[i])).Append(' ').Append(PrefabName(arms[i]))
                    .Append(atEnd[i] ? " edge END here" : " edge START here");
                AppendComposition(report, "node", atEnd[i] ? composition.m_EndNode : composition.m_StartNode);
            }

            List<Entity> owned = OwnedProps(node, classifier, out List<PropInfo> infos);
            for (int p = 0; p < owned.Count; p++)
            {
                Entity prop = owned[p];
                if (props >= kDumpMaxProps)
                {
                    return;
                }

                float3 position = EntityManager.GetComponentData<Game.Objects.Transform>(prop).m_Position;
                AppendProp(report, prop, infos[p], position);
                props++;
                report.Append($" fromCenter={math.distance(position.xz, center.xz):0.00}");
                for (int i = 0; i < arms.Count; i++)
                {
                    Composition composition = EntityManager.GetComponentData<Composition>(arms[i]);
                    report.Append("\n      arm ").Append(Id(arms[i]));
                    AppendMatch(report, prop, atEnd[i] ? composition.m_EndNode : composition.m_StartNode, node, null);
                }
            }
        }

        private List<Entity> OwnedProps(Entity owner, RoadPropClassifier classifier, out List<PropInfo> infos)
        {
            List<Entity> result = new List<Entity>();
            infos = new List<PropInfo>();
            if (!EntityManager.HasBuffer<Game.Objects.SubObject>(owner))
            {
                return result;
            }

            RoadPropConfig everything = Everything();
            DynamicBuffer<Game.Objects.SubObject> objects = EntityManager.GetBuffer<Game.Objects.SubObject>(owner, true);
            for (int i = 0; i < objects.Length; i++)
            {
                Entity prop = objects[i].m_SubObject;
                if (!EntityManager.HasComponent<Owner>(prop) ||
                    EntityManager.GetComponentData<Owner>(prop).m_Owner != owner ||
                    !EntityManager.HasComponent<Game.Objects.Transform>(prop) ||
                    EntityManager.HasComponent<Deleted>(prop))
                {
                    continue;
                }

                PropInfo info = classifier.Classify(prop, everything);
                if (info.m_Category != PropCategory.None)
                {
                    result.Add(prop);
                    infos.Add(info);
                }
            }

            return result;
        }

        private void AppendProp(StringBuilder report, Entity prop, PropInfo info, float3 position)
        {
            report.Append("\n    PROP ").Append(Id(prop)).Append(' ').Append(PrefabName(prop))
                .Append(' ').Append(info.m_Category).Append('/').Append(info.m_Ownership)
                .Append(" secondary=").Append(EntityManager.HasComponent<Game.Objects.Secondary>(prop))
                .Append($" pos=({position.x:0.00},{position.y:0.00},{position.z:0.00})");
        }

        private void AppendComposition(StringBuilder report, string label, Entity composition)
        {
            NetCompositionData data = EntityManager.GetComponentData<NetCompositionData>(composition);
            report.Append("\n    ").Append(label).Append("Composition ").Append(Id(composition))
                .Append($" width={data.m_Width:0.00} middleOffset={data.m_MiddleOffset:0.00}")
                .Append($" general=[{data.m_Flags.m_General}] left=[{data.m_Flags.m_Left}] right=[{data.m_Flags.m_Right}]");
        }

        // route=composition when an entry names this prefab or a placeholder that spawns it.
        // lateral is null at nodes, where no single offset can be computed.
        private void AppendMatch(StringBuilder report, Entity prop, Entity composition, Entity owner, float? lateral)
        {
            Entity prefab = EntityManager.GetComponentData<PrefabRef>(prop).m_Prefab;
            int matches = 0;
            float best = float.MaxValue;
            string bestText = string.Empty;
            if (EntityManager.HasBuffer<NetCompositionObject>(composition))
            {
                DynamicBuffer<NetCompositionObject> entries = EntityManager.GetBuffer<NetCompositionObject>(composition, true);
                for (int i = 0; i < entries.Length; i++)
                {
                    NetCompositionObject entry = entries[i];
                    bool direct = entry.m_Prefab == prefab;
                    if (!direct && !Spawns(entry.m_Prefab, prefab))
                    {
                        continue;
                    }

                    matches++;
                    float expected = entry.m_Position.x + entry.m_Offset.x;
                    float error = lateral.HasValue ? math.abs(lateral.Value - expected) : 0f;
                    string text = $"entry[{i}] {m_Prefabs.GetPrefabName(entry.m_Prefab)}{(direct ? string.Empty : " (placeholder)")}" +
                        $" x={entry.m_Position.x:0.00} y={entry.m_Position.y:0.00} offsetX={entry.m_Offset.x:0.00}" +
                        $" spacing={entry.m_Spacing:0.0} median={(entry.m_Flags & SubObjectFlags.OnMedian) != 0} flags=[{entry.m_Flags}]";
                    if (!lateral.HasValue)
                    {
                        report.Append("\n        ").Append(text);
                    }
                    else if (error < best)
                    {
                        best = error;
                        bestText = text;
                    }
                }
            }

            if (matches == 0)
            {
                report.Append(" route=").Append(IsUtilityNodeObject(owner, prefab) ? "utilityLaneNode" : "notInComposition");
            }
            else
            {
                report.Append(" route=composition matches=").Append(matches);
                if (lateral.HasValue)
                {
                    report.Append($" error={best:0.00} ").Append(bestText);
                }
            }
        }

        private bool Spawns(Entity placeholder, Entity prefab)
        {
            if (!EntityManager.HasBuffer<PlaceholderObjectElement>(placeholder))
            {
                return false;
            }

            DynamicBuffer<PlaceholderObjectElement> options = EntityManager.GetBuffer<PlaceholderObjectElement>(placeholder, true);
            for (int i = 0; i < options.Length; i++)
            {
                if (options[i].m_Object == prefab)
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsUtilityNodeObject(Entity owner, Entity prefab)
        {
            if (!EntityManager.HasBuffer<Game.Net.SubLane>(owner))
            {
                return false;
            }

            DynamicBuffer<Game.Net.SubLane> lanes = EntityManager.GetBuffer<Game.Net.SubLane>(owner, true);
            for (int i = 0; i < lanes.Length; i++)
            {
                Entity lane = lanes[i].m_SubLane;
                if (!EntityManager.HasComponent<PrefabRef>(lane))
                {
                    continue;
                }

                Entity lanePrefab = EntityManager.GetComponentData<PrefabRef>(lane).m_Prefab;
                if (EntityManager.HasComponent<UtilityLaneData>(lanePrefab) &&
                    EntityManager.GetComponentData<UtilityLaneData>(lanePrefab).m_NodeObjectPrefab == prefab)
                {
                    return true;
                }
            }

            return false;
        }

        // Nearest point on each half's middle curve, then the prop's 0..1 position from left to right.
        private static void CrossSection(EdgeGeometry geometry, float3 position, out float t, out float along, out float width)
        {
            Bezier4x3 startMiddle = MathUtils.Lerp(geometry.m_Start.m_Left, geometry.m_Start.m_Right, 0.5f);
            Bezier4x3 endMiddle = MathUtils.Lerp(geometry.m_End.m_Left, geometry.m_End.m_Right, 0.5f);
            float startDistance = MathUtils.Distance(startMiddle.xz, position.xz, out float startAt);
            float endDistance = MathUtils.Distance(endMiddle.xz, position.xz, out float endAt);
            bool first = startDistance <= endDistance;
            Segment half = first ? geometry.m_Start : geometry.m_End;
            float at = first ? startAt : endAt;
            float2 left = MathUtils.Position(half.m_Left, at).xz;
            float2 across = MathUtils.Position(half.m_Right, at).xz - left;
            t = math.dot(position.xz - left, across) / math.max(1e-4f, math.lengthsq(across));
            along = (first ? at : 1f + at) * 0.5f; // 0 at start node, 1 at end node
            width = math.length(across);
        }

        private string PrefabName(Entity entity)
        {
            return EntityManager.HasComponent<PrefabRef>(entity)
                ? m_Prefabs.GetPrefabName(EntityManager.GetComponentData<PrefabRef>(entity).m_Prefab)
                : "?";
        }
    }
}
#endif
