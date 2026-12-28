// <copyright file="RoadsideRenderHideDiagnosticSystem.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

#if DEBUG
// Research only. Never ship this system.
// Ctrl+Shift+F9  : pick up to 5 road-owned props near the camera and hide them with ONE write.
// Ctrl+Shift+F10 : restore them.
// It then only observes (no further writes) and logs when vanilla changes the value.
// Observation completes render jobs on the main thread every frame, so do not measure performance here.

using Colossal.Rendering;
using Colossal.Serialization.Entities;
using CS2Shared.RiverMochi;
using Game;
using Game.Common;
using Game.Prefabs;
using Game.Rendering;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine.InputSystem;
using UnityEngine.Scripting;

namespace RoadRailSpeeds.Systems
{
    [Preserve]
    public partial class RoadsideRenderHideDiagnosticSystem : GameSystemBase
    {
        private const int kMaxTargets = 5;
        private const int kMaxLogLines = 100;
        private const string kTag = "[RenderHideDiag]";

        private static readonly string[] s_PrefabNames =
        {
            "EU_FireHydrant01", "NA_FireHydrant01", "ElectricalBox01", "ElectricalBox02",
        };

        private readonly Entity[] m_Targets = new Entity[kMaxTargets];
        private readonly string[] m_LastState = new string[kMaxTargets];
        private int m_TargetCount;
        private int m_LogLines;
        private int m_Frame;
        private PrefabSystem m_PrefabSystem = null!;
        private BatchManagerSystem m_BatchManagerSystem = null!;
        private PreCullingSystem m_PreCullingSystem = null!;
        private CameraUpdateSystem m_CameraUpdateSystem = null!;
        private EntityQuery m_CandidateQuery;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_PrefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
            m_BatchManagerSystem = World.GetOrCreateSystemManaged<BatchManagerSystem>();
            m_PreCullingSystem = World.GetOrCreateSystemManaged<PreCullingSystem>();
            m_CameraUpdateSystem = World.GetOrCreateSystemManaged<CameraUpdateSystem>();
            m_CandidateQuery = SystemAPI.QueryBuilder()
                .WithAll<Owner, PrefabRef, CullingInfo, MeshBatch, Game.Objects.Secondary, Game.Objects.Transform>()
                .WithNone<Deleted, Game.Tools.Temp, Game.Tools.Hidden>()
                .Build();
        }

        protected override void OnGamePreload(Purpose purpose, GameMode mode)
        {
            base.OnGamePreload(purpose, mode);

            // Entities from the previous city are invalid; nothing to restore.
            m_TargetCount = 0;
        }

        protected override void OnUpdate()
        {
            m_Frame++;
            Observe();

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.ctrlKey.isPressed || !keyboard.shiftKey.isPressed)
            {
                return;
            }

