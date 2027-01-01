// <copyright file="RoadPropVisibilitySystem.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// Purpose: Applies the saved road-generated prop settings: configures the two filters and
// redraws only the props whose visibility changes. Disabled again once that work is done.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using Colossal.Serialization.Entities;
using CS2Shared.RiverMochi;
using Game;
using Game.Common;
using Game.Prefabs;
using Unity.Burst;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using UnityEngine.Scripting;

namespace RoadRailSpeeds.Systems
{
    [Preserve]
    public partial class RoadPropVisibilitySystem : GameSystemBase
    {
        private const int kRefreshPerFrame = 512;

        // Exact vanilla alley prefab names (game 1.7). Custom narrow roads count as small roads.
        private static readonly HashSet<string> s_VanillaAlleys = new HashSet<string>(StringComparer.Ordinal)
        {
            "Alley",
            "Alley - Double Sided Parking",
            "Alley - Double Sided Parking Angled",
            "Alley Oneway",
            "Alley Oneway - Double Sided Parking",
            "Alley Oneway - Double Sided Parking Angled",
        };


        private readonly List<Entity> m_PendingRefresh = new List<Entity>();
        private int m_PendingIndex;
        private PrefabSystem m_Prefabs = null!;
        private RoadPropRenderFilterSystem m_RenderFilter = null!;
        private RoadLampLightFilterSystem m_LightFilter = null!;
        private RoadLampRefreshSystem m_LampRefresh = null!;
        private EntityQuery m_SecondaryProps;
        private EntityQuery m_RoadPrefabs;
        private NativeHashMap<Entity, byte> m_RoadClasses;
        private RoadPropPrefabs m_PropPrefabs;
        private bool m_GameLoaded;
        private int m_HydrantCount;
        private int m_BoxCount;
        private int m_LampCount;
#if ASL_PERF_TEST
        private double m_RedrawMs;
        private int m_RedrawFrames;
#endif

        internal RoadPropConfig AppliedConfig { get; private set; }

        internal int InitialAffectedCount => m_HydrantCount + m_BoxCount + m_LampCount;

        private int PendingCount => m_PendingRefresh.Count - m_PendingIndex;

        [Preserve]
        protected override void OnCreate()
        {
            base.OnCreate();
            m_Prefabs = World.GetOrCreateSystemManaged<PrefabSystem>();
            m_RenderFilter = World.GetOrCreateSystemManaged<RoadPropRenderFilterSystem>();
            m_LightFilter = World.GetOrCreateSystemManaged<RoadLampLightFilterSystem>();
            m_RenderFilter.Controller = this;
            m_LightFilter.Controller = this;
            m_LampRefresh = World.GetOrCreateSystemManaged<RoadLampRefreshSystem>();
            m_SecondaryProps = SystemAPI.QueryBuilder()
                .WithAll<Game.Objects.Object, Game.Objects.Secondary, Owner, PrefabRef>()
                .WithNone<Deleted>()
                .Build();
            m_RoadPrefabs = SystemAPI.QueryBuilder()
                .WithAll<RoadData, NetGeometryData, PrefabData>()
                .Build();
            m_RoadClasses = new NativeHashMap<Entity, byte>(256, Allocator.Persistent);
            CreateReportQueries();
            CreateOverrideQueries();
            Enabled = false;
        }

        [Preserve]
        protected override void OnDestroy()
        {
            CompleteFilterJobs();
            m_RoadClasses.Dispose();
            base.OnDestroy();
        }

        protected override void OnGamePreload(Purpose purpose, GameMode mode)
        {
            base.OnGamePreload(purpose, mode);

            // Settings persist; everything derived from the previous city is dropped.
            m_GameLoaded = false;
            Enabled = false;
            ResetState();
        }

