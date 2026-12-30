// <copyright file="HydrantVisibilityDebugSystem.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// Purpose: Debug-only controls and diagnostics for the hydrant visibility prototype.
//   Ctrl+Shift+F9  hide / restore road hydrants
//   Ctrl+Shift+F10 log hydrant counts and inspect the 5 hydrants nearest the camera pivot

#if DEBUG
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using Colossal.Serialization.Entities;
using CS2Shared.RiverMochi;
using Game;
using Game.Common;
using Game.Prefabs;
using Game.Rendering;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine.InputSystem;
using UnityEngine.Scripting;

namespace RoadRailSpeeds.Systems
{
    [Preserve]
    public partial class HydrantVisibilityDebugSystem : GameSystemBase
    {
        private const string kTag = "[ASL hydrant]";
        private const string kEuName = "EU_FireHydrant01";
        private const string kNaName = "NA_FireHydrant01";
        private const float kReportSeconds = 10f;
        private const int kInspectCount = 5;
        private const int kOwnerDepth = 4;

        private readonly long[] m_Totals = new long[HydrantFilterStats.kCount];
        private HydrantVisibilityFilterSystem m_Filter = null!;
        private PrefabSystem m_Prefabs = null!;
        private CameraUpdateSystem m_Camera = null!;
        private EntityQuery m_Objects;
        private EntityQuery m_SecondaryObjects;
        private bool m_GameLoaded;
        private float m_NextReport;

        [Preserve]
        protected override void OnCreate()
        {
            base.OnCreate();
            m_Filter = World.GetOrCreateSystemManaged<HydrantVisibilityFilterSystem>();
            m_Prefabs = World.GetOrCreateSystemManaged<PrefabSystem>();
            m_Camera = World.GetOrCreateSystemManaged<CameraUpdateSystem>();
            m_Objects = SystemAPI.QueryBuilder()
                .WithAll<Game.Objects.Object, PrefabRef>()
                .WithNone<Deleted, Game.Tools.Temp>()
                .Build();
            m_SecondaryObjects = SystemAPI.QueryBuilder()
                .WithAll<Game.Objects.Object, Game.Objects.Secondary, Owner, PrefabRef>()
                .WithNone<Deleted>()
                .Build();
        }

        protected override void OnGamePreload(Purpose purpose, GameMode mode)
        {
            base.OnGamePreload(purpose, mode);

            // Nothing is persisted: every city starts with hydrants visible.
            m_GameLoaded = false;
            m_Filter.Enabled = false;
            m_Filter.ResetStats();
        }

        protected override void OnGameLoadingComplete(Purpose purpose, GameMode mode)
        {
            base.OnGameLoadingComplete(purpose, mode);
            m_GameLoaded = mode == GameMode.Game;
            if (!m_GameLoaded)
            {
                return;
            }

            m_Filter.EuPrefab = Resolve(kEuName);
            m_Filter.NaPrefab = Resolve(kNaName);
            LogUtils.Info($"{kTag} prototype ready. {kEuName}={Describe(m_Filter.EuPrefab)} " +
                $"{kNaName}={Describe(m_Filter.NaPrefab)}. Ctrl+Shift+F9 toggle, Ctrl+Shift+F10 inspect.");
        }

        [Preserve]
        protected override void OnUpdate()
        {
            if (!m_GameLoaded)
            {
                return;
            }

            try
            {
                Keyboard? keyboard = Keyboard.current;
                if (keyboard != null && keyboard.ctrlKey.isPressed && keyboard.shiftKey.isPressed)
                {
                    if (keyboard.f9Key.wasPressedThisFrame)
                    {
                        SetHidden(!m_Filter.Enabled);
                    }
                    else if (keyboard.f10Key.wasPressedThisFrame)
                    {
                        Inspect();
                    }
                }

                if (m_Filter.Enabled && UnityEngine.Time.realtimeSinceStartup >= m_NextReport)
                {
                    Report("periodic");
                }
            }
            catch (Exception exception)
            {
                LogUtils.Error($"{kTag} Debug control failed; restoring hydrants.", exception);
                m_Filter.Enabled = false;
                m_GameLoaded = false;

                // Error path only: rebuild all road furniture once so nothing stays hidden.
                EntityManager.AddComponent<BatchesUpdated>(m_SecondaryObjects);
            }
        }

        private Entity Resolve(string name)
        {
            return m_Prefabs.TryGetPrefab(new PrefabID(nameof(StaticObjectPrefab), name), out PrefabBase prefab) &&
                m_Prefabs.TryGetEntity(prefab, out Entity entity)
                    ? entity
                    : Entity.Null;
        }

        private static string Describe(Entity entity)
        {
            return entity == Entity.Null ? "NOT FOUND" : $"{entity.Index}:{entity.Version}";
        }

        private void SetHidden(bool hide)
        {
            Stopwatch watch = Stopwatch.StartNew();
            EntityManager.CompleteAllTrackedJobs();
            if (!hide)
            {
                Report("final before restore");
            }

            m_Filter.ResetStats();
            Array.Clear(m_Totals, 0, m_Totals.Length);
            m_Filter.Enabled = hide;
            m_NextReport = UnityEngine.Time.realtimeSinceStartup + kReportSeconds;

            // One-shot, user-triggered pass. BatchesUpdated puts road hydrants back on the
            // change list this frame: the filter removes them, or vanilla rebuilds them.
            HydrantClassifier classifier = m_Filter.CreateClassifier();
            int[] counts = new int[5];
            using NativeList<Entity> road = new NativeList<Entity>(Allocator.Temp);
            using (NativeArray<Entity> entities = m_Objects.ToEntityArray(Allocator.Temp))
            {
                for (int i = 0; i < entities.Length; i++)
                {
                    HydrantKind kind = classifier.Classify(entities[i]);
                    counts[(int)kind]++;
                    if (kind == HydrantKind.Road)
                    {
                        road.Add(entities[i]);
                    }
                }
            }

            for (int i = 0; i < road.Length; i++)
            {
                if (!EntityManager.HasComponent<BatchesUpdated>(road[i]))
                {
                    EntityManager.AddComponent<BatchesUpdated>(road[i]);
                }
            }

            LogUtils.Info($"{kTag} {(hide ? "HIDE" : "RESTORE")}: {FormatCounts(counts)}; " +
                $"refreshed={road.Length}; one-shot Debug pass {watch.Elapsed.TotalMilliseconds:0.0} ms (includes job sync).");
        }

