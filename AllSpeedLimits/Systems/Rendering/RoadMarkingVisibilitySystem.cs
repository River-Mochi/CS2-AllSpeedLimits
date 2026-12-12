// <copyright file="RoadMarkingVisibilitySystem.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using Colossal.Serialization.Entities;
using CS2Shared.RiverMochi;
using Game;
using Game.Common;
using Game.Prefabs;
using Game.Rendering;
using Unity.Burst;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using UnityEngine.Scripting;

namespace RoadRailSpeeds.Systems
{
    [Preserve]
    public partial class RoadMarkingVisibilitySystem : GameSystemBase
    {
        // Experimental: vanilla BatchInstanceSystem supplies exactly one traffic-side
        // bit and requires all SubMesh flags to match. Requiring both excludes the
        // mesh in either traffic region without changing mesh indices or deleting it.
        // SubMesh is IEmptySerializable: these are runtime prefab flags, not save data.
        private const SubMeshFlags kHideFlags =
            SubMeshFlags.RequireLeftHandTraffic | SubMeshFlags.RequireRightHandTraffic;
        private const byte kPaint = 1;
        private const byte kStreet = 2;
        private const byte kRoadsideSpeed = 3;
        private const byte kHydrant = 4;
        private const byte kElectricalBox = 5;

        private PrefabSystem m_Prefabs = null!;
        private EntityQuery m_SignPrefabs;
        private EntityQuery m_Instances;
        private EntityQuery m_Spawnables;
        private readonly List<RemovedSidewalkChoice> m_RemovedChoices = new List<RemovedSidewalkChoice>();
        private readonly Dictionary<Entity, HiddenPrefab> m_Owned = new Dictionary<Entity, HiddenPrefab>();
        private const int kRefreshPerFrame = 256;
        private readonly List<Entity> m_PendingRefresh = new List<Entity>();
        private int m_PendingRefreshIndex;
        private int PendingRefreshCount => m_PendingRefresh.Count - m_PendingRefreshIndex;
        private bool m_GameLoaded;
        private bool m_HidePaint;
        private bool m_HideNames;
        private bool m_HideRoadsideSpeed;
        private bool m_HideHydrants;
        private bool m_HideElectricalBoxes;
        private bool m_LoggedSignCandidates;

        [Preserve]
        protected override void OnCreate()
        {
            base.OnCreate();
            m_Prefabs = World.GetOrCreateSystemManaged<PrefabSystem>();
            m_SignPrefabs = GetEntityQuery(
                ComponentType.ReadOnly<TrafficSignData>(), ComponentType.ReadOnly<Game.Prefabs.SubMesh>(),
                ComponentType.Exclude<Deleted>());
            // Prefab flags affect all instances using that exact prefab, including
            // manually placed instances and temporary previews, not just Secondary.
            m_Instances = GetEntityQuery(
                ComponentType.ReadOnly<Game.Objects.Object>(), ComponentType.ReadOnly<PrefabRef>(),
                ComponentType.ReadOnly<CullingInfo>(), ComponentType.ReadOnly<MeshBatch>(),
                ComponentType.Exclude<Deleted>());
            m_Spawnables = GetEntityQuery(ComponentType.ReadOnly<SpawnableObjectData>());
            CreatePropMaskQuery();
            Enabled = false;
        }

        protected override void OnGamePreload(Purpose purpose, GameMode mode)
        {
            base.OnGamePreload(purpose, mode);
            m_GameLoaded = false;
            Enabled = false;
            // A new city may reuse the prefab world. Restore our runtime changes
            // before it starts; new instances will build their render batches normally.
            RestoreAllBeforeLoad();
        }

        protected override void OnGameLoadingComplete(Purpose purpose, GameMode mode)
        {
            base.OnGameLoadingComplete(purpose, mode);
            m_GameLoaded = mode == GameMode.Game;
            RequestRefresh();
        }

