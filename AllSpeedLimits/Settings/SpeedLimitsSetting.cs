// <copyright file="SpeedLimitsSetting.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// File: Settings/SpeedLimitsSetting.cs
// Purpose: Mod settings model and settings UI actions.

using System;                    // Exception
using Colossal.IO.AssetDatabase; // FileLocation
using Colossal.Json;             // Exclude
using CS2Shared.RiverMochi;      // LogUtils, ShellOpen
using Game;                      // GameMode
using Game.Input;                // ActionType, BindingKeyboard, ProxyBinding
using Game.Modding;              // IMod
using Game.SceneFlow;            // GameManager
using Game.Settings;             // ModSetting, settings attributes
using Game.UI;                   // Unit
using Game.UI.Widgets;           // DropdownItem
using RoadRailSpeeds.Systems;    // ClearCustomSpeedsSystem, SegmentSpeedToolUISystem
using Unity.Entities;            // World

namespace RoadRailSpeeds
{
    [FileLocation("ModsSettings/AllSpeedLimits/AllSpeedLimits")]
    [SettingsUITabOrder(kMainTab, kBicycleTab, kAboutTab)]
    [SettingsUIGroupOrder(kKeybindsGroup, kDisplayGroup, kResetGroup, kUsageGroup, kPersonalStatusGroup, kAboutInfoGroup, kAboutLinksGroup, kAboutDebugGroup)]
    [SettingsUIShowGroupName(kKeybindsGroup, kDisplayGroup, kResetGroup, kUsageGroup, kPersonalStatusGroup, kAboutDebugGroup)]
    [SettingsUIKeyboardAction(Mod.kToggleInvisibleActionName, ActionType.Button, usages: new[] { "Game" })]
    public class SpeedLimitsSetting : ModSetting
    {
        public const string kMainTab = "Main";
        public const string kBicycleTab = "Bicycles";
        public const string kAboutTab = "About";

        public const string kDisplayGroup = "Display";
        public const string kKeybindsGroup = "Keybinds";
        public const string kPersonalStatusGroup = "PersonalVehicleStatus";
        public const string kResetGroup = "ResetGameDefaults";
        public const string kUsageGroup = "Usage";
        public const string kAboutInfoGroup = "AboutInfo";
        public const string kAboutLinksGroup = "AboutLinks";
        public const string kAboutDebugGroup = "AboutDebug";

        private const string UsageIconPath = "coui://ui-mods/images/icon-speedlimit30-classic02.svg";
        private const string kAboutLinksRow = nameof(kAboutLinksRow);
        private const string kAboutDebugRow = nameof(kAboutDebugRow);
        private const string kUrlParadox =
            "https://mods.paradoxplaza.com/authors/River-mochi/cities_skylines_2?games=cities_skylines_2&orderBy=desc&sortBy=best&time=alltime";

        public SpeedLimitsSetting(IMod mod)
            : base(mod)
        {
        }

        private int m_PanelButtonLocation = (int)ButtonLocation.TopRight;

        [SettingsUIDropdown(typeof(SpeedLimitsSetting), nameof(GetPanelButtonLocationItems))]
        [SettingsUISection(kMainTab, kDisplayGroup)]
        public int PanelButtonLocation
        {
            get => m_PanelButtonLocation;
            set => m_PanelButtonLocation = value == (int)ButtonLocation.TopLeft || value == (int)ButtonLocation.UniversalMenu
                ? value : (int)ButtonLocation.TopRight;
        }

        public DropdownItem<int>[] GetPanelButtonLocationItems()
        {
            return new[]
            {
                new DropdownItem<int> { value = (int)ButtonLocation.TopRight, displayName = GetEnumValueLocaleID(ButtonLocation.TopRight) },
                new DropdownItem<int> { value = (int)ButtonLocation.TopLeft, displayName = GetEnumValueLocaleID(ButtonLocation.TopLeft) },
                new DropdownItem<int> { value = (int)ButtonLocation.UniversalMenu, displayName = GetEnumValueLocaleID(ButtonLocation.UniversalMenu) },
            };
        }