        protected override void OnGameLoadingComplete(Purpose purpose, GameMode mode)
        {
            base.OnGameLoadingComplete(purpose, mode);
            m_GameLoaded = mode == GameMode.Game;
            if (!m_GameLoaded)
            {
                return;
            }

            m_PropPrefabs = new RoadPropPrefabs
            {
                m_EuHydrant = Resolve("EU_FireHydrant01"),
                m_NaHydrant = Resolve("NA_FireHydrant01"),
                m_ElectricalBox01 = Resolve("ElectricalBox01"),
                m_ElectricalBox02 = Resolve("ElectricalBox02"),
            };
            OverridesChanged(redraw: true);
            RequestRefresh();
        }

        internal void RequestRefresh()
        {
            Enabled = m_GameLoaded && (PendingCount > 0 || !ReadSettings().Equals(AppliedConfig));
        }

        [Preserve]
        protected override void OnUpdate()
        {
            try
            {
                RoadPropConfig next = ReadSettings();
                if (!next.Equals(AppliedConfig))
                {
                    if (next.SameCitywide(AppliedConfig))
                    {
                        // Only overrides changed; their props are already queued, so no city pass.
                        CompleteFilterJobs();
                        Configure(next);
                    }
                    else
                    {
                        Apply(next);
                    }
                }

                DrainRefresh(kRefreshPerFrame);
            }
            catch (Exception exception)
            {
                LogUtils.Error("[ASL] Road props: update failed; restoring all road furniture.", exception);
                RestoreEverything();
            }
            finally
            {
                // No ASL work between changes.
                Enabled = PendingCount > 0;
            }
        }

        // Mod unload and error path: stop filtering and rebuild all road furniture once.
        internal void RestoreEverything()
        {
            ResetState();
            EntityManager.AddComponent<BatchesUpdated>(m_SecondaryProps);
        }

        internal RoadPropClassifier CreateClassifier(ComponentSystemBase system)
        {
            return RoadPropClassifier.Create(system, m_PropPrefabs, m_RoadClasses);
        }

        private void ResetState()
        {
            m_RenderFilter.Enabled = false;
            m_LightFilter.Enabled = false;
            m_LampRefresh.Enabled = false;
            CompleteFilterJobs();
            AppliedConfig = default;
            m_Probe.Clear();
            m_HasOverrides = false;
            m_ManualHides = 0;
            m_OverrideCleanup.Enabled = false;
            m_RoadClasses.Clear();
            m_PendingRefresh.Clear();
            m_PendingIndex = 0;
            m_HydrantCount = m_BoxCount = m_LampCount = 0;
        }

        private void CompleteFilterJobs()
        {
            m_RenderFilter.CompleteJobs();
            m_LightFilter.CompleteJobs();
        }

        private RoadPropConfig ReadSettings()
        {
            SpeedLimitsSetting? settings = Mod.Settings;
            RoadClass lamps = RoadClass.None;
            if (settings?.HideStreetLamps == true)
            {
                if (settings.HideLampsAllStreets)
                {
                    lamps = RoadClass.Street | RoadClass.Small | RoadClass.Alley;
                }
                else
                {
                    if (settings.HideLampsAlleys) lamps |= RoadClass.Alley;
                    if (settings.HideLampsSmallRoads) lamps |= RoadClass.Small;
                }
            }

            return new RoadPropConfig
            {
                m_Hydrants = settings?.HideRoadHydrants == true,
                m_ElectricalBoxes = settings?.HideRoadElectricalBoxes == true,
                m_LampClasses = lamps,
                m_HasOverrides = m_HasOverrides,
                m_ManualHides = m_ManualHides,
            };
        }

        private Entity Resolve(string name)
        {
            if (m_Prefabs.TryGetPrefab(new PrefabID(nameof(StaticObjectPrefab), name), out PrefabBase prefab) &&
                m_Prefabs.TryGetEntity(prefab, out Entity entity))
            {
                return entity;
            }

            LogUtils.Warn($"[ASL] Road props: prefab {name} not found; it will stay visible.");
            return Entity.Null;
        }

        private void BuildRoadClasses()
        {
            m_RoadClasses.Clear();
            using NativeArray<Entity> prefabs = m_RoadPrefabs.ToEntityArray(Allocator.Temp);
            foreach (Entity prefab in prefabs)
            {
                m_RoadClasses.TryAdd(prefab, (byte)GetRoadClass(prefab, out _));
            }
        }

