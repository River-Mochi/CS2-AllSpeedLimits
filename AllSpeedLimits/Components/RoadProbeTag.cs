// <copyright file="RoadProbeTag.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// Purpose: Temporary marker for the Road Override Probe. It is deliberately not serializable,
// so it never enters a save; it only shows whether a component survives a road edit.

using Unity.Entities;

namespace RoadRailSpeeds.Components
{
    public struct RoadProbeTag : IComponentData, IQueryTypeParameter
    {
        public int m_Original; // entity index at the time of tagging
    }
}