        internal void RequestRefresh()
        {
            Enabled = m_GameLoaded &&
                (PendingRefreshCount > 0 || PendingPropMasks > 0 || m_HidePaint != (Mod.Settings?.HideSpeedPaint == true) ||
                 m_HideNames != (Mod.Settings?.HideStreetNameSigns == true) ||
                 m_HideRoadsideSpeed != (Mod.Settings?.HideRoadsideSpeedSigns == true) ||
                 m_HideHydrants != (Mod.Settings?.HideFireHydrants == true) ||
                 m_HideElectricalBoxes != (Mod.Settings?.HideElectricalBoxes == true));
        }

        [Preserve]
        protected override void OnUpdate()
        {
            try
            {
                SetVisibility(Mod.Settings?.HideSpeedPaint == true, Mod.Settings?.HideStreetNameSigns == true,
                    Mod.Settings?.HideRoadsideSpeedSigns == true, Mod.Settings?.HideFireHydrants == true,
                    Mod.Settings?.HideElectricalBoxes == true);
                DrainRefresh(kRefreshPerFrame);
            }
            catch (Exception exception)
            {
                LogUtils.Error("[ASL] Markings: update failed; attempting to restore modified prefab flags.", exception);
                try
                {
                    SetVisibility(false, false, false);
                }
                catch (Exception restoreException)
                {
                    LogUtils.Error("[ASL] Markings: rollback failed; reload the city before further testing.", restoreException);
                }
            }
            finally
            {
                // No ASL rendering job or city query between changes.
                Enabled = PendingRefreshCount > 0 || PendingPropMasks > 0;
            }
        }

        internal void SetVisibility(bool hidePaint, bool hideNames, bool hideRoadsideSpeed, bool hideHydrants = false, bool hideElectricalBoxes = false)
        {
            bool paintChanged = hidePaint != m_HidePaint;
            bool namesChanged = hideNames != m_HideNames;
            bool roadsideChanged = hideRoadsideSpeed != m_HideRoadsideSpeed;
            bool hydrantsChanged = hideHydrants != m_HideHydrants;
            bool boxesChanged = hideElectricalBoxes != m_HideElectricalBoxes;
            if (!paintChanged && !namesChanged && !roadsideChanged && !hydrantsChanged && !boxesChanged &&
                !((m_Owned.Count > 0 || m_RemovedChoices.Count > 0 || m_PropMasks.Count > 0 || PendingPropMasks > 0) && !hidePaint && !hideNames && !hideRoadsideSpeed && !hideHydrants && !hideElectricalBoxes))
            {
                return;
            }

            long start = Stopwatch.GetTimestamp();
            Dependency.Complete();
            long synced = Stopwatch.GetTimestamp();
            Dictionary<Entity, byte> changed = new Dictionary<Entity, byte>();
            int paintMeshes = 0;
            int streetMeshes = 0;
            int roadsideMeshes = 0;

            RestoreUnwanted(hidePaint, hideNames, hideRoadsideSpeed, hideHydrants, hideElectricalBoxes, changed, ref paintMeshes, ref streetMeshes, ref roadsideMeshes);
            if ((hidePaint && paintChanged) || (hideNames && namesChanged) || (hideRoadsideSpeed && roadsideChanged))
            {
                HidePrefabs(hidePaint && paintChanged, hideNames && namesChanged, hideRoadsideSpeed && roadsideChanged,
                    changed, ref paintMeshes, ref streetMeshes, ref roadsideMeshes);
            }

            if (hydrantsChanged || boxesChanged)
            {
                RestoreSidewalkChoices(false, false);
                SuppressSidewalkChoices(hideHydrants, hideElectricalBoxes);
                QueuePropMaskChanges(hideHydrants, hideElectricalBoxes);
            }

            m_HideHydrants = hideHydrants;
            m_HideElectricalBoxes = hideElectricalBoxes;
            m_HidePaint = hidePaint;
            m_HideNames = hideNames;
            m_HideRoadsideSpeed = hideRoadsideSpeed;
            long prefabsDone = Stopwatch.GetTimestamp();
            RefreshInstances(changed, out int scanned, out int paintInstances, out int streetInstances, out int roadsideInstances, out int hydrantInstances, out int boxInstances,
                out int redrawCount, out double gatherMs, out double markMs);

            World.GetExistingSystemManaged<SegmentSpeedToolUISystem>()?.PublishMarkingCounts(
                paintChanged ? (hidePaint ? paintInstances : -1) : (int?)null,
                namesChanged ? (hideNames ? streetInstances : -1) : (int?)null,
                roadsideChanged ? (hideRoadsideSpeed ? roadsideInstances : -1) : (int?)null,
                hydrantsChanged ? (hideHydrants ? 0 : -1) : (int?)null,
                boxesChanged ? (hideElectricalBoxes ? 0 : -1) : (int?)null);

            int paintPrefabs = 0;
            int streetPrefabs = 0;
            int roadsidePrefabs = 0;
            foreach (byte category in changed.Values)
            {
                if (category == kPaint) paintPrefabs++;
                else if (category == kStreet) streetPrefabs++;
                else if (category == kRoadsideSpeed) roadsidePrefabs++;
            }

            LogUtils.Info(string.Format(CultureInfo.InvariantCulture,
                "[ASL] Markings one-shot: hidePaint={0} hideStreetNames={1} " +
                "paintPrefabs={2} streetPrefabs={3} paintMeshes={4} streetMeshes={5} " +
                "scanned={6} paintInstances={7} streetInstances={8} redraw={9} " +
                "syncMs={10:F2} prefabMs={11:F2} gatherMs={12:F2} markMs={13:F2} totalMs={14:F2} hideRoadsideSpeed={15} roadsidePrefabs={16} roadsideMeshes={17} roadsideInstances={18} hideHydrants={19} hydrantInstances={20} hideElectricalBoxes={21} boxInstances={22}; refresh queued",
                hidePaint, hideNames, paintPrefabs, streetPrefabs, paintMeshes, streetMeshes,
                scanned, paintInstances, streetInstances, redrawCount, ElapsedMs(start, synced),
                ElapsedMs(synced, prefabsDone), gatherMs, markMs, ElapsedMs(start, Stopwatch.GetTimestamp()),
                hideRoadsideSpeed, roadsidePrefabs, roadsideMeshes, roadsideInstances,
                hideHydrants, hydrantInstances, hideElectricalBoxes, boxInstances));
        }

