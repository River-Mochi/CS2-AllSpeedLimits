// <copyright file="SegmentSpeedToolUISystem.PathSpeeds.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

using CS2Shared.RiverMochi;
using Unity.Mathematics;

namespace RoadRailSpeeds.Systems
{

    public partial class SegmentSpeedToolUISystem
    {
        private void HandleOpenAllPaths()
        {
            if (m_SegmentSpeedTool.IsActive)
            {
                m_MainPanelOpenBinding.Value = true;
                m_OpenAllPathsBinding.Value = true;
                visible = true;
                RequestUpdate();
            }
        }

        private void HandleCloseAllPaths()
        {
            m_OpenAllPathsBinding.Value = false;
            RequestUpdate();
        }

        private void SyncBicycleSpeedBindings()
        {
            bool enabled = m_Settings?.EnableBicycleSpeedTuning ?? false;
            int percent = m_Settings?.BicycleSpeedPercent ?? 100;
            if (m_BicycleTuningEnabledBinding.Value != enabled)
            {
                m_BicycleTuningEnabledBinding.Value = enabled;
            }

            if (m_BicycleSpeedPercentBinding.Value != percent)
            {
                m_BicycleSpeedPercentBinding.Value = percent;
            }
        }

        private void HandleSetBicycleTuningEnabled(bool enabled)
        {
            m_Settings ??= Mod.Settings;
            if (m_Settings == null || !m_SegmentSpeedTool.IsActive || m_Settings.EnableBicycleSpeedTuning == enabled)
            {
                return;
            }

            // Switching on or off must never commit a slider draft.
            m_Settings.EnableBicycleSpeedTuning = enabled;
            m_Settings.ApplyAndSave();
            SyncBicycleSpeedBindings();
            RequestUpdate();
        }

        private void HandleApplyBicycleSpeed(int percent)
        {
            m_Settings ??= Mod.Settings;
            if (m_Settings == null || !m_SegmentSpeedTool.IsActive || !m_Settings.EnableBicycleSpeedTuning)
            {
                return;
            }

            CommitBicycleSpeedPercent(percent);
        }

        private void HandleResetBicycleSpeed()
        {
            m_Settings ??= Mod.Settings;
            if (m_Settings == null || !m_SegmentSpeedTool.IsActive)
            {
                return;
            }

            // Reset is an explicit request to remember 100%, even while tuning is off.
            CommitBicycleSpeedPercent(100);
        }

        private void CommitBicycleSpeedPercent(int percent)
        {
            if (m_Settings == null)
            {
                return;
            }

            int nextPercent = math.clamp(percent, 30, 1000);
            if (m_Settings.BicycleSpeedPercent == nextPercent)
            {
                return;
            }

            m_Settings.BicycleSpeedPercent = nextPercent;
            m_Settings.ApplyAndSave();
            SyncBicycleSpeedBindings();
            RequestUpdate();
        }

        private void HandleApplyGlobalPathPercent(int percent)
        {
            m_Settings ??= Mod.Settings;
            if (m_Settings == null || m_GlobalPathSpeedSystem.IsApplying)
            {
                return;
            }

            int nextPercent = math.clamp(percent, SpeedLimitsSetting.kMinPathSpeedPercent, SpeedLimitsSetting.kMaxPathSpeedPercent);
            // Save the chosen value before queuing work, so a city reload reapplies it.
            if (m_Settings.GlobalPathSpeedPercent != nextPercent)
            {
                m_Settings.GlobalPathSpeedPercent = nextPercent;
                m_Settings.ApplyAndSave();
            }

            m_GlobalPathPercentBinding.Value = nextPercent;
            m_GlobalPathBusyBinding.Value = true;
            m_GlobalPathProcessedBinding.Value = 0;
            m_GlobalPathTotalBinding.Value = 0;
            m_GlobalPathSpeedSystem.ScheduleApply(nextPercent);
            LogUtils.Info(() => $"{Mod.ModTag} Global bike path speed requested: {nextPercent}%.");
            RequestUpdate();
        }
    }
}