        [SettingsUISection(kMainTab, kDisplayGroup)]
        public SpeedUnit SpeedUnitPreference { get; set; } = SpeedUnit.Auto;

        [SettingsUISection(kMainTab, kDisplayGroup)]
        [SettingsUISlider(min = 5f, max = 25f, step = 5f, unit = "integer")]
        public int PanelSliderIncrement { get; set; } = 10;

        [SettingsUISection(kMainTab, kDisplayGroup)]
        [SettingsUISlider(min = 100f, max = 140f, step = 5f, unit = Unit.kPercentage)]
        public int TooltipFontScale { get; set; } = 115;

        [SettingsUISection(kMainTab, kDisplayGroup)]
        public bool DoubleSpeedDisplay { get; set; }

        [SettingsUISection(kMainTab, kDisplayGroup)]
        public bool SyncSliderWithSelection { get; set; } = true;

        // Read old settings files without letting a saved OFF value disable tooltips.
        [SettingsUIHidden]
        public bool PanelTooltipsEnabled
        {
            get => true;
            set { }
        }

        private bool m_HideSpeedPaint;
        private bool m_HideStreetNameSigns;
        private bool m_HideRoadsideSpeedSigns;
        private bool m_HideLaneArrows;

        [SettingsUIHidden]
        public bool HideSpeedPaint
        {
            get => m_HideSpeedPaint;
            set
            {
                if (m_HideSpeedPaint != value)
                {
                    m_HideSpeedPaint = value;
                    RequestMarkingVisibilityRefresh();
                }
            }
        }

        [SettingsUIHidden]
        public bool HideStreetNameSigns
        {
            get => m_HideStreetNameSigns;
            set
            {
                if (m_HideStreetNameSigns != value)
                {
                    m_HideStreetNameSigns = value;
                    RequestMarkingVisibilityRefresh();
                }
            }
        }

        [SettingsUIHidden]
        public bool HideRoadsideSpeedSigns
        {
            get => m_HideRoadsideSpeedSigns;
            set
            {
                if (m_HideRoadsideSpeedSigns != value)
                {
                    m_HideRoadsideSpeedSigns = value;
                    RequestMarkingVisibilityRefresh();
                }
            }
        }

        [SettingsUIHidden]
        public bool HideLaneArrows
        {
            get => m_HideLaneArrows;
            set
            {
                if (m_HideLaneArrows != value)
                {
                    m_HideLaneArrows = value;
                    RequestMarkingVisibilityRefresh();
                }
            }
        }

        private bool m_HideRoadHydrants;
        private bool m_HideRoadElectricalBoxes;
        private bool m_HideStreetLamps;
        private bool m_HideLampsAllStreets = true;
        private bool m_HideLampsAlleys;
        private bool m_HideLampsSmallRoads;

        [SettingsUIHidden]
        public bool HideRoadHydrants
        {
            get => m_HideRoadHydrants;
            set
            {
                if (m_HideRoadHydrants != value)
                {
                    m_HideRoadHydrants = value;
                    RequestRoadPropRefresh();
                }
            }
        }

        [SettingsUIHidden]
        public bool HideRoadElectricalBoxes
        {
            get => m_HideRoadElectricalBoxes;
            set
            {
                if (m_HideRoadElectricalBoxes != value)
                {
                    m_HideRoadElectricalBoxes = value;
                    RequestRoadPropRefresh();
                }
            }
        }

        [SettingsUIHidden]
        public bool HideStreetLamps
        {
            get => m_HideStreetLamps;
            set
            {
                if (m_HideStreetLamps != value)
                {
                    m_HideStreetLamps = value;
                    RequestRoadPropRefresh();
                }
            }
        }

        // Highways are never included. While on, the two narrower choices are kept but ignored.
        [SettingsUIHidden]
        public bool HideLampsAllStreets
        {
            get => m_HideLampsAllStreets;
            set
            {
                if (m_HideLampsAllStreets != value)
                {
                    m_HideLampsAllStreets = value;
                    RequestRoadPropRefresh();
                }
            }
        }