            if (keyboard.f9Key.wasPressedThisFrame)
            {
                Restore();
                SelectTargets();
                Write(true);
            }
            else if (keyboard.f10Key.wasPressedThisFrame)
            {
                Restore();
            }
        }

        private void SelectTargets()
        {
            m_LogLines = 0;
            m_TargetCount = 0;
            if (m_CameraUpdateSystem.activeViewer == null)
            {
                return;
            }

            float3 camera = m_CameraUpdateSystem.activeViewer.position;
            NativeHashSet<Entity> prefabs = new NativeHashSet<Entity>(s_PrefabNames.Length, Allocator.Temp);
            foreach (string name in s_PrefabNames)
            {
                if (m_PrefabSystem.TryGetPrefab(new PrefabID(nameof(StaticObjectPrefab), name), out PrefabBase prefab) &&
                    m_PrefabSystem.TryGetEntity(prefab, out Entity prefabEntity))
                {
                    prefabs.Add(prefabEntity);
                }
            }

            NativeArray<Entity> candidates = m_CandidateQuery.ToEntityArray(Allocator.Temp);
            float[] distances = new float[kMaxTargets];
            foreach (Entity entity in candidates)
            {
                // Only objects that currently have render instances.
                if (!prefabs.Contains(EntityManager.GetComponentData<PrefabRef>(entity).m_Prefab) ||
                    EntityManager.GetBuffer<MeshBatch>(entity, true).Length == 0 ||
                    !IsRoadOwned(EntityManager.GetComponentData<Owner>(entity).m_Owner))
                {
                    continue;
                }

                float distance = math.distancesq(camera, EntityManager.GetComponentData<Game.Objects.Transform>(entity).m_Position);
                int slot = m_TargetCount;
                while (slot > 0 && distances[slot - 1] > distance)
                {
                    slot--;
                }

                if (slot >= kMaxTargets)
                {
                    continue;
                }

                for (int i = math.min(m_TargetCount, kMaxTargets - 1); i > slot; i--)
                {
                    m_Targets[i] = m_Targets[i - 1];
                    distances[i] = distances[i - 1];
                }

                m_Targets[slot] = entity;
                distances[slot] = distance;
                m_TargetCount = math.min(m_TargetCount + 1, kMaxTargets);
            }

            for (int i = 0; i < m_TargetCount; i++)
            {
                m_LastState[i] = string.Empty;
                Log($"target {i} = {m_Targets[i]} distance={math.sqrt(distances[i]):F0}m");
            }

            if (m_TargetCount == 0)
            {
                Log("no road-owned target with render instances; move the camera closer and retry");
            }
        }

        private bool IsRoadOwned(Entity owner)
        {
            if (EntityManager.HasComponent<Game.Net.Road>(owner))
            {
                return true;
            }

            if (!EntityManager.HasBuffer<Game.Net.ConnectedEdge>(owner))
            {
                return false;
            }

            DynamicBuffer<Game.Net.ConnectedEdge> edges = EntityManager.GetBuffer<Game.Net.ConnectedEdge>(owner, true);
            for (int i = 0; i < edges.Length; i++)
            {
                if (EntityManager.HasComponent<Game.Net.Road>(edges[i].m_Edge))
                {
                    return true;
                }
            }

            return false;
        }

        private void Restore()
        {
            if (m_TargetCount == 0)
            {
                return;
            }

            // Targets outside the view have no instances, so there is nothing to write for them.
            Write(false);
            Log($"restored {m_TargetCount} target(s)");
            m_TargetCount = 0;
        }

        private void Write(bool hidden)
        {
            if (m_TargetCount == 0)
            {
                return;
            }

            NativeArray<Entity> targets = new NativeArray<Entity>(m_TargetCount, Allocator.TempJob);
            for (int i = 0; i < m_TargetCount; i++)
            {
                targets[i] = m_Targets[i];
            }

            NativeBatchInstances<CullingData, GroupData, BatchData, InstanceData> instances =
                m_BatchManagerSystem.GetNativeBatchInstances(false, out JobHandle instanceDependencies);

            WriteHiddenJob job = new WriteHiddenJob
            {
                Targets = targets,
                Hidden = hidden,
                MeshBatches = SystemAPI.GetBufferLookup<MeshBatch>(true),
                HiddenData = SystemAPI.GetComponentLookup<Game.Tools.Hidden>(true),
                Instances = instances.AsParallelInstanceWriter(),
            };

            // One single-threaded job owns all writes; no main-thread sync.
            JobHandle handle = job.Schedule(JobHandle.CombineDependencies(Dependency, instanceDependencies));
            m_BatchManagerSystem.AddNativeBatchInstancesWriter(handle);
            targets.Dispose(handle);
            Dependency = handle;
            Log($"frame {m_Frame}: scheduled one write hidden={hidden}");
        }

        private void Observe()
        {
            if (m_TargetCount == 0 || m_LogLines >= kMaxLogLines)
            {
                return;
            }

            NativeBatchInstances<CullingData, GroupData, BatchData, InstanceData> instances =
                m_BatchManagerSystem.GetNativeBatchInstances(true, out JobHandle instanceDependencies);
            instanceDependencies.Complete();
            NativeList<PreCullingData> culling = m_PreCullingSystem.GetCullingData(true, out JobHandle cullingDependencies);
            cullingDependencies.Complete();

            for (int i = 0; i < m_TargetCount; i++)
            {
                string state = Describe(m_Targets[i], instances, culling);
                if (state != m_LastState[i])
                {
                    m_LastState[i] = state;
                    Log($"frame {m_Frame}: target {i} {state}");
                }
            }
        }

        private string Describe(
            Entity entity,
            NativeBatchInstances<CullingData, GroupData, BatchData, InstanceData> instances,
            NativeList<PreCullingData> culling)
        {
            if (!EntityManager.Exists(entity) || !EntityManager.HasBuffer<MeshBatch>(entity))
            {
                return "gone (deleted or regenerated)";
            }

            DynamicBuffer<MeshBatch> batches = EntityManager.GetBuffer<MeshBatch>(entity, true);
            string values = string.Empty;
            for (int i = 0; i < batches.Length; i++)
            {
                MeshBatch batch = batches[i];
                if (batch.m_GroupIndex < 0 || batch.m_InstanceIndex < 0)
                {
                    continue;
                }

                CullingData data = instances.GetCullingData(batch.m_GroupIndex, batch.m_InstanceIndex);
                values += $" [g{batch.m_GroupIndex} i{batch.m_InstanceIndex} hidden={data.isHidden} lod={data.lodRange}]";
            }

            // Why did it change? These flags are what made vanilla revisit the object.
            PreCullingFlags flags = 0;
            CullingInfo info = EntityManager.GetComponentData<CullingInfo>(entity);
            if (info.m_CullingIndex > 0 && info.m_CullingIndex < culling.Length)
            {
                flags = culling[info.m_CullingIndex].m_Flags &
                    (PreCullingFlags.NearCamera | PreCullingFlags.NearCameraUpdated | PreCullingFlags.Updated |
                     PreCullingFlags.BatchesUpdated | PreCullingFlags.FadeContainer);
            }

            return $"instances={batches.Length}{values} flags={flags}";
        }

        private void Log(string message)
        {
            if (m_LogLines >= kMaxLogLines)
            {
                return;
            }

            m_LogLines++;
            LogUtils.Info($"{kTag} {message}{(m_LogLines == kMaxLogLines ? " (log limit reached)" : string.Empty)}");
        }

        [BurstCompile]
        private struct WriteHiddenJob : IJob
        {
            [ReadOnly]
            public NativeArray<Entity> Targets;

            [ReadOnly]
            public BufferLookup<MeshBatch> MeshBatches;

            [ReadOnly]
            public ComponentLookup<Game.Tools.Hidden> HiddenData;

            public bool Hidden;

            public NativeBatchInstances<CullingData, GroupData, BatchData, InstanceData>.ParallelInstanceWriter Instances;

            public void Execute()
            {
                for (int i = 0; i < Targets.Length; i++)
                {
                    Entity entity = Targets[i];

                    // Never un-hide something vanilla (a tool preview) is hiding.
                    if (!MeshBatches.TryGetBuffer(entity, out DynamicBuffer<MeshBatch> batches) ||
                        (!Hidden && HiddenData.HasComponent(entity)))
                    {
                        continue;
                    }

                    for (int j = 0; j < batches.Length; j++)
                    {
                        MeshBatch batch = batches[j];
                        if (batch.m_GroupIndex < 0 || batch.m_InstanceIndex < 0)
                        {
                            continue;
                        }

                        ref CullingData data = ref Instances.AccessCullingData(batch.m_GroupIndex, batch.m_InstanceIndex);
                        data.isHidden = Hidden;
                        if (Hidden)
                        {
                            data.lodRange = 0;
                        }
                    }
                }
            }
        }
    }
}
#endif