        // Small roads use the same group as the speed filters. Vanilla has no alley flag (its
        // "Alley" naming type also covers gravel and service roads), so alleys go by name.
        private RoadClass GetRoadClass(Entity prefab, out string groupName)
        {
            groupName = VanillaRoadGroups.GetGroupName(EntityManager, m_Prefabs, prefab);
            if (!m_Prefabs.TryGetPrefab(prefab, out PrefabBase prefabBase) || !(prefabBase is RoadPrefab road) ||
                IsHighway(prefab, road, groupName))
            {
                return RoadClass.Excluded;
            }

            if (road.isBuiltin && s_VanillaAlleys.Contains(road.name))
            {
                return RoadClass.Alley;
            }

            return groupName == VanillaRoadGroups.Small ? RoadClass.Small : RoadClass.Street;
        }

        private bool IsHighway(Entity prefab, RoadPrefab road, string groupName)
        {
            return VanillaRoadGroups.IsHighway(road, groupName) ||
                (EntityManager.GetComponentData<RoadData>(prefab).m_Flags & Game.Prefabs.RoadFlags.UseHighwayRules) != 0;
        }

        private void Apply(RoadPropConfig next)
        {
#if ASL_PERF_TEST
            long started = Stopwatch.GetTimestamp();
#endif
            RoadPropConfig previous = AppliedConfig;

            // The road class map may only change while no filter job is reading it.
            CompleteFilterJobs();
            EnsureRoadClasses(next);

            using NativeQueue<PropMatch> matches = new NativeQueue<PropMatch>(Allocator.TempJob);
            Dependency = new GatherJob
            {
                m_Entities = GetEntityTypeHandle(),
                m_Temp = GetComponentTypeHandle<Game.Tools.Temp>(true),
                m_Classifier = CreateClassifier(this),
                m_Previous = previous,
                m_Next = next,
                m_Wanted = new RoadPropConfig
                {
                    m_Hydrants = previous.m_Hydrants || next.m_Hydrants,
                    m_ElectricalBoxes = previous.m_ElectricalBoxes || next.m_ElectricalBoxes,
                    m_LampClasses = previous.m_LampClasses | next.m_LampClasses,
                    m_HasOverrides = next.m_HasOverrides,
                    m_ManualHides = (byte)(previous.m_ManualHides | next.m_ManualHides),
                },
                m_Matches = matches.AsParallelWriter(),
            }.ScheduleParallel(m_SecondaryProps, Dependency);
            Dependency.Complete(); // One-shot, only when a switch changes or a city loads.

            int hydrants = 0;
            int boxes = 0;
            int lamps = 0;
            int redraw = 0;
            while (matches.TryDequeue(out PropMatch match))
            {
                if (match.m_Countable != 0)
                {
                    if (match.m_Category == PropCategory.Hydrant) hydrants++;
                    else if (match.m_Category == PropCategory.ElectricalBox) boxes++;
                    else lamps++;
                }

                if (match.m_Redraw != 0)
                {
                    m_PendingRefresh.Add(match.m_Entity);
                    redraw++;
                }
            }

            // Counts are replaced only for the switch that changed; new roads never add to them.
            if (previous.m_Hydrants != next.m_Hydrants) m_HydrantCount = next.m_Hydrants ? hydrants : 0;
            if (previous.m_ElectricalBoxes != next.m_ElectricalBoxes) m_BoxCount = next.m_ElectricalBoxes ? boxes : 0;
            if (previous.m_LampClasses != next.m_LampClasses) m_LampCount = next.m_LampClasses != RoadClass.None ? lamps : 0;

            Configure(next);

            string message = $"[ASL] Road props: hydrants={next.m_Hydrants} boxes={next.m_ElectricalBoxes} " +
                $"lamps={next.m_LampClasses}; hidden now: hydrants={hydrants} boxes={boxes} lamps={lamps}; redraw={redraw}.";
#if ASL_PERF_TEST
            message += $" PERF classifyMs={ElapsedMs(started):F2}";
            m_RedrawMs = 0;
            m_RedrawFrames = 0;
#endif
            LogUtils.Info(message);
        }