        [SettingsUIHidden]
        public bool HideLampsAlleys
        {
            get => m_HideLampsAlleys;
            set
            {
                if (m_HideLampsAlleys != value)
                {
                    m_HideLampsAlleys = value;
                    RequestRoadPropRefresh();
                }
            }
        }

        // Does not include alleys.
        [SettingsUIHidden]
        public bool HideLampsSmallRoads
        {
            get => m_HideLampsSmallRoads;
            set
            {
                if (m_HideLampsSmallRoads != value)
                {
                    m_HideLampsSmallRoads = value;
                    RequestRoadPropRefresh();
                }
            }
        }

        // Saved by an earlier test build only (1 all, 2 alleys, 3 small and alleys).
        [SettingsUIHidden]
        public int HideStreetLampsScope { get; set; }

        internal void MigrateLampScope()
        {
            int scope = HideStreetLampsScope;
            if (scope == 0)
            {
                return;
            }

            HideLampsAllStreets = scope == 1;
            HideLampsAlleys = scope == 2 || scope == 3;
            HideLampsSmallRoads = scope == 3;
            HideStreetLamps = true;
            HideStreetLampsScope = 0;
            ApplyAndSave();
        }

        private void RequestRoadPropRefresh()
        {
            // Deserialization/default settings instances must not wake the live system.
            if (!ReferenceEquals(Mod.Settings, this))
            {
                return;
            }

            World world = World.DefaultGameObjectInjectionWorld;
            if (world != null && world.IsCreated)
            {
                world.GetExistingSystemManaged<RoadPropVisibilitySystem>()?.RequestRefresh();
            }
        }

        private void RequestMarkingVisibilityRefresh()
        {
            // Deserialization/default settings instances must not wake the live system.
            if (!ReferenceEquals(Mod.Settings, this))
            {
                return;
            }

            World world = World.DefaultGameObjectInjectionWorld;
            if (world != null && world.IsCreated)
            {
                world.GetExistingSystemManaged<RoadMarkingVisibilitySystem>()?.RequestRefresh();
            }
        }

        // Toggled from the panel title bar. Hides the floating speed numbers over roads/rails/water.
        [SettingsUIHidden]
        public bool HideSpeedMarkers { get; set; }

        [SettingsUIHidden]
        public int ToolPanelPositionX { get; set; } = -1;

        [SettingsUIHidden]
        public int ToolPanelPositionY { get; set; } = -1;



        // 0 = Speed Limits, 1 = Roadside, 2 = Bicycle.
        [SettingsUIHidden]
        public int LastPanelTab { get; set; }

        // Bit per collapsed Roadside section: 1 = signs, 2 = markings, 4 = props.
        [SettingsUIHidden]
        public int RoadsideCollapsed { get; set; }

        [SettingsUIHidden]
        public bool SelectionInfoExpanded { get; set; } = true;

        [SettingsUIHidden]
        public bool SliderExpanded { get; set; } = true;

        [SettingsUIHidden]
        public bool WholeCityExpanded { get; set; } = true;

        [SettingsUIHidden]
        public bool StatsExpanded { get; set; } = true;

        // Keep the saved bike/mixed path scale across upgrades.
        internal const int kMinPathSpeedPercent = 30;
        internal const int kMaxPathSpeedPercent = 300;
        private int m_GlobalPathSpeedPercent = 100;

        [SettingsUIHidden]
        public int GlobalPathSpeedPercent
        {
            get => m_GlobalPathSpeedPercent;
            set => m_GlobalPathSpeedPercent = Math.Max(kMinPathSpeedPercent, Math.Min(kMaxPathSpeedPercent, value));
        }

        private bool m_EnableBicycleSpeedTuning;
        private int m_BicycleSpeedPercent = 100;