        // Experimental generation filter. The separate prop-mask probe edits only road-owned render state.
        private struct RemovedSidewalkChoice
        {
            internal Entity Placeholder;
            internal Entity Prefab;
            internal int Index;
            internal byte Category;
        }

        private const string kSidewalkGroup = "Sidewalk Prop Group";
        private const string kSidewalkPlaceholder = "Sidewalk Prop Placeholder";

        private void SuppressSidewalkChoices(bool hydrants, bool boxes)
        {
            if (!hydrants && !boxes) return;
            using NativeArray<Entity> candidates = m_Spawnables.ToEntityArray(Allocator.Temp);
            int removedHydrants = 0;
            int removedBoxes = 0;
            Entity selection = Entity.Null;
            int initialLength = -1;

            foreach (Entity entity in candidates)
            {
                // First check the confirmed group; avoid resolving meshes or authoring
                // components for thousands of unrelated spawnable prefabs.
                SpawnableObjectData data = EntityManager.GetComponentData<SpawnableObjectData>(entity);
                if (data.m_RandomizationGroup == Entity.Null ||
                    !m_Prefabs.TryGetPrefab(data.m_RandomizationGroup, out PrefabBase group) ||
                    !string.Equals(group.name, kSidewalkGroup, StringComparison.Ordinal) ||
                    !m_Prefabs.TryGetPrefab(entity, out StaticObjectPrefab prefab))
                    continue;

                string name = prefab.name;
                byte category = name.IndexOf("FireHydrant", StringComparison.OrdinalIgnoreCase) >= 0 ? kHydrant :
                    name.IndexOf("ElectricalBox", StringComparison.OrdinalIgnoreCase) >= 0 ? kElectricalBox : (byte)0;
                if (!(category == kHydrant && hydrants) && !(category == kElectricalBox && boxes)) continue;
                if (EntityManager.HasComponent<Deleted>(entity) ||
                    EntityManager.HasComponent<UtilityObjectData>(entity) ||
                    !EntityManager.HasBuffer<Game.Prefabs.SubMesh>(entity) ||
                    !IsNonDecalStaticPrefab(entity) ||
                    !prefab.TryGet<SpawnableObject>(out SpawnableObject spawnable))
                    continue;

                foreach (ObjectPrefab placeholder in spawnable.m_Placeholders)
                {
                    // Leave FireHydrant01 Placeholder and all building-specific
                    // placeholders untouched.
                    if (placeholder == null ||
                        !string.Equals(placeholder.name, kSidewalkPlaceholder, StringComparison.Ordinal) ||
                        !m_Prefabs.TryGetEntity(placeholder, out Entity placeholderEntity) ||
                        !EntityManager.HasBuffer<PlaceholderObjectElement>(placeholderEntity) ||
                        !EntityManager.HasComponent<PlaceholderObjectData>(placeholderEntity))
                        continue;

                    if (selection != Entity.Null && selection != placeholderEntity)
                    {
                        LogUtils.Warn("[ASL sidewalk] unexpected second sidewalk selection buffer; skipped");
                        continue;
                    }
                    DynamicBuffer<PlaceholderObjectElement> buffer =
                        EntityManager.GetBuffer<PlaceholderObjectElement>(placeholderEntity);
                    if (selection == Entity.Null)
                    {
                        selection = placeholderEntity;
                        initialLength = buffer.Length;
                    }

                    for (int i = buffer.Length - 1; i >= 0; i--)
                    {
                        if (buffer[i].m_Object != entity) continue;
                        // SecondaryObjectSystem.CreateSecondaryObject starts with zero
                        // total probability and returns if no candidates were selected.
                        // An empty buffer is intentional ONLY for this confirmed
                        // placeholder; do not remove the buffer component itself.
                        m_RemovedChoices.Add(new RemovedSidewalkChoice
                        {
                            Placeholder = placeholderEntity, Prefab = entity, Index = i, Category = category
                        });
                        buffer.RemoveAt(i);
                        if (category == kHydrant) removedHydrants++;
                        else removedBoxes++;
                        LogUtils.Info("[ASL sidewalk] suppressed candidate=" + name);
                    }
                }
            }

            if (selection == Entity.Null)
            {
                LogUtils.Warn("[ASL sidewalk] confirmed sidewalk selection not found; no changes applied");
                return;
            }

            DynamicBuffer<PlaceholderObjectElement> remaining =
                EntityManager.GetBuffer<PlaceholderObjectElement>(selection, true);
            LogUtils.Info("[ASL sidewalk] " + kSidewalkPlaceholder + ": before=" + initialLength +
                " after=" + remaining.Length + " hydrantsRemoved=" + removedHydrants +
                " boxesRemoved=" + removedBoxes + "; generation pool only");
            for (int i = 0; i < remaining.Length; i++)
            {
                if (m_Prefabs.TryGetPrefab(remaining[i].m_Object, out PrefabBase remainingPrefab))
                    LogUtils.Info("[ASL sidewalk] remaining candidate=" + remainingPrefab.name);
            }
        }