        // Callers complete the filter jobs first: the road class map may be rebuilt here.
        private void Configure(RoadPropConfig next)
        {
            EnsureRoadClasses(next);
            AppliedConfig = next;
            m_RenderFilter.Enabled = next.Any;
            m_LightFilter.Enabled = next.LampsActive;
            m_LampRefresh.Enabled = next.LampsActive;
        }

        private void EnsureRoadClasses(RoadPropConfig next)
        {
            if (next.LampsActive && m_RoadClasses.IsEmpty)
            {
                BuildRoadClasses();
            }
        }

        private void DrainRefresh(int limit)
        {
            if (PendingCount == 0)
            {
                return;
            }

            long started = Stopwatch.GetTimestamp();
            using NativeList<Entity> batch = new NativeList<Entity>(Allocator.Temp);
            HashSet<Entity> seen = new HashSet<Entity>();
            int checkedCount = 0;
            while (PendingCount > 0 && checkedCount < limit)
            {
                Entity entity = m_PendingRefresh[m_PendingIndex++];
                checkedCount++;
                if (EntityManager.Exists(entity) && !EntityManager.HasComponent<Deleted>(entity) &&
                    !EntityManager.HasComponent<BatchesUpdated>(entity) && seen.Add(entity))
                {
                    batch.Add(entity);
                }

                if (ElapsedMs(started) >= 1.0)
                {
                    break;
                }
            }

            if (batch.Length > 0)
            {
                EntityManager.AddComponent<BatchesUpdated>(batch.AsArray());
            }

#if ASL_PERF_TEST
            m_RedrawMs += ElapsedMs(started);
            m_RedrawFrames++;
#endif
            if (PendingCount == 0)
            {
                m_PendingRefresh.Clear();
                m_PendingIndex = 0;
#if ASL_PERF_TEST
                LogUtils.Info($"[ASL-PERF] redraw tagging: mainThreadMs={m_RedrawMs:F2} frames={m_RedrawFrames}");
#endif
            }
        }

        private static double ElapsedMs(long started)
        {
            return (Stopwatch.GetTimestamp() - started) * 1000.0 / Stopwatch.Frequency;
        }

        private struct PropMatch
        {
            public Entity m_Entity;
            public PropCategory m_Category;
            public byte m_Countable;
            public byte m_Redraw;
        }

        [BurstCompile]
        private struct GatherJob : IJobChunk
        {
            [ReadOnly] public EntityTypeHandle m_Entities;
            [ReadOnly] public ComponentTypeHandle<Game.Tools.Temp> m_Temp;
            public RoadPropClassifier m_Classifier;
            public RoadPropConfig m_Previous;
            public RoadPropConfig m_Next;
            public RoadPropConfig m_Wanted;
            public NativeQueue<PropMatch>.ParallelWriter m_Matches;

            public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex,
                bool useEnabledMask, in v128 chunkEnabledMask)
            {
                NativeArray<Entity> entities = chunk.GetNativeArray(m_Entities);
                bool temporary = chunk.Has(ref m_Temp);
                for (int i = 0; i < entities.Length; i++)
                {
                    PropInfo info = m_Classifier.Classify(entities[i], m_Wanted);
                    bool was = m_Previous.Hides(info);
                    bool hidden = m_Next.Hides(info);
                    if (was || hidden)
                    {
                        m_Matches.Enqueue(new PropMatch
                        {
                            m_Entity = entities[i],
                            m_Category = info.m_Category,
                            // Initial citywide totals exclude previews and independently overridden props.
                            m_Countable = (byte)(hidden && !temporary &&
                                info.m_Override == RoadRailSpeeds.Components.PropVisibility.Default ? 1 : 0),
                            m_Redraw = (byte)(was != hidden ? 1 : 0),
                        });
                    }
                }
            }
        }
    }
}