        // Preserve the original serialized keys; the controls now live in the city panel.
        [SettingsUIHidden]
        public bool EnableBicycleSpeedTuning
        {
            get => m_EnableBicycleSpeedTuning;
            set
            {
                if (m_EnableBicycleSpeedTuning != value)
                {
                    m_EnableBicycleSpeedTuning = value;
                    RequestBicycleSpeedApply();
                }
            }
        }

        [SettingsUIHidden]
        public int BicycleSpeedPercent
        {
            get => m_BicycleSpeedPercent;
            set
            {
                int percent = Math.Max(30, Math.Min(1000, value));
                if (m_BicycleSpeedPercent != percent)
                {
                    m_BicycleSpeedPercent = percent;
                    RequestBicycleSpeedApply();
                }
            }
        }

        [Exclude]
        [SettingsUISection(kBicycleTab, kPersonalStatusGroup)]
        public string StatusSummary1
        {
            get
            {
                RefreshPersonalVehicleStatusSafe();
                return PersonalVehicleStatus.BikesRow;
            }
        }

        [Exclude]
        [SettingsUISection(kBicycleTab, kPersonalStatusGroup)]
        public string StatusSummary2
        {
            get
            {
                RefreshPersonalVehicleStatusSafe();
                return PersonalVehicleStatus.CarsRow;
            }
        }

        [Exclude]
        [SettingsUISection(kBicycleTab, kPersonalStatusGroup)]
        public string StatusSummary3
        {
            get
            {
                RefreshPersonalVehicleStatusSafe();
                return PersonalVehicleStatus.CarsRow3;
            }
        }

        [SettingsUIButton]
        [SettingsUIButtonGroup("PersonalStatusButtons")]
        [SettingsUISection(kBicycleTab, kPersonalStatusGroup)]
        public bool LogBorderHiddenCars
        {
            set
            {
                if (!value)
                {
                    return;
                }

                World? world = World.DefaultGameObjectInjectionWorld;
                if (world != null && world.IsCreated &&
                    GameManager.instance?.gameMode == GameMode.Game)
                {
                    world.GetOrCreateSystemManaged<PersonalVehicleStatusSystem>().LogBorderParkedSamples();
                }
            }
        }

        [SettingsUIButton]
        [SettingsUIButtonGroup("PersonalStatusButtons")]
        [SettingsUISection(kBicycleTab, kPersonalStatusGroup)]
        public bool OpenLogFromStatus
        {
            set
            {
                if (value)
                {
                    ShellOpen.OpenModLogOrLogsFolder();
                }
            }
        }

        private static void RefreshPersonalVehicleStatusSafe()
        {
            try
            {
                PersonalVehicleStatus.RefreshIfNeeded();
            }
            catch (Exception exception)
            {
                LogUtils.WarnOnce("PersonalVehicleStatusRefresh", () => $"{Mod.ModTag} Personal vehicle status refresh failed: {exception.Message}");
            }
        }

        private void RequestBicycleSpeedApply()
        {
            // Ignore temporary/default settings objects during deserialization.
            if (Mod.Settings != this)
            {
                return;
            }

            World? world = World.DefaultGameObjectInjectionWorld;
            if (world != null && world.IsCreated)
            {
                world.GetExistingSystemManaged<BicycleSpeedSystem>()?.ScheduleApply();
            }
        }

        // Unassigned by default so ASL cannot collide with Move It (Ctrl+M).
        [SettingsUISection(kMainTab, kKeybindsGroup)]
        [SettingsUIKeyboardBinding(BindingKeyboard.None, Mod.kToggleInvisibleActionName)]
        public ProxyBinding ToggleInvisibleMarkersBinding { get; set; }

        [SettingsUIButton]
        [SettingsUIConfirmation]
        [SettingsUISection(kMainTab, kResetGroup)]
        public bool ClearAllCustomSpeeds
        {
            set
            {
                if (value)
                {
                    ClearAllCustomSpeedsAction();
                }
            }
        }

        [SettingsUISection(kAboutTab, kAboutInfoGroup)]
        public string NameText => Mod.ModName;

