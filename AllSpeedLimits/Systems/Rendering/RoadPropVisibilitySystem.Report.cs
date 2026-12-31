// <copyright file="RoadPropVisibilitySystem.Report.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// Purpose: One-time roadside diagnostics report, run only from the Options Debug button.

using System;
using System.Collections.Generic;
using System.Text;
using CS2Shared.RiverMochi;
using Game;
using Game.Common;
using Game.Prefabs;
using Unity.Collections;
using Unity.Entities;

namespace RoadRailSpeeds.Systems
{
    public partial class RoadPropVisibilitySystem
    {
        private const int kSamplesPerGroup = 3;
        private const int kMaxRoadRows = 40;

        private EntityQuery m_AllObjects;

        private void CreateReportQueries()
        {
            m_AllObjects = SystemAPI.QueryBuilder()
                .WithAll<Game.Objects.Object, PrefabRef>()
                .WithNone<Deleted, Game.Tools.Temp>()
                .Build();
        }

        internal void LogReport()
        {
            if (!m_GameLoaded)
            {
                LogUtils.Info("[ASL] Roadside report: load a city first.");
                return;
            }

            // User-triggered one-shot pass, so waiting for running jobs is acceptable here.
            EntityManager.CompleteAllTrackedJobs();
            if (m_RoadClasses.IsEmpty)
            {
                BuildRoadClasses();
            }

            RoadPropClassifier classifier = CreateClassifier(this);
            Entity placeholder = Resolve("FireHydrant01 Placeholder");
            Dictionary<string, int> rows = new Dictionary<string, int>(StringComparer.Ordinal);
            Dictionary<Entity, int> roadLamps = new Dictionary<Entity, int>();
            Dictionary<int, int> samples = new Dictionary<int, int>();
            StringBuilder sampleText = new StringBuilder();
            int placeholderInstances = 0;
            int lampsWithChildren = 0;

            using (NativeArray<Entity> entities = m_AllObjects.ToEntityArray(Allocator.Temp))
            {
                foreach (Entity entity in entities)
                {
                    Entity prefab = EntityManager.GetComponentData<PrefabRef>(entity).m_Prefab;
                    if (prefab == placeholder && placeholder != Entity.Null)
                    {
                        placeholderInstances++;
                    }

                    PropInfo info = classifier.Classify(entity);
                    if (info.m_Category == PropCategory.None)
                    {
                        continue;
                    }

                    string row = $"{info.m_Category} {info.m_Ownership} {m_Prefabs.GetPrefabName(prefab)}";
                    rows.TryGetValue(row, out int count);
                    rows[row] = count + 1;

                    Entity owner = EntityManager.HasComponent<Owner>(entity)
                        ? EntityManager.GetComponentData<Owner>(entity).m_Owner
                        : Entity.Null;
                    if (info.m_Category == PropCategory.StreetLamp && info.m_Ownership == PropOwnership.Road)
                    {
                        if (EntityManager.HasBuffer<Game.Objects.SubObject>(entity) &&
                            EntityManager.GetBuffer<Game.Objects.SubObject>(entity, true).Length > 0)
                        {
                            lampsWithChildren++;
                        }

                        if (owner != Entity.Null && EntityManager.HasComponent<Game.Net.Edge>(owner))
                        {
                            Entity road = EntityManager.GetComponentData<PrefabRef>(owner).m_Prefab;
                            roadLamps.TryGetValue(road, out int lamps);
                            roadLamps[road] = lamps + 1;
                        }
                    }

                    int group = ((int)info.m_Category * 10) + (int)info.m_Ownership;
                    samples.TryGetValue(group, out int taken);
                    if (taken < kSamplesPerGroup)
                    {
                        samples[group] = taken + 1;
                        sampleText.Append("\n  ").Append(info.m_Category).Append(' ').Append(info.m_Ownership)
                            .Append(' ').Append(Id(entity)).Append(' ').Append(m_Prefabs.GetPrefabName(prefab));
                        if (owner != Entity.Null && EntityManager.HasComponent<PrefabRef>(owner))
                        {
                            sampleText.Append(" owner=").Append(Id(owner)).Append(' ')
                                .Append(m_Prefabs.GetPrefabName(EntityManager.GetComponentData<PrefabRef>(owner).m_Prefab));
                        }
                    }
                }
            }

            StringBuilder report = new StringBuilder();
            report.Append("[ASL] Roadside report (entity IDs are index:version)\n")
                .Append($"hidden settings: hydrants={AppliedConfig.m_Hydrants} boxes={AppliedConfig.m_ElectricalBoxes} ")
                .Append($"lamps={AppliedConfig.m_Lamps} initialTotal={InitialAffectedCount}\n")
                .Append($"prefabs found: EU hydrant={m_PropPrefabs.m_EuHydrant != Entity.Null} ")
                .Append($"NA hydrant={m_PropPrefabs.m_NaHydrant != Entity.Null} ")
                .Append($"box01={m_PropPrefabs.m_ElectricalBox01 != Entity.Null} ")
                .Append($"box02={m_PropPrefabs.m_ElectricalBox02 != Entity.Null}; ")
                .Append($"placeholder hydrant instances={placeholderInstances}; road lamps with child objects={lampsWithChildren}\n")
                .Append("counts by category, ownership, prefab:");
            List<string> keys = new List<string>(rows.Keys);
            keys.Sort(StringComparer.Ordinal);
            foreach (string key in keys)
            {
                report.Append("\n  ").Append(key).Append(" = ").Append(rows[key]);
            }

            report.Append("\nroad types with segment lamps (class, menu group, width):");
            int written = 0;
            foreach (KeyValuePair<Entity, int> pair in roadLamps)
            {
                if (written++ >= kMaxRoadRows || !EntityManager.HasComponent<NetGeometryData>(pair.Key))
                {
                    continue;
                }

                RoadClass roadClass = GetRoadClass(pair.Key, out string groupName);
                report.Append("\n  ").Append(m_Prefabs.GetPrefabName(pair.Key))
                    .Append(": ").Append(roadClass).Append(", ").Append(groupName).Append(", ")
                    .Append(EntityManager.GetComponentData<NetGeometryData>(pair.Key).m_DefaultWidth.ToString("0.#"))
                    .Append("m, lamps=").Append(pair.Value);
            }

            report.Append("\nsamples:").Append(sampleText);
            LogUtils.Info(report.ToString());
        }

        private static string Id(Entity entity)
        {
            return $"{entity.Index}:{entity.Version}";
        }
    }
}