        private void RestoreSidewalkChoices(bool hydrants, bool boxes)
        {
            int restored = 0;
            Entity restoredPlaceholder = Entity.Null;
            for (int i = m_RemovedChoices.Count - 1; i >= 0; i--)
            {
                RemovedSidewalkChoice entry = m_RemovedChoices[i];
                if (entry.Category == kHydrant ? hydrants : boxes) continue;
                if (EntityManager.Exists(entry.Placeholder) && EntityManager.Exists(entry.Prefab) &&
                    EntityManager.HasBuffer<PlaceholderObjectElement>(entry.Placeholder))
                {
                    DynamicBuffer<PlaceholderObjectElement> buffer =
                        EntityManager.GetBuffer<PlaceholderObjectElement>(entry.Placeholder);
                    bool present = false;
                    for (int j = 0; j < buffer.Length; j++)
                        if (buffer[j].m_Object == entry.Prefab) { present = true; break; }
                    if (!present)
                    {
                        buffer.Insert(Math.Min(entry.Index, buffer.Length), new PlaceholderObjectElement(entry.Prefab));
                        restored++;
                        restoredPlaceholder = entry.Placeholder;
                    }
                }
                m_RemovedChoices.RemoveAt(i);
            }
            if (restored > 0)
            {
                LogUtils.Info("[ASL sidewalk] restored selection entries=" + restored);
                DynamicBuffer<PlaceholderObjectElement> buffer =
                    EntityManager.GetBuffer<PlaceholderObjectElement>(restoredPlaceholder, true);
                LogUtils.Info("[ASL sidewalk] restored pool length=" + buffer.Length);
                for (int i = 0; i < buffer.Length; i++)
                {
                    if (m_Prefabs.TryGetPrefab(buffer[i].m_Object, out PrefabBase prefab))
                        LogUtils.Info("[ASL sidewalk] restored pool candidate=" + prefab.name);
                }
            }
        }