        [SettingsUISection(kAboutTab, kAboutInfoGroup)]
        public string VersionText =>
#if DEBUG
            Mod.ModVersion + " (DEBUG)";
#else
            Mod.ModVersion;
#endif

        [SettingsUIButtonGroup(kAboutLinksRow)]
        [SettingsUIButton]
        [SettingsUISection(kAboutTab, kAboutLinksGroup)]
        public bool OpenParadox
        {
            set
            {
                if (value)
                {
                    TryOpenUrl(kUrlParadox);
                }
            }
        }

        [SettingsUIButtonGroup(kAboutDebugRow)]
        [SettingsUIButton]
        [SettingsUISection(kAboutTab, kAboutDebugGroup)]
        public bool DebugReportToLog
        {
            set
            {
                if (value)
                {
                    DebugReportToLogAction();
                }
            }
        }

        [SettingsUIButtonGroup(kAboutDebugRow)]
        [SettingsUIButton]
        [SettingsUISection(kAboutTab, kAboutDebugGroup)]
        public bool RoadsideReportToLog
        {
            set
            {
                if (value)
                {
                    RunRoadsideReport(static system => system.LogReport());
                }
            }
        }

        [SettingsUIButtonGroup(kAboutDebugRow)]
        [SettingsUIButton]
        [SettingsUISection(kAboutTab, kAboutDebugGroup)]
        public bool RoadPrefabReportToLog
        {
            set
            {
                if (value)
                {
                    RunRoadsideReport(static system => system.LogRoadPrefabReport());
                }
            }
        }

        [SettingsUIButtonGroup(kAboutDebugRow)]
        [SettingsUIButton]
        [SettingsUISection(kAboutTab, kAboutDebugGroup)]
        public bool RoadOverrideProbeToLog
        {
            set
            {
                if (value)
                {
                    RunRoadsideReport(static system => system.LogOverrideProbe());
                }
            }
        }

#if DEBUG || ASL_PERF_TEST
        [SettingsUIButtonGroup(kAboutDebugRow)]
        [SettingsUIButton]
        [SettingsUISection(kAboutTab, kAboutDebugGroup)]
        public bool PropPlacementDumpToLog
        {
            set
            {
                if (value)
                {
                    RunRoadsideReport(static system => system.LogPlacementDump());
                }
            }
        }

        [SettingsUIButtonGroup(kAboutDebugRow)]
        [SettingsUIButton]
        [SettingsUISection(kAboutTab, kAboutDebugGroup)]
        public bool RoadOverrideTest
        {
            set
            {
                if (value)
                {
                    RunRoadsideReport(static system => system.CycleTestOverride());
                }
            }
        }
#endif

        [SettingsUIButtonGroup(kAboutDebugRow)]
        [SettingsUIButton]
        [SettingsUISection(kAboutTab, kAboutDebugGroup)]
        public bool OpenLog
        {
            set
            {
                if (value)
                {
                    ShellOpen.OpenModLogOrLogsFolder();
                }
            }
        }

        [SettingsUISection(kMainTab, kUsageGroup)]
        public bool ShowUsage { get; set; }

        [SettingsUIMultilineText(UsageIconPath)]
        [SettingsUIHideByCondition(typeof(SpeedLimitsSetting), nameof(HideUsageText))]
        [SettingsUISection(kMainTab, kUsageGroup)]
        public string UsageText => string.Empty;

