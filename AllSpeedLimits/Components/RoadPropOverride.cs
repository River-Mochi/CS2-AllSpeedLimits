// <copyright file="RoadPropOverride.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// Purpose: Per-road and per-junction choice for generated props, saved inside the city.
// No component means every category follows the citywide settings.

using Colossal.Serialization.Entities;
using Unity.Entities;

namespace RoadRailSpeeds.Components
{
    public enum PropVisibility : byte
    {
        Default = 0, // follow the citywide settings
        Hide = 1,
        Show = 2,
    }

    public struct RoadPropOverride : IComponentData, IQueryTypeParameter, ISerializable
    {
        private const byte kVersion = 1;

        public PropVisibility m_Hydrants;
        public PropVisibility m_ElectricalBoxes;
        public PropVisibility m_StreetLamps;

        public readonly bool IsDefault => m_Hydrants == PropVisibility.Default &&
            m_ElectricalBoxes == PropVisibility.Default && m_StreetLamps == PropVisibility.Default;

        public void Serialize<TWriter>(TWriter writer)
            where TWriter : IWriter
        {
            writer.Write(kVersion);
            writer.Write((byte)m_Hydrants);
            writer.Write((byte)m_ElectricalBoxes);
            writer.Write((byte)m_StreetLamps);
        }

        public void Deserialize<TReader>(TReader reader)
            where TReader : IReader
        {
            reader.Read(out byte _); // version 1 is the only layout so far
            m_Hydrants = Read(reader);
            m_ElectricalBoxes = Read(reader);
            m_StreetLamps = Read(reader);
        }

        private static PropVisibility Read<TReader>(TReader reader)
            where TReader : IReader
        {
            reader.Read(out byte value);
            return value <= (byte)PropVisibility.Show ? (PropVisibility)value : PropVisibility.Default;
        }
    }
}
