// <copyright file="RoadMarkingVisibilitySystem.cs" company="River-Mochi">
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
using Game.Objects;
using Game.Prefabs;
using Game.Rendering;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using UnityEngine.Scripting;

namespace RoadRailSpeeds.Systems
{
    [Preserve]
    public partial class RoadMarkingVisibilitySystem : GameSystemBase
    {
        private PreCullingSystem m_Culling = null!;
        private PrefabSystem m_Prefabs = null!;
        private UpdateSystem m_Updates = null!;
        private EntityQuery m_Instances;
        private Entity m_PaintGroup;
        private bool m_HidePaint;
        private bool m_HideNames;

        [Preserve]
        protected override void OnCreate()
        {
            base.OnCreate();
            m_Culling = World.GetOrCreateSystemManaged<PreCullingSystem>();
            m_Prefabs = World.GetOrCreateSystemManaged<PrefabSystem>();
            m_Updates = World.GetOrCreateSystemManaged<UpdateSystem>();
            m_Instances = GetEntityQuery(ComponentType.ReadOnly<Secondary>(), ComponentType.ReadOnly<PrefabRef>(),
                ComponentType.Exclude<Deleted>(), ComponentType.Exclude<Game.Tools.Temp>());
        }

        protected override void OnGameLoadingComplete(Purpose purpose, GameMode mode)
        {
            base.OnGameLoadingComplete(purpose, mode);
            m_PaintGroup = Entity.Null;
            m_HidePaint = false;
            m_HideNames = false;
        }

        [Preserve]
        protected override void OnUpdate()
        {
            if (m_Updates.currentPhase == SystemUpdatePhase.PreCulling)
            {
                SetVisibility(Mod.Settings?.HideSpeedPaint == true, Mod.Settings?.HideStreetNameSigns == true);
                return;
            }

            if (!m_HidePaint && !m_HideNames)
            {
                return;
            }

            NativeList<PreCullingData> updates = m_Culling.GetUpdatedData(false, out JobHandle writers);
            FilterJob job = new FilterJob
            {
                Updates = updates,
                SecondaryObjects = GetComponentLookup<Secondary>(true),
                Prefabs = GetComponentLookup<PrefabRef>(true),
                Filter = GetFilter(m_HidePaint, m_HideNames)
            };
            Dependency = job.Schedule(JobHandle.CombineDependencies(Dependency, writers));
            m_Culling.AddCullingDataWriter(Dependency);
        }

        // A stationary camera may have no pending render updates. Invalidate matching
        // objects once on a toggle so the same view can both hide and restore them.
        internal void SetVisibility(bool hidePaint, bool hideNames)
        {
            bool paintChanged = hidePaint != m_HidePaint;
            bool namesChanged = hideNames != m_HideNames;
            if (!paintChanged && !namesChanged)
            {
                return;
            }

            if (hidePaint && paintChanged)
            {
                PrefabID id = new PrefabID(nameof(StaticObjectPrefab), "LaneMarkings Placeholder");
                if (m_Prefabs.TryGetPrefab(id, out PrefabBase prefab))
                {
                    m_Prefabs.TryGetEntity(prefab, out m_PaintGroup);
                }
            }

            m_HidePaint = hidePaint;
            m_HideNames = hideNames;
            SignFilter filter = GetFilter(paintChanged, namesChanged);
            Dependency.Complete();
            using NativeArray<Entity> instances = m_Instances.ToEntityArray(Allocator.Temp);
            using NativeArray<PrefabRef> prefabs = m_Instances.ToComponentDataArray<PrefabRef>(Allocator.Temp);
            using NativeList<Entity> redraw = new NativeList<Entity>(Allocator.Temp);
            int matched = 0;
            for (int i = 0; i < instances.Length; i++)
            {
                if (filter.Matches(prefabs[i].m_Prefab))
                {
                    matched++;
                    if (!EntityManager.HasComponent<BatchesUpdated>(instances[i]))
                    {
                        redraw.Add(instances[i]);
                    }
                }
            }

            if (redraw.Length > 0)
            {
                EntityManager.AddComponent<BatchesUpdated>(redraw.AsArray());
            }

            LogUtils.Info($"[ASL] Markings: hidePaint={hidePaint} hideStreetNames={hideNames} " +
                $"changed categories matched {matched} generated objects.");
        }

        private SignFilter GetFilter(bool paint, bool names)
        {
            return new SignFilter
            {
                Signs = GetComponentLookup<TrafficSignData>(true),
                Groups = GetBufferLookup<PlaceholderObjectElement>(true),
                PaintGroup = m_PaintGroup,
                SpeedMask = paint ? TrafficSignData.GetTypeMask(TrafficSignType.SpeedLimit) : 0u,
                StreetMask = names ? TrafficSignData.GetTypeMask(TrafficSignType.Street) : 0u
            };
        }

        private struct SignFilter
        {
            [ReadOnly] public ComponentLookup<TrafficSignData> Signs;
            [ReadOnly] public BufferLookup<PlaceholderObjectElement> Groups;
            public Entity PaintGroup;
            public uint SpeedMask;
            public uint StreetMask;

            public bool Matches(Entity prefab)
            {
                if (!Signs.TryGetComponent(prefab, out TrafficSignData sign))
                {
                    return false;
                }

                if (StreetMask != 0 && sign.m_TypeMask == StreetMask)
                {
                    return true;
                }

                if ((sign.m_TypeMask & SpeedMask) == 0 || PaintGroup == Entity.Null ||
                    !Groups.TryGetBuffer(PaintGroup, out DynamicBuffer<PlaceholderObjectElement> group))
                {
                    return false;
                }

                for (int i = 0; i < group.Length; i++)
                {
                    if (group[i].m_Object == prefab)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        [BurstCompile]
        private struct FilterJob : IJob
        {
            public NativeList<PreCullingData> Updates;
            [ReadOnly] public ComponentLookup<Secondary> SecondaryObjects;
            [ReadOnly] public ComponentLookup<PrefabRef> Prefabs;
            public SignFilter Filter;

            public void Execute()
            {
                for (int i = 0; i < Updates.Length; i++)
                {
                    PreCullingData entry = Updates[i];
                    if ((entry.m_Flags & PreCullingFlags.NearCamera) != 0 &&
                        SecondaryObjects.HasComponent(entry.m_Entity) &&
                        Prefabs.TryGetComponent(entry.m_Entity, out PrefabRef prefab) && Filter.Matches(prefab.m_Prefab))
                    {
                        entry.m_Flags &= ~PreCullingFlags.NearCamera;
                        entry.m_Flags |= PreCullingFlags.NearCameraUpdated;
                        Updates[i] = entry;
                    }
                }
            }
        }
    }
}