        public override void SetDefaults()
        {
            PanelButtonLocation = (int)ButtonLocation.TopRight;
            SpeedUnitPreference = SpeedUnit.Auto;
            DoubleSpeedDisplay = false;
            SyncSliderWithSelection = true;
            PanelSliderIncrement = 10;
            TooltipFontScale = 115;
            HideSpeedPaint = false;
            HideStreetNameSigns = false;
            HideRoadsideSpeedSigns = false;
            HideLaneArrows = false;
            HideRoadHydrants = false;
            HideRoadElectricalBoxes = false;
            HideStreetLamps = false;
            HideLampsAllStreets = true;
            HideLampsAlleys = false;
            HideLampsSmallRoads = false;
            HideStreetLampsScope = 0;
            HideSpeedMarkers = false;
            ToolPanelPositionX = -1;
            ToolPanelPositionY = -1;
            LastPanelTab = 0;
            RoadsideCollapsed = 0;
            SelectionInfoExpanded = true;
            SliderExpanded = true;
            WholeCityExpanded = true;
            StatsExpanded = true;
            GlobalPathSpeedPercent = 100;
            EnableBicycleSpeedTuning = false;
            BicycleSpeedPercent = 100;
            ShowUsage = false;
        }

        public bool ShouldShowMetric(bool isEUMap)
        {
            return SpeedUnitPreference switch
            {
                SpeedUnit.Auto => isEUMap,
                SpeedUnit.Metric => true,
                SpeedUnit.Imperial => false,
                _ => isEUMap
            };
        }

        private static void ClearAllCustomSpeedsAction()
        {
            try
            {
                World? world = World.DefaultGameObjectInjectionWorld;
                if (world == null)
                {
                    LogUtils.Error(() => $"{Mod.ModTag} Cannot clear speeds: World is null.");
                    return;
                }

                ClearCustomSpeedsSystem? clearSystem =
                    world.GetExistingSystemManaged<ClearCustomSpeedsSystem>();

                if (clearSystem == null)
                {
                    LogUtils.Error(() => $"{Mod.ModTag} Cannot clear speeds: ClearCustomSpeedsSystem not found.");
                    return;
                }

                clearSystem.RequestClearAllCustomSpeeds();
            }
            catch (Exception ex)
            {
                LogUtils.Error(() => $"{Mod.ModTag} Failed to request clear speeds: {ex.GetType().Name}: {ex.Message}", ex);
            }
        }

        private static void DebugReportToLogAction()
        {
            try
            {
                World? world = World.DefaultGameObjectInjectionWorld;
                if (world == null)
                {
                    LogUtils.Error(() => $"{Mod.ModTag} Cannot write debug report: World is null.");
                    return;
                }

                SegmentSpeedToolUISystem? uiSystem =
                    world.GetExistingSystemManaged<SegmentSpeedToolUISystem>();

                if (uiSystem == null)
                {
                    LogUtils.Error(() => $"{Mod.ModTag} Cannot write debug report: SegmentSpeedToolUISystem not found.");
                    return;
                }

                uiSystem.LogDebugReportToLog();
            }
            catch (Exception ex)
            {
                LogUtils.Error(() => $"{Mod.ModTag} Failed to write debug report: {ex.GetType().Name}: {ex.Message}", ex);
            }
        }

        private static void RunRoadsideReport(Action<RoadPropVisibilitySystem> report)
        {
            try
            {
                World? world = World.DefaultGameObjectInjectionWorld;
                RoadPropVisibilitySystem? roadProps = world?.GetExistingSystemManaged<RoadPropVisibilitySystem>();
                if (roadProps == null)
                {
                    LogUtils.Error(() => $"{Mod.ModTag} Cannot write roadside report: system not found.");
                    return;
                }

                report(roadProps);
            }
            catch (Exception ex)
            {
                LogUtils.Error(() => $"{Mod.ModTag} Failed to write roadside report: {ex.GetType().Name}: {ex.Message}", ex);
            }
        }

        private static void TryOpenUrl(string url)
        {
            try
            {
                UnityEngine.Application.OpenURL(url);
            }
            catch (Exception ex)
            {
                LogUtils.Warn(() => $"{Mod.ModTag} Failed to open URL: {ex.GetType().Name}: {ex.Message}", ex);
            }
        }

        private bool HideUsageText()
        {
            return !ShowUsage;
        }

        public enum ButtonLocation
        {
            TopRight = 1,
            TopLeft = 0,
            UniversalMenu = 2
        }

        public enum SpeedUnit
        {
            Auto,
            Metric,
            Imperial
        }
    }
}