        private void HidePrefabs(bool paint, bool names, bool roadsideSpeed, Dictionary<Entity, byte> changed,
            ref int paintMeshes, ref int streetMeshes, ref int roadsideMeshes)
        {
            HashSet<Entity> paintCandidates = new HashSet<Entity>();
            bool paintGroupFound = false;
            if (paint || roadsideSpeed)
            {
                PrefabID id = new PrefabID(nameof(StaticObjectPrefab), "LaneMarkings Placeholder");
                if (m_Prefabs.TryGetPrefab(id, out PrefabBase prefab) &&
                    m_Prefabs.TryGetEntity(prefab, out Entity group) &&
                    EntityManager.HasBuffer<PlaceholderObjectElement>(group))
                {
                    paintGroupFound = true;
                    DynamicBuffer<PlaceholderObjectElement> members = EntityManager.GetBuffer<PlaceholderObjectElement>(group, true);
                    for (int i = 0; i < members.Length; i++)
                    {
                        paintCandidates.Add(members[i].m_Object);
                    }
                }
                else
                {
                    LogUtils.Warn("[ASL] Markings: LaneMarkings Placeholder not found; speed paint and roadside sign classification skipped.");
                }
            }

            uint paintMask = TrafficSignData.GetTypeMask(TrafficSignType.SpeedLimit);
            uint streetMask = TrafficSignData.GetTypeMask(TrafficSignType.Street);
            uint parkingMask = TrafficSignData.GetTypeMask(TrafficSignType.Parking);
            // One-time prefab inventory for the new feature test and the ParkingControl investigation.
            bool logCandidates = roadsideSpeed && !m_LoggedSignCandidates;
            List<string>? parkingCandidates = logCandidates ? new List<string>() : null;
            List<string>? roadsideCandidates = logCandidates ? new List<string>() : null;
            using NativeArray<Entity> entities = m_SignPrefabs.ToEntityArray(Allocator.Temp);
            using NativeArray<TrafficSignData> signs = m_SignPrefabs.ToComponentDataArray<TrafficSignData>(Allocator.Temp);
            for (int i = 0; i < entities.Length; i++)
            {
                Entity entity = entities[i];
                uint mask = signs[i].m_TypeMask;
                if (parkingCandidates != null && (mask & parkingMask) != 0 &&
                    m_Prefabs.TryGetPrefab(entity, out PrefabBase parkingPrefab))
                {
                    parkingCandidates.Add(parkingPrefab.name);
                }
                byte category = 0;
                if (names && mask == streetMask)
                {
                    category = kStreet;
                    if (m_Prefabs.TryGetPrefab(entity, out PrefabBase streetPrefab)) LogUtils.Info("[ASL] Street name sign prefab: " + streetPrefab.name);
                }
                else if (paintGroupFound && mask == paintMask)
                {
                    if (paintCandidates.Contains(entity))
                    {
                        if (paint) category = kPaint;
                    }
                    else if (roadsideSpeed && IsNonDecalStaticPrefab(entity))
                    {
                        category = kRoadsideSpeed;
                        if (roadsideCandidates != null && m_Prefabs.TryGetPrefab(entity, out PrefabBase roadsidePrefab))
                        {
                            roadsideCandidates.Add(roadsidePrefab.name);
                        }
                    }
                }
                if (category == 0) continue;
                int count = HidePrefab(entity, category, changed);
                if (category == kPaint) paintMeshes += count;
                else if (category == kStreet) streetMeshes += count;
                else roadsideMeshes += count;
            }

            if (logCandidates)
            {
                m_LoggedSignCandidates = true;
                LogUtils.Info("[ASL] Markings prefab inventory: roadside speed signs: " +
                    string.Join(", ", roadsideCandidates!) + "; parking signs: " + string.Join(", ", parkingCandidates!));
            }
        }

