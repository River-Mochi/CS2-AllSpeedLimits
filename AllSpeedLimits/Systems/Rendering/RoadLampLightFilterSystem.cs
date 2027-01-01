// <copyright file="RoadLampLightFilterSystem.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// Purpose: Switches off the rendered light of hidden road lamps. Lights are drawn separately
// from the lamp mesh: vanilla writes an effect's intensity only when the effect changes, and
// this job zeroes it straight afterwards, before LightCullingSystem reads it.

using Game;
using Game.Effects;
using Unity.Burst;
using Unity.Collections;
#if ASL_PERF_TEST
using System.Diagnostics;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Profiling.LowLevel.Unsafe;
#endif
using Unity.Entities;
using Unity.Jobs;
using UnityEngine.Scripting;

namespace RoadRailSpeeds.Systems
{
    [Preserve]
    public partial class RoadLampLightFilterSystem : GameSystemBase
    {
        private const int kBatchSize = 64;

        private EffectControlSystem m_Effects = null!;
        private JobHandle m_FilterHandle;

        // Set by the controller, which is also the only thing that enables this system.
        internal RoadPropVisibilitySystem Controller { get; set; } = null!;
#if ASL_PERF_TEST
        internal PerfCounters Perf { get; private set; } = null!;
#endif

        [Preserve]
        protected override void OnCreate()
        {
            base.OnCreate();
            m_Effects = World.GetOrCreateSystemManaged<EffectControlSystem>();
#if ASL_PERF_TEST
            Perf = new PerfCounters();
#endif
            Enabled = false;
        }

        [Preserve]
        protected override void OnDestroy()
        {
            CompleteJobs();
#if ASL_PERF_TEST
            Perf.Dispose();
#endif
            base.OnDestroy();
        }

        internal void CompleteJobs()
        {
            m_FilterHandle.Complete();
        }

        [Preserve]
        protected override void OnUpdate()
        {
#if ASL_PERF_TEST
            long started = Stopwatch.GetTimestamp();
#endif
            NativeList<EnabledEffectData> effects =
                m_Effects.GetEnabledData(false, out JobHandle effectDependencies);

            LightJob job = new LightJob
            {
                m_Config = Controller.AppliedConfig,
                m_Classifier = Controller.CreateClassifier(this),
                m_Data = effects,
#if ASL_PERF_TEST
                m_Perf = Perf.Data,
#endif
            };

            JobHandle dependencies = JobHandle.CombineDependencies(Dependency, effectDependencies, m_FilterHandle);
            m_FilterHandle = job.Schedule(effects, kBatchSize, dependencies);
            m_Effects.AddEnabledDataWriter(m_FilterHandle);
            Dependency = m_FilterHandle;
#if ASL_PERF_TEST
            Perf.RecordSchedule(Stopwatch.GetTimestamp() - started, m_FilterHandle);
#endif
        }

        [BurstCompile]
        private struct LightJob : IJobParallelForDefer
        {
            // Same gate as vanilla EffectTransformSystem: only these can have a fresh intensity.
            private const EnabledEffectFlags kChanged = EnabledEffectFlags.EnabledUpdated |
                EnabledEffectFlags.DynamicTransform | EnabledEffectFlags.OwnerUpdated;

            public RoadPropConfig m_Config;
            public RoadPropClassifier m_Classifier;

            [NativeDisableParallelForRestriction] public NativeList<EnabledEffectData> m_Data;

#if ASL_PERF_TEST
            [NativeDisableParallelForRestriction] public NativeArray<long> m_Perf;
#pragma warning disable CS0649 // Assigned by the job system.
            [NativeSetThreadIndex] private int m_ThreadIndex;
#pragma warning restore CS0649

            public void Execute(int index)
            {
                long started = ProfilerUnsafeUtility.Timestamp;
                Filter(index);
                PerfCounters.Add(m_Perf, m_ThreadIndex, PerfCounters.kEntries, 1);
                PerfCounters.Add(m_Perf, m_ThreadIndex, PerfCounters.kExecuteTicks,
                    ProfilerUnsafeUtility.Timestamp - started);
            }
#else
            public void Execute(int index)
            {
                Filter(index);
            }
#endif

            private void Filter(int index)
            {
                // By reference, as vanilla EffectTransformSystem does: most entries leave early.
                ref EnabledEffectData effect = ref m_Data.ElementAt(index);
                if ((effect.m_Flags & (EnabledEffectFlags.IsEnabled | EnabledEffectFlags.IsLight)) !=
                        (EnabledEffectFlags.IsEnabled | EnabledEffectFlags.IsLight) ||
                    (effect.m_Flags & kChanged) == 0)
                {
                    return;
                }

#if ASL_PERF_TEST
                PerfCounters.Add(m_Perf, m_ThreadIndex, PerfCounters.kGated, 1);
#endif
                if (!m_Classifier.IsSecondary(effect.m_Owner))
                {
                    return;
                }

                PropInfo info = m_Classifier.Classify(effect.m_Owner, m_Config);
                if (info.m_Category != PropCategory.StreetLamp)
                {
                    return;
                }

#if ASL_PERF_TEST
                PerfCounters.Add(m_Perf, m_ThreadIndex, PerfCounters.kCandidates + (int)info.m_Category, 1);
#endif
                if (!m_Config.Hides(info))
                {
                    return;
                }

                effect.m_Intensity = 0f;
#if ASL_PERF_TEST
                PerfCounters.Add(m_Perf, m_ThreadIndex, PerfCounters.kFiltered + (int)info.m_Category, 1);
#endif
            }
        }
    }
}
