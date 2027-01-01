// <copyright file="Mod.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// File: Mod.cs
// Purpose: Mod entrypoint; registers settings, localization, systems, and the popup-safe mod log.

using System;                    // Exception
using System.Reflection;         // Assembly
using Colossal.IO.AssetDatabase; // AssetDatabase
using Colossal.Localization;     // LocalizationManager
using Colossal.Logging;          // ILog, LogManager
using CS2Shared.RiverMochi;      // LogUtils, ShellOpen
using Game;                      // UpdateSystem, SystemUpdatePhase
using Game.Modding;              // IMod
using Game.Pathfind;             // LaneDataSystem
using Game.SceneFlow;            // GameManager
using RoadRailSpeeds.Systems;    // Mod systems
using Unity.Entities;            // World

namespace RoadRailSpeeds
{

    public class Mod : IMod
    {
        public const string ModName = "All Speed Limits";
        public const string ModId = "RoadRailSpeeds";
        public const string LogFileName = "AllSpeedLimits";
        public const string ModTag = "[ASL]";
        internal const string kToggleInvisibleActionName = "ToggleInvisibleNetworks";

        public static readonly string ModVersion =
            Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "1.1.0";

        private static bool s_BannerLogged;

        public static readonly ILog s_Log =
            LogManager.GetLogger(LogFileName).SetShowsErrorsInUI(false);

        public static SpeedLimitsSetting? Settings { get; private set; }