        private int HidePrefab(Entity entity, byte category, Dictionary<Entity, byte> changed)
        {
            if (m_Owned.ContainsKey(entity)) return 0;
            DynamicBuffer<Game.Prefabs.SubMesh> meshes = EntityManager.GetBuffer<Game.Prefabs.SubMesh>(entity);
            List<MeshChange> original = new List<MeshChange>(meshes.Length);
            for (int j = 0; j < meshes.Length; j++)
            {
                Game.Prefabs.SubMesh mesh = meshes[j];
                SubMeshFlags added = kHideFlags & ~mesh.m_Flags;
                if (added != 0) original.Add(new MeshChange(j, mesh.m_SubMesh, added));
            }
            if (original.Count == 0) return 0;

            // Record ownership before writing so rollback can restore only our bits.
            m_Owned.Add(entity, new HiddenPrefab(category, original));
            foreach (MeshChange entry in original)
            {
                Game.Prefabs.SubMesh mesh = meshes[entry.Index];
                mesh.m_Flags |= entry.Added;
                meshes[entry.Index] = mesh;
            }
            changed[entity] = category;
            return original.Count;
        }

        // Only concrete static objects with real, non-decal meshes.
        private bool IsNonDecalStaticPrefab(Entity entity)
        {
            if (!m_Prefabs.TryGetPrefab(entity, out StaticObjectPrefab prefab) || prefab == null)
            {
                return false;
            }

            DynamicBuffer<Game.Prefabs.SubMesh> meshes = EntityManager.GetBuffer<Game.Prefabs.SubMesh>(entity, true);
            if (meshes.Length == 0)
            {
                return false;
            }

            for (int i = 0; i < meshes.Length; i++)
            {
                if (!EntityManager.HasComponent<MeshData>(meshes[i].m_SubMesh) ||
                    (EntityManager.GetComponentData<MeshData>(meshes[i].m_SubMesh).m_State & MeshFlags.Decal) != 0)
                {
                    return false;
                }
            }

            return true;
        }

        private void RestoreUnwanted(bool hidePaint, bool hideNames, bool hideRoadsideSpeed, bool hideHydrants, bool hideElectricalBoxes, Dictionary<Entity, byte> changed,
            ref int paintMeshes, ref int streetMeshes, ref int roadsideMeshes)
        {
            List<Entity> restored = new List<Entity>();
            foreach (KeyValuePair<Entity, HiddenPrefab> pair in m_Owned)
            {
                byte category = pair.Value.Category;
                if (category == kPaint ? hidePaint : category == kStreet ? hideNames : category == kRoadsideSpeed ? hideRoadsideSpeed : category == kHydrant ? hideHydrants : hideElectricalBoxes)
                {
                    continue;
                }

                int count = RestorePrefab(pair.Key, pair.Value);
                restored.Add(pair.Key);
                if (count == 0)
                {
                    continue;
                }

                changed[pair.Key] = category;
                if (category == kPaint) paintMeshes += count;
                else if (category == kStreet) streetMeshes += count;
                else if (category == kRoadsideSpeed) roadsideMeshes += count;
            }

            foreach (Entity entity in restored)
            {
                m_Owned.Remove(entity);
            }
        }

