// <copyright file="RoadPropPerf.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// Purpose: Opt-in timing for the roadside prop filters (-p:ASLPerfTest=true).

#if ASL_PERF_TEST
using System;
using System.Diagnostics;
using CS2Shared.RiverMochi;
using Game;
using Game.Simulation;
using Unity.Collections;
using Unity.Jobs;
using Unity.Jobs.LowLevel.Unsafe;
using Unity.Mathematics;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine.Scripting;

namespace RoadRailSpeeds.Systems
{
    // Per-thread counters for one filter, read only after its job has finished by itself.
    internal sealed class PerfCounters : IDisposable
    {
        public const int kEntries = 0;
        public const int kExecuteTicks = 1;
        public const int kCandidates = 2; // + PropCategory
        public const int kFiltered = 6; // + PropCategory
        public const int kGated = 10; // light entries past the flag test
        public const int kBatches = 11; // batches with a timed start and end
        public const int kUntimed = 12; // entries in batches whose start was not seen
        public const int kCount = 13;
        private const int kStride = 16;

        // Two buffers: closing a window sends new jobs to the other one, so counts are never
        // carried between windows and nothing has to wait for a running job.
        private readonly NativeArray<long>[] m_Buffers = { Allocate(), Allocate() };
        private readonly JobHandle[] m_Handles = new JobHandle[2];
        private int m_Current;

        public NativeArray<long> Data => m_Buffers[m_Current];

        public readonly long[] Totals = new long[kCount];
        public int Frames;
        public long ScheduleTicks;

        private static NativeArray<long> Allocate()
        {
            return new NativeArray<long>(JobsUtility.ThreadIndexCount * kStride, Allocator.Persistent);
        }

        public static void Add(NativeArray<long> data, int thread, int slot, long value)
        {
            int offset = (thread * kStride) + slot;
            data[offset] = data[offset] + value;
        }

        public void RecordSchedule(long ticks, JobHandle handle)
        {
            Frames++;
            ScheduleTicks += ticks;
            m_Handles[m_Current] = handle;
        }

        // Call only after the previous closed window has been collected.
        public void Close()
        {
            m_Current = 1 - m_Current;
        }

        public bool ClosedReady => m_Handles[1 - m_Current].IsCompleted;

        // Moves the closed window into Totals. Requires ClosedReady.
        public void Collect()
        {
            int closed = 1 - m_Current;
            m_Handles[closed].Complete();
            NativeArray<long> data = m_Buffers[closed];
            Array.Clear(Totals, 0, Totals.Length);
            for (int offset = 0; offset < data.Length; offset += kStride)
            {
                for (int slot = 0; slot < kCount; slot++)
                {
                    Totals[slot] += data[offset + slot];
                    data[offset + slot] = 0;
                }
            }
        }

        public void Dispose()
        {
            m_Buffers[0].Dispose();
            m_Buffers[1].Dispose();
        }
    }

    // Job-local tallies. The clock is read twice per batch and shared memory is written once,
    // so the instrumentation does not add work to every entry.
    internal struct PerfBatch
    {
        private long m_Started;
        private int m_Entries;
        public int m_Gated;
        public int4 m_Candidates;
        public int4 m_Filtered;

        public void Begin(int index, int batchSize)
        {
            if (index % batchSize == 0)
            {
                m_Started = ProfilerUnsafeUtility.Timestamp;
            }
        }

        // Job ranges start on batch boundaries, so each batch is seen from first to last index.
        public void End(int index, int batchSize, int length, NativeArray<long> data, int thread)
        {
            m_Entries++;
            if (index % batchSize != batchSize - 1 && index != length - 1)
            {
                return;
            }

            if (m_Started != 0)
            {
                PerfCounters.Add(data, thread, PerfCounters.kExecuteTicks,
                    ProfilerUnsafeUtility.Timestamp - m_Started);
                PerfCounters.Add(data, thread, PerfCounters.kBatches, 1);
            }
            else
            {
                PerfCounters.Add(data, thread, PerfCounters.kUntimed, m_Entries);
            }

            PerfCounters.Add(data, thread, PerfCounters.kEntries, m_Entries);
            PerfCounters.Add(data, thread, PerfCounters.kGated, m_Gated);
            for (int category = 0; category < 4; category++)
            {
                PerfCounters.Add(data, thread, PerfCounters.kCandidates + category, m_Candidates[category]);
                PerfCounters.Add(data, thread, PerfCounters.kFiltered + category, m_Filtered[category]);
            }

            this = default;
        }
    }

    // Runs every frame in PERF builds only, so idle and enabled windows can be compared.
    [Preserve]
    public partial class RoadPropPerfSystem : GameSystemBase
    {
        private const float kWindowSeconds = 30f;

        private RoadPropVisibilitySystem m_Visibility = null!;
        private RoadPropRenderFilterSystem m_RenderFilter = null!;
        private RoadLampLightFilterSystem m_LightFilter = null!;
        private SimulationSystem m_Simulation = null!;
        private RoadPropConfig m_Config;
        private float m_Seconds;
        private float m_LongestFrame;
        private int m_Frames;
        private uint m_FirstSimulationFrame;
        private RoadLampRefreshSystem m_LampRefresh = null!;

        // A closed window waits here until its jobs have finished. A null header is discarded.
        private bool m_Closed;
        private string? m_Header;
        private int m_MeshJobs;
        private int m_LightJobs;
        private long m_MeshScheduleTicks;
        private long m_LightScheduleTicks;

