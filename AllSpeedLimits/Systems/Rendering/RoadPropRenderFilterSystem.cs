// <copyright file="RoadPropRenderFilterSystem.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// Purpose: Hides road-generated props by clearing NearCamera on the culling system's
// transient change list before BatchInstanceSystem reads it. Nothing is saved; no prefab,
// object or simulation data changes. Idle (disabled) while every prop control is off.

using Game;
using Game.Common;
using Game.Rendering;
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
    public partial class RoadPropRenderFilterSystem : GameSystemBase
    {
        private const int kBatchSize = 64;

        private PreCullingSystem m_PreCulling = null!;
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
            m_PreCulling = World.GetOrCreateSystemManaged<PreCullingSystem>();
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
            NativeList<PreCullingData> updated =
                m_PreCulling.GetUpdatedData(false, out JobHandle cullingDependencies);

            FilterJob job = new FilterJob
            {
                m_Config = Controller.AppliedConfig,
                m_Classifier = Controller.CreateClassifier(this),
                m_Data = updated,
#if ASL_PERF_TEST
                m_Perf = Perf.Data,
#endif
            };

            JobHandle dependencies = JobHandle.CombineDependencies(Dependency, cullingDependencies, m_FilterHandle);
            m_FilterHandle = job.Schedule(updated, kBatchSize, dependencies);
            m_PreCulling.AddCullingDataWriter(m_FilterHandle);
            Dependency = m_FilterHandle;
#if ASL_PERF_TEST
            Perf.RecordSchedule(Stopwatch.GetTimestamp() - started, m_FilterHandle);
#endif
        }

        [BurstCompile]
        private struct FilterJob : IJobParallelForDefer
        {
            public RoadPropConfig m_Config;
            public RoadPropClassifier m_Classifier;

            // Each index only reads and writes its own element.
            [NativeDisableParallelForRestriction] public NativeList<PreCullingData> m_Data;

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
                PreCullingData item = m_Data[index];
                if ((item.m_Flags & PreCullingFlags.NearCamera) == 0 || !m_Classifier.IsSecondary(item.m_Entity))
                {
                    return;
                }

                PropInfo info = m_Classifier.Classify(item.m_Entity, m_Config);
#if ASL_PERF_TEST
                bool candidate = info.m_Category != PropCategory.None && info.m_Ownership == PropOwnership.Road;
                if (candidate)
                {
                    PerfCounters.Add(m_Perf, m_ThreadIndex, PerfCounters.kCandidates + (int)info.m_Category, 1);
                }
#endif
                if (!m_Config.Hides(info))
                {
                    return;
                }

                item.m_Flags &= ~PreCullingFlags.NearCamera;
                m_Data[index] = item;
#if ASL_PERF_TEST
                PerfCounters.Add(m_Perf, m_ThreadIndex, PerfCounters.kFiltered + (int)info.m_Category, 1);
#endif
            }
        }
    }
}