        private int RestorePrefab(Entity entity, HiddenPrefab state)
        {
            if (!EntityManager.Exists(entity) || !EntityManager.HasBuffer<Game.Prefabs.SubMesh>(entity))
            {
                return 0;
            }

            DynamicBuffer<Game.Prefabs.SubMesh> meshes = EntityManager.GetBuffer<Game.Prefabs.SubMesh>(entity);
            int restored = 0;
            foreach (MeshChange original in state.Meshes)
            {
                if (original.Index >= meshes.Length || meshes[original.Index].m_SubMesh != original.Mesh)
                {
                    LogUtils.Warn("[ASL] Markings: prefab mesh layout changed; skipped restoring that slot.");
                    continue;
                }

                Game.Prefabs.SubMesh mesh = meshes[original.Index];
                if ((mesh.m_Flags & original.Added) != 0)
                {
                    // Only undo bits added by ASL; preserve other runtime flag changes.
                    mesh.m_Flags &= ~original.Added;
                    meshes[original.Index] = mesh;
                    restored++;
                }
            }

            return restored;
        }

        private void RestoreAllBeforeLoad()
        {
            Dependency.Complete();
            RestoreSidewalkChoices(false, false);
            RestorePropMasksBeforeLoad();
            m_PendingRefresh.Clear();
            m_PendingRefreshIndex = 0;
            if (m_Owned.Count > 0)
            {
                Dependency.Complete();
                foreach (KeyValuePair<Entity, HiddenPrefab> pair in m_Owned)
                {
                    RestorePrefab(pair.Key, pair.Value);
                }

                m_Owned.Clear();
            }

            m_HidePaint = false;
            m_HideNames = false;
            m_HideRoadsideSpeed = false;
            m_LoggedSignCandidates = false;
            m_HideHydrants = false;
            m_HideElectricalBoxes = false;
            World.GetExistingSystemManaged<SegmentSpeedToolUISystem>()?.PublishMarkingCounts(-1, -1, -1, -1, -1);
        }

        private void RefreshInstances(Dictionary<Entity, byte> changed, out int scanned,
            out int paintInstances, out int streetInstances, out int roadsideInstances, out int hydrantInstances, out int boxInstances, out int redrawCount, out double gatherMs, out double markMs)
        {
            scanned = paintInstances = streetInstances = roadsideInstances = hydrantInstances = boxInstances = redrawCount = 0;
            gatherMs = markMs = 0;
            if (changed.Count == 0)
            {
                return;
            }

            long start = Stopwatch.GetTimestamp();
            scanned = m_Instances.CalculateEntityCount();
            using NativeParallelHashMap<Entity, byte> targets =
                new NativeParallelHashMap<Entity, byte>(changed.Count, Allocator.TempJob);
            foreach (KeyValuePair<Entity, byte> pair in changed)
            {
                targets.TryAdd(pair.Key, pair.Value);
            }

            // Queue only matching instances, not an array sized to the whole city.
            using NativeQueue<RefreshMatch> matches = new NativeQueue<RefreshMatch>(Allocator.TempJob);
            Dependency = new GatherRefreshJob
            {
                Entities = GetEntityTypeHandle(),
                Prefabs = GetComponentTypeHandle<PrefabRef>(true),
                BatchesUpdatedType = GetComponentTypeHandle<BatchesUpdated>(true),
                Targets = targets,
                Matches = matches.AsParallelWriter()
            }.ScheduleParallel(m_Instances, Dependency);
            Dependency.Complete();

            using NativeList<Entity> redraw = new NativeList<Entity>(Allocator.Temp);
            while (matches.TryDequeue(out RefreshMatch match))
            {
                if (match.Category == kPaint) paintInstances++;
                else if (match.Category == kStreet) streetInstances++;
                else if (match.Category == kRoadsideSpeed) roadsideInstances++;
                else if (match.Category == kHydrant) hydrantInstances++;
                else if (match.Category == kElectricalBox) boxInstances++;
                if (match.NeedsRedraw != 0)
                {
                    redraw.Add(match.Entity);
                }
            }

            long gathered = Stopwatch.GetTimestamp();
            redrawCount = redraw.Length;
            if (redrawCount > 0)
            {
                // One structural batch, before vanilla PreCullingSystem. Never mark
                // road owners Updated; only these render instances need new batches.
                for (int i = 0; i < redraw.Length; i++) m_PendingRefresh.Add(redraw[i]);
            }

            gatherMs = ElapsedMs(start, gathered);
            markMs = ElapsedMs(gathered, Stopwatch.GetTimestamp());
        }