        [Preserve]
        protected override void OnCreate()
        {
            base.OnCreate();
            m_Visibility = World.GetOrCreateSystemManaged<RoadPropVisibilitySystem>();
            m_RenderFilter = World.GetOrCreateSystemManaged<RoadPropRenderFilterSystem>();
            m_LightFilter = World.GetOrCreateSystemManaged<RoadLampLightFilterSystem>();
            m_Simulation = World.GetOrCreateSystemManaged<SimulationSystem>();
            m_LampRefresh = World.GetOrCreateSystemManaged<RoadLampRefreshSystem>();
        }

        [Preserve]
        protected override void OnUpdate()
        {
            if (Game.SceneFlow.GameManager.instance?.gameMode != GameMode.Game)
            {
                return;
            }

            if (m_Closed)
            {
                Report();
            }

            // A settings change discards the window so results are never mixed.
            bool changed = !m_Config.Equals(m_Visibility.AppliedConfig);
            if (changed || m_Frames == 0)
            {
                if (!m_Closed)
                {
                    CloseWindow(null);
                }

                return;
            }

            float delta = UnityEngine.Time.unscaledDeltaTime;
            m_Seconds += delta;
            m_LongestFrame = Math.Max(m_LongestFrame, delta);
            m_Frames++;
            if (m_Seconds < kWindowSeconds || m_Closed)
            {
                return;
            }

            CloseWindow($"[ASL-PERF] hydrants={m_Config.m_Hydrants} boxes={m_Config.m_ElectricalBoxes} " +
                $"lamps={m_Config.m_LampClasses} overrides={m_Config.m_HasOverrides} " +
                $"state={(m_Config.Any ? "enabled" : "idle")} seconds={m_Seconds:F1} " +
                $"avgFrameMs={m_Seconds * 1000f / (m_Frames - 1):F2} maxFrameMs={m_LongestFrame * 1000f:F1} " +
                $"simTicksPerSec={(m_Simulation.frameIndex - m_FirstSimulationFrame) / m_Seconds:F1} " +
                $"selectedSpeed={m_Simulation.selectedSpeed:0.#} " + m_LampRefresh.DescribePerf());
        }

        private void CloseWindow(string? header)
        {
            m_Header = header;
            m_Closed = true;
            m_MeshJobs = m_RenderFilter.Perf.Frames;
            m_LightJobs = m_LightFilter.Perf.Frames;
            m_MeshScheduleTicks = m_RenderFilter.Perf.ScheduleTicks;
            m_LightScheduleTicks = m_LightFilter.Perf.ScheduleTicks;
            m_RenderFilter.Perf.Close();
            m_LightFilter.Perf.Close();
            m_RenderFilter.Perf.Frames = m_LightFilter.Perf.Frames = 0;
            m_RenderFilter.Perf.ScheduleTicks = m_LightFilter.Perf.ScheduleTicks = 0;
            m_LampRefresh.ClearPerf();

            m_Config = m_Visibility.AppliedConfig;
            m_Seconds = 0f;
            m_LongestFrame = 0f;
            m_Frames = 1;
            m_FirstSimulationFrame = m_Simulation.frameIndex;
        }

        private void Report()
        {
            if (!m_RenderFilter.Perf.ClosedReady || !m_LightFilter.Perf.ClosedReady)
            {
                return;
            }

            m_RenderFilter.Perf.Collect();
            m_LightFilter.Perf.Collect();
            m_Closed = false;
            if (m_Header != null)
            {
                LogUtils.Info(m_Header + " " +
                    Describe("mesh", m_RenderFilter.Perf, m_MeshJobs, m_MeshScheduleTicks) + " " +
                    Describe("light", m_LightFilter.Perf, m_LightJobs, m_LightScheduleTicks));
            }
        }

        // Each timed batch includes about one clock read in its measured time.
        private static double ClockReadTicks()
        {
            const int reads = 10000;
            long first = ProfilerUnsafeUtility.Timestamp;
            long last = first;
            for (int i = 0; i < reads; i++)
            {
                last = ProfilerUnsafeUtility.Timestamp;
            }

            return (last - first) / (double)reads;
        }

        private static string Describe(string name, PerfCounters perf, int jobs, long scheduleTicks)
        {
            long[] total = perf.Totals;
            double tickNs = (double)ProfilerUnsafeUtility.TimestampToNanosecondsConversionRatio.Numerator /
                ProfilerUnsafeUtility.TimestampToNanosecondsConversionRatio.Denominator;
            string text = $"{name}[jobsScheduled={jobs} " +
                $"scheduleMs={scheduleTicks * 1000.0 / Stopwatch.Frequency:F3} " +
                $"executeWorkerMs={total[PerfCounters.kExecuteTicks] * tickNs / 1000000.0:F3} " +
                $"entries={total[PerfCounters.kEntries]} gated={total[PerfCounters.kGated]} " +
                $"timedBatches={total[PerfCounters.kBatches]} untimedEntries={total[PerfCounters.kUntimed]} " +
                $"clockOverheadMs~{total[PerfCounters.kBatches] * ClockReadTicks() * tickNs / 1000000.0:F3}";
            foreach (PropCategory category in new[] { PropCategory.Hydrant, PropCategory.ElectricalBox, PropCategory.StreetLamp })
            {
                text += $" {category}={total[PerfCounters.kCandidates + (int)category]}" +
                    $"/{total[PerfCounters.kFiltered + (int)category]}";
            }

            return text + " (candidates/filtered)]";
        }
    }
}
#endif