        private static string FormatCounts(int[] counts)
        {
            return $"road={counts[(int)HydrantKind.Road]} " +
                $"excluded[placed/not-Secondary={counts[(int)HydrantKind.NotSecondary]} " +
                $"building={counts[(int)HydrantKind.Building]} other={counts[(int)HydrantKind.OtherOwner]}]";
        }

        private void Report(string reason)
        {
            m_NextReport = UnityEngine.Time.realtimeSinceStartup + kReportSeconds;
            if (!m_Filter.TryHarvestStats(m_Totals))
            {
                return;
            }

            // Totals since the last toggle.
            int frames = math.max(1, m_Filter.ScheduledFrames);
            LogUtils.Info($"{kTag} {reason}: frames={m_Filter.ScheduledFrames} " +
                $"changeListEntries={m_Totals[HydrantFilterStats.kEntries]} " +
                $"(avg {(double)m_Totals[HydrantFilterStats.kEntries] / frames:0.0}/frame) " +
                $"filtered={m_Totals[HydrantFilterStats.kFiltered]} " +
                $"filteredNewlyCreated={m_Totals[HydrantFilterStats.kFilteredNew]} " +
                $"hydrantEntriesKept={m_Totals[HydrantFilterStats.kKept]}");
        }

        private void Inspect()
        {
            EntityManager.CompleteAllTrackedJobs();
            HydrantClassifier classifier = m_Filter.CreateClassifier();
            float3 pivot = m_Camera.activeCameraController != null
                ? (float3)m_Camera.activeCameraController.pivot
                : float3.zero;

            int[] counts = new int[5];
            List<(float distance, Entity entity, HydrantKind kind)> hydrants =
                new List<(float, Entity, HydrantKind)>();
            using (NativeArray<Entity> entities = m_Objects.ToEntityArray(Allocator.Temp))
            {
                for (int i = 0; i < entities.Length; i++)
                {
                    HydrantKind kind = classifier.Classify(entities[i]);
                    if (kind == HydrantKind.NotHydrant)
                    {
                        continue;
                    }

                    counts[(int)kind]++;
                    float distance = EntityManager.HasComponent<Game.Objects.Transform>(entities[i])
                        ? math.distance(pivot.xz, EntityManager.GetComponentData<Game.Objects.Transform>(entities[i]).m_Position.xz)
                        : float.MaxValue;
                    hydrants.Add((distance, entities[i], kind));
                }
            }

            hydrants.Sort((a, b) => a.distance.CompareTo(b.distance));

            StringBuilder text = new StringBuilder();
            text.Append(kTag).Append(" inspect: hiding=").Append(m_Filter.Enabled)
                .Append("; ").Append(FormatCounts(counts));
            for (int i = 0; i < math.min(kInspectCount, hydrants.Count); i++)
            {
                AppendHydrant(text, hydrants[i].entity, hydrants[i].kind, hydrants[i].distance);
            }

            LogUtils.Info(text.ToString());
            if (m_Filter.Enabled)
            {
                Report("on inspect");
            }
        }

        private void AppendHydrant(StringBuilder text, Entity entity, HydrantKind kind, float distance)
        {
            PrefabRef prefabRef = EntityManager.GetComponentData<PrefabRef>(entity);
            text.Append('\n').Append("  ").Append(entity.Index).Append(':').Append(entity.Version)
                .Append(' ').Append(m_Prefabs.GetPrefabName(prefabRef.m_Prefab))
                .Append(" kind=").Append(kind)
                .Append(" distance=").Append(distance.ToString("0.0"));

            // 0 while hidden means no render instances exist for this hydrant.
            if (EntityManager.HasBuffer<MeshBatch>(entity))
            {
                text.Append(" meshBatches=").Append(EntityManager.GetBuffer<MeshBatch>(entity, true).Length);
            }

            AppendComponents(text, entity);

            Entity current = entity;
            for (int depth = 1; depth <= kOwnerDepth; depth++)
            {
                if (!EntityManager.HasComponent<Owner>(current))
                {
                    break;
                }

                current = EntityManager.GetComponentData<Owner>(current).m_Owner;
                if (!EntityManager.Exists(current))
                {
                    break;
                }

                text.Append('\n').Append("    owner").Append(depth).Append(' ')
                    .Append(current.Index).Append(':').Append(current.Version);
                AppendComponents(text, current);
            }
        }

        private void AppendComponents(StringBuilder text, Entity entity)
        {
            using NativeArray<ComponentType> types = EntityManager.GetComponentTypes(entity, Allocator.Temp);
            text.Append(" [");
            for (int i = 0; i < types.Length; i++)
            {
                if (i > 0)
                {
                    text.Append(", ");
                }

                text.Append(types[i].GetManagedType()?.FullName ?? "?");
            }

            text.Append(']');
        }
    }
}
#endif