        internal void DrainRefresh(int limit)
        {
            DrainPropMasks(limit == int.MaxValue ? int.MaxValue : kPropMasksPerFrame);
            if (PendingRefreshCount == 0) return;
            long start = Stopwatch.GetTimestamp();
            using NativeList<Entity> batch = new NativeList<Entity>(Allocator.Temp);
            HashSet<Entity> seen = new HashSet<Entity>();
            int checkedCount = 0;
            while (PendingRefreshCount > 0 && checkedCount < limit)
            {
                Entity entity = m_PendingRefresh[m_PendingRefreshIndex++];
                checkedCount++;
                if (EntityManager.Exists(entity) && EntityManager.HasComponent<MeshBatch>(entity) &&
                    !EntityManager.HasComponent<Deleted>(entity) && !EntityManager.HasComponent<BatchesUpdated>(entity))
                {
                    // Duplicate entries can occur after a rapid toggle.
                    if (seen.Add(entity)) batch.Add(entity);
                }
                if (limit != int.MaxValue && ElapsedMs(start, Stopwatch.GetTimestamp()) >= 1.0) break;
            }
            if (batch.Length > 0) EntityManager.AddComponent<BatchesUpdated>(batch.AsArray());
            if (PendingRefreshCount == 0)
            {
                m_PendingRefresh.Clear();
                m_PendingRefreshIndex = 0;
                LogUtils.Info("[ASL] Markings refresh complete; idle");
            }
        }

        private static double ElapsedMs(long start, long end)
        {
            return (end - start) * 1000.0 / Stopwatch.Frequency;
        }

        private sealed class HiddenPrefab
        {
            public readonly byte Category;
            public readonly List<MeshChange> Meshes;

            public HiddenPrefab(byte category, List<MeshChange> meshes)
            {
                Category = category;
                Meshes = meshes;
            }
        }

        private readonly struct MeshChange
        {
            public readonly int Index;
            public readonly Entity Mesh;
            public readonly SubMeshFlags Added;

            public MeshChange(int index, Entity mesh, SubMeshFlags added)
            {
                Index = index;
                Mesh = mesh;
                Added = added;
            }
        }

        private struct RefreshMatch
        {
            public Entity Entity;
            public byte Category;
            public byte NeedsRedraw;
        }

        [BurstCompile]
        private struct GatherRefreshJob : IJobChunk
        {
            [ReadOnly] public EntityTypeHandle Entities;
            [ReadOnly] public ComponentTypeHandle<PrefabRef> Prefabs;
            [ReadOnly] public ComponentTypeHandle<BatchesUpdated> BatchesUpdatedType;
            [ReadOnly] public NativeParallelHashMap<Entity, byte> Targets;
            public NativeQueue<RefreshMatch>.ParallelWriter Matches;

            public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
            {
                NativeArray<Entity> entities = chunk.GetNativeArray(Entities);
                NativeArray<PrefabRef> prefabs = chunk.GetNativeArray(ref Prefabs);
                byte needsRedraw = chunk.Has(ref BatchesUpdatedType) ? (byte)0 : (byte)1;
                for (int i = 0; i < chunk.Count; i++)
                {
                    if (Targets.TryGetValue(prefabs[i].m_Prefab, out byte category))
                    {
                        Matches.Enqueue(new RefreshMatch { Entity = entities[i], Category = category, NeedsRedraw = needsRedraw });
                    }
                }
            }
        }
    }
}
