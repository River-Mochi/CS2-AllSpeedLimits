// <copyright file="RoadPropOverrideSystem.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// Purpose: Drops the override summary when an overridden road is deleted or replaced.
// Enabled only while overrides exist, and skipped unless one of them is being deleted.

using Game;
using Game.Common;
using RoadRailSpeeds.Components;
using Unity.Entities;
using UnityEngine.Scripting;

namespace RoadRailSpeeds.Systems
{
    [Preserve]
    public partial class RoadPropOverrideSystem : GameSystemBase
    {
        private RoadPropVisibilitySystem m_Visibility = null!;

        [Preserve]
        protected override void OnCreate()
        {
            base.OnCreate();
            RequireForUpdate(SystemAPI.QueryBuilder().WithAll<RoadPropOverride, Deleted>().Build());
            Enabled = false;
        }

        [Preserve]
        protected override void OnUpdate()
        {
            m_Visibility ??= World.GetOrCreateSystemManaged<RoadPropVisibilitySystem>();
            m_Visibility.OverridesChanged(redraw: false);
        }
    }
}