        public void OnLoad(UpdateSystem updateSystem)
        {
            // Configure file logging first so startup failures still leave a useful mod log.
            ShellOpen.Configure(s_Log, LogFileName, ModTag);

            if (!s_BannerLogged)
            {
                s_BannerLogged = true;

#if DEBUG
                LogUtils.Info($"{ModName} v{ModVersion} DEBUG loaded");
#else
                LogUtils.Info($"{ModName} v{ModVersion} loaded");
#endif
            }

            GameManager? gameManager = GameManager.instance;
            if (gameManager == null)
            {
                LogUtils.Warn($"{ModTag} GameManager.instance is null; {ModName} cannot initialize.");
                return;
            }

            SpeedLimitsSetting setting = new SpeedLimitsSetting(this);
            Settings = setting;

            try
            {
                LocalizationManager? localizationManager = gameManager.localizationManager;
                if (localizationManager == null)
                {
                    LogUtils.Warn($"{ModTag} LocalizationManager is null; locale sources were not registered.");
                }
                else
                {
                    // Load translations first so the Options screen never shows raw localization keys.
                    TryRegisterLocale(localizationManager, "en-US", new LocaleEN(setting));
                    TryRegisterLocale(localizationManager, "fr-FR", new LocaleFR(setting));
                    TryRegisterLocale(localizationManager, "es-ES", new LocaleES(setting));
                    TryRegisterLocale(localizationManager, "de-DE", new LocaleDE(setting));
                    TryRegisterLocale(localizationManager, "it-IT", new LocaleIT(setting));
                    TryRegisterLocale(localizationManager, "ja-JP", new LocaleJA(setting));
                    TryRegisterLocale(localizationManager, "ko-KR", new LocaleKO(setting));
                    TryRegisterLocale(localizationManager, "pl-PL", new LocalePL(setting));
                    TryRegisterLocale(localizationManager, "pt-BR", new LocalePT_BR(setting));
                    TryRegisterLocale(localizationManager, "zh-HANS", new LocaleZH_HANS(setting));
                    TryRegisterLocale(localizationManager, "zh-HANT", new LocaleZH_HANT(setting));
                    TryRegisterLocale(localizationManager, "th-TH", new LocaleTH(setting));
                    TryRegisterLocale(localizationManager, "vi-VN", new LocaleVI(setting));
                    TryRegisterLocale(localizationManager, "tr-TR", new LocaleTR(setting));
                    TryRegisterLocale(localizationManager, "pt-PT", new LocalePT_PT(setting));
                    TryRegisterLocale(localizationManager, "uk-UA", new LocaleUK(setting));

                    InCityLocalization.LoadEmbeddedJsonTranslations(ModId, ModTag, s_Log);
                }
            }
            catch (Exception ex)
            {
                LogUtils.Warn($"{ModTag} Localization registration failed: {ex.GetType().Name}: {ex.Message}", ex);
            }

            try
            {
                AssetDatabase.global.LoadSettings(ModId, setting, new SpeedLimitsSetting(this));
                setting.MigrateLampScope();
            }
            catch (Exception ex)
            {
                LogUtils.Error($"{ModTag} Settings load failed: {ex.GetType().Name}: {ex.Message}", ex);
            }

            try
            {
                setting.RegisterInOptionsUI();
            }
            catch (Exception ex)
            {
                LogUtils.Error($"{ModTag} Options UI registration failed: {ex.GetType().Name}: {ex.Message}", ex);
            }

            try
            {
                setting.RegisterKeyBindings();
            }
            catch (Exception ex)
            {
                LogUtils.Error($"{ModTag} Keybinding registration failed: {ex.GetType().Name}: {ex.Message}", ex);
            }

            try
            {
                World world = World.DefaultGameObjectInjectionWorld;

                world.GetOrCreateSystemManaged<PersistentSpeedLimitStorageSystem>();
                updateSystem.UpdateAt<PersistentSpeedLimitStorageSystem>(SystemUpdatePhase.Deserialize);

                world.GetOrCreateSystemManaged<SegmentSpeedToolSystem>();
                updateSystem.UpdateAt<SegmentSpeedToolSystem>(SystemUpdatePhase.ToolUpdate);
                updateSystem.UpdateAt<RoadPropToolSystem>(SystemUpdatePhase.ToolUpdate);
                updateSystem.UpdateAt<RoadPropToolOverlaySystem>(SystemUpdatePhase.Rendering);

                world.GetOrCreateSystemManaged<CustomSpeedReapplySystem>();
                // CS2 can overwrite lane speeds when roads or policies refresh. Run afterward so
                // the player's custom segment speeds remain in effect without taking over game cleanup.
                updateSystem.UpdateAfter<CustomSpeedReapplySystem, LaneDataSystem>(
                    SystemUpdatePhase.ModificationEnd);

                world.GetOrCreateSystemManaged<PathSpeedOverrideSystem>();
                updateSystem.UpdateAt<PathSpeedOverrideSystem>(SystemUpdatePhase.GameSimulation);

                // Global pathway tuning is idle until requested or a non-vanilla value loads.
                world.GetOrCreateSystemManaged<GlobalPathSpeedSystem>();
                // UIUpdate also runs when simulation is paused. Path Apply/Reset must
                // complete without forcing the player to unpause their city.
                updateSystem.UpdateAt<GlobalPathSpeedSystem>(SystemUpdatePhase.UIUpdate);

                world.GetOrCreateSystemManaged<BicycleSpeedSystem>();
                updateSystem.UpdateAt<BicycleSpeedSystem>(SystemUpdatePhase.UIUpdate);

                world.GetOrCreateSystemManaged<PersonalVehicleStatusSystem>();
                updateSystem.UpdateAt<PersonalVehicleStatusSystem>(SystemUpdatePhase.UIUpdate);

                world.GetOrCreateSystemManaged<ClearCustomSpeedsSystem>();
                updateSystem.UpdateAt<ClearCustomSpeedsSystem>(SystemUpdatePhase.ModificationEnd);

                world.GetOrCreateSystemManaged<CityRoadGroupApplySystem>();
                updateSystem.UpdateAt<CityRoadGroupApplySystem>(SystemUpdatePhase.ModificationEnd);

                world.GetOrCreateSystemManaged<SegmentSpeedToolUISystem>();
                updateSystem.UpdateAt<SegmentSpeedToolUISystem>(SystemUpdatePhase.UIUpdate);
                updateSystem.UpdateAt<SpeedToolInstructionTooltipSystem>(SystemUpdatePhase.UITooltip);

                // Waterway overlay only. Road/rail selection uses the game's Highlighted outline.
                world.GetOrCreateSystemManaged<SegmentSelectionOverlayRenderSystem>();
                updateSystem.UpdateAt<SegmentSelectionOverlayRenderSystem>(SystemUpdatePhase.Rendering);

                updateSystem.UpdateBefore<RoadMarkingVisibilitySystem, Game.Rendering.PreCullingSystem>(
                    SystemUpdatePhase.PreCulling);


// Road-generated props: settings are applied before culling; the two filters run
                // just before the vanilla systems that draw meshes and lights.
                updateSystem.UpdateBefore<RoadPropOverrideSystem, Game.Rendering.PreCullingSystem>(
                    SystemUpdatePhase.PreCulling);
                updateSystem.UpdateBefore<RoadPropVisibilitySystem, Game.Rendering.PreCullingSystem>(
                    SystemUpdatePhase.PreCulling);
                updateSystem.UpdateBefore<RoadLampRefreshSystem, Game.Rendering.PreCullingSystem>(
                    SystemUpdatePhase.PreCulling);
                updateSystem.UpdateBefore<RoadPropRenderFilterSystem, Game.Rendering.BatchInstanceSystem>(
                    SystemUpdatePhase.Rendering);
                updateSystem.UpdateBefore<RoadLampLightFilterSystem, Game.Effects.LightCullingSystem>(
                    SystemUpdatePhase.Rendering);
#if ASL_PERF_TEST
                updateSystem.UpdateAt<RoadPropPerfSystem>(SystemUpdatePhase.UIUpdate);
#endif

                world.GetOrCreateSystemManaged<InvisibleNetworkRenderSystem>();
                updateSystem.UpdateAt<InvisibleNetworkRenderSystem>(SystemUpdatePhase.Rendering);

                // Draw speed numbers after the waterway selection overlay so transparent overlay
                // colors do not wash out waterway speed labels when they overlap on screen.
                world.GetOrCreateSystemManaged<SpeedLimitMarkerRenderSystem>();
                updateSystem.UpdateAt<SpeedLimitMarkerRenderSystem>(SystemUpdatePhase.Rendering);
            }
            catch (Exception ex)
            {
                LogUtils.Error($"{ModTag} System scheduling failed: {ex.GetType().Name}: {ex.Message}", ex);
            }
        }

        // A community-provided locale may be unavailable or rejected by the host.
        // Keep every other Options language usable if one registration fails.
        private static void TryRegisterLocale(LocalizationManager localizationManager, string localeId, Colossal.IDictionarySource source)
        {
            try
            {
                localizationManager.AddSource(localeId, source);
            }
            catch (Exception ex)
            {
                LogUtils.Warn($"{ModTag} Options locale '{localeId}' registration failed: {ex.GetType().Name}: {ex.Message}", ex);
            }
        }

        public void OnDispose()
        {
            if (Settings != null)
            {
                World world = World.DefaultGameObjectInjectionWorld;
                if (world != null && world.IsCreated)
                {
                    RoadMarkingVisibilitySystem markings = world.GetExistingSystemManaged<RoadMarkingVisibilitySystem>();
                    markings?.SetVisibility(false, false, false, false);
                    markings?.DrainRefresh(int.MaxValue);
                    world.GetExistingSystemManaged<RoadPropVisibilitySystem>()?.RestoreEverything();
                }

                Settings.UnregisterInOptionsUI();
                Settings = null;
            }
        }
    }
}
