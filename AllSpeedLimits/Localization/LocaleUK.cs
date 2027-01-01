// <copyright file="LocaleUK.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// File: Localization/LocaleUK.cs
// Purpose: Ukrainian locale Options UI settings.

using System.Collections.Generic;
using Colossal;

namespace RoadRailSpeeds
{

    public sealed class LocaleUK : IDictionarySource
    {
        private readonly SpeedLimitsSetting m_Setting;

        public LocaleUK(SpeedLimitsSetting setting)
        {
            m_Setting = setting;
        }

        public IEnumerable<KeyValuePair<string, string>> ReadEntries(
            IList<IDictionaryEntryError> errors,
            Dictionary<string, int> indexCounts)
        {
            // Options menu title keeps English first for stable sorting.
            // Version still appears on the About tab through VersionText.
            string title = $"{Mod.ModName} (Усі обмеження швидкості)";

            return new Dictionary<string, string>
            {
                // Mod title and tabs
                { m_Setting.GetSettingsLocaleID(), title },
                { m_Setting.GetOptionTabLocaleID(SpeedLimitsSetting.kMainTab), "Дії" },
                { m_Setting.GetOptionTabLocaleID(SpeedLimitsSetting.kBicycleTab), "Велосипеди" },
                { m_Setting.GetOptionTabLocaleID(SpeedLimitsSetting.kAboutTab), "Про мод" },

                // Groups
                { m_Setting.GetOptionGroupLocaleID(SpeedLimitsSetting.kDisplayGroup), "Параметри відображення" },
                { m_Setting.GetOptionGroupLocaleID(SpeedLimitsSetting.kKeybindsGroup), "Гарячі клавіші" },
                { m_Setting.GetOptionGroupLocaleID(SpeedLimitsSetting.kPersonalStatusGroup),     "Стан особистого транспорту" },
                { m_Setting.GetOptionGroupLocaleID(SpeedLimitsSetting.kResetGroup), "Відновлення стандартів гри" },
                { m_Setting.GetOptionGroupLocaleID(SpeedLimitsSetting.kUsageGroup), "Використання" },
                { m_Setting.GetOptionGroupLocaleID(SpeedLimitsSetting.kAboutInfoGroup), string.Empty },
                { m_Setting.GetOptionGroupLocaleID(SpeedLimitsSetting.kAboutLinksGroup), string.Empty },
                { m_Setting.GetOptionGroupLocaleID(SpeedLimitsSetting.kAboutDebugGroup), "Налагодження / журнал" },

                // Optional invisible-network hotkey (unassigned by default).
                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.ToggleInvisibleMarkersBinding)), "Гаряча клавіша невидимих мереж" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.ToggleInvisibleMarkersBinding)), "Натисніть «Не призначено», потім комбінацію клавіш. Працює в місті навіть із закритим ASL. Залиште непризначеною для вимкнення." },

                // Speed unit preference
                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.PanelButtonLocation)), "Розташування кнопки панелі" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.PanelButtonLocation)), "Виберіть розташування кнопки ASL. Універсальне меню модів (UMM) завжди доступне через значок Paradox унизу праворуч." },
                { m_Setting.GetEnumValueLocaleID(SpeedLimitsSetting.ButtonLocation.TopRight), "Угорі праворуч + UMM (стандарт)" },
                { m_Setting.GetEnumValueLocaleID(SpeedLimitsSetting.ButtonLocation.TopLeft), "Угорі ліворуч + UMM" },
                { m_Setting.GetEnumValueLocaleID(SpeedLimitsSetting.ButtonLocation.UniversalMenu), "Лише універсальне меню модів (UMM)" },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.SpeedUnitPreference)), "Одиниці швидкості" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.SpeedUnitPreference)),
                    "Виберіть одиниці панелі та плаваючих позначок.\n<AUTO> залежить від типу карти:\n- EU = KM/H\n- NA = MPH\nВибір <KM/H або MPH> примусово задає одиниці." },
             
                // Panel behavior
                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.SyncSliderWithSelection)), "Синхронізувати повзунок із ділянкою" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.SyncSliderWithSelection)),
                    "**[ ✓ ] Рекомендовано увімкнути**\nУвімкнено: вибір ділянки встановлює її поточну швидкість замість 5.\n- При виборі кількох ділянок початкове значення визначає перша.\nВимкнено: зберігається остання задана швидкість." },

                // Slider increment
                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.PanelSliderIncrement)), "Крок повзунка панелі" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.PanelSliderIncrement)),
                    "Задає крок повзунка швидкості на панелі в місті.\n<Стандарт = 10>" },

                // Tooltip font scale
                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.TooltipFontScale)), "Розмір тексту підказок" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.TooltipFontScale)),
                    "Збільшує текст підказок при наведенні на елементи ASL.\n<Стандарт 115%>" },

                // Double speed display
                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.DoubleSpeedDisplay)), "Показувати подвоєні швидкості гри" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.DoubleSpeedDisplay)),
                    "<Вимк.> показує простішу шкалу, зазвичай ближчу до дорожньої розмітки.\n<Увімк.> панель і плаваючий текст показують вищі внутрішні значення гри.\nКорисно для порівняння з іншими модами підказок або Scene Explorer.\n**Змінюється лише відображення;** збережені швидкості <не змінюються>.\nЯкщо незрозуміло, залиште вимкненим. Рух авто не зміниться.\nПримітка: <дорожня розмітка декоративна> і може не відповідати даним гри. Позначка 35 миль/год може означати близько 31. Гра спочатку використовує метричні одиниці." },

                // Enum values
                { m_Setting.GetEnumValueLocaleID(SpeedLimitsSetting.SpeedUnit.Auto), "AUTO" },
                { m_Setting.GetEnumValueLocaleID(SpeedLimitsSetting.SpeedUnit.Metric), "KM/H" },
                { m_Setting.GetEnumValueLocaleID(SpeedLimitsSetting.SpeedUnit.Imperial), "MPH" },

                // Personal vehicle status
                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.StatusSummary1)), "Група велосипедів" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.StatusSummary1)),
                    "Велосипеди та електросамокати.\n**Активні** = мають поточну смугу руху.\n**Усього припарковано** = усі з прапорцем Parked, не лише на стоянках." },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.StatusSummary2)), "Група автомобілів" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.StatusSummary2)),
                    "Лише особисті авто (без групи велосипедів).\n**Активні** = мають поточну смугу руху.\n**Припарковані** = усі **ParkedCar**, не лише на стоянках.\nСканування лише при відкритому меню параметрів, не під час гри в місті." },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.StatusSummary3)), "Приховані припарковані авто" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.StatusSummary3)),
                    "**Усього на межі OC** = авто з ParkedCar на зовнішньому сполученні (OC).\nУ деяких містах там накопичується багато припаркованих авто.\nСкористайтеся <Записати приховані авто> для детального звіту." },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.LogBorderHiddenCars)), "Записати приховані авто" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.LogBorderHiddenCars)),
                    "Одноразовий звіт у **Logs/AllSpeedLimits.log**.\nМістить загальну кількість, групи A/B/C і приклади ID.\nУ Scene Explorer перейдіть до зазначених ID сутностей Vehicle для дослідження." },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.OpenLogFromStatus)), "Відкрити журнал" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.OpenLogFromStatus)),
                    "Відкриває **Logs/AllSpeedLimits.log**, якщо існує.\nІнакше відкриває папку Logs." },

                // Status fallback keys
                { "ASL_PERSONAL_STATUS_NOT_LOADED",     "Стан не завантажено." },
                { "ASL_PERSONAL_STATS_NOT_AVAIL",       "Немає міста... ¯\\_(ツ)_/¯ ...Немає статистики" },
                { "ASL_PERSONAL_STATS_CARS_NOT_AVAIL",  "Запустіть місто на кілька хвилин для збору даних." },

                // Status rows
                { "ASL_PERSONAL_STATS_BIKES_ROW1", "{0} активних | {1} велосипедів | {2} самокатів | {3} / {4} припарковано/усього" },
                { "ASL_PERSONAL_STATS_CARS_ROW2",  "{0} активних | {1} припарковано | {2} усього | {3} причепів" },

                // Row3 shows TOTAL OC hidden
                { "ASL_PERSONAL_STATS_CARS_ROW3",  "{0} приховано на межі OC | оновлено {1}" },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.ClearAllCustomSpeeds)), "Відновити стандартні швидкості гри" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.ClearAllCustomSpeeds)),
                    "Необов’язкове очищення перед видаленням мода.\nВикористовуйте <лише> якщо не бажаєте зберігати власні швидкості.\nВидаляти мод можна без цього. Власні швидкості доріг залишаться в місті.\n<============>\n\nКнопка відновлює відомі стандартні швидкості на ділянках, змінених модом.\nПісля завершення створіть **НОВЕ ЗБЕРЕЖЕННЯ** перед видаленням мода.\nБез цього власні швидкості залишаться до зміни доріг, колій або водних шляхів." },

                { m_Setting.GetOptionWarningLocaleID(nameof(SpeedLimitsSetting.ClearAllCustomSpeeds)),
                    "Відновлює всі відомі стандартні обмеження швидкості, змінені модом.\nАвтоматично скасувати дію неможливо.\nПісля завершення створіть НОВЕ збереження перед видаленням мода." },

                // Usage instructions
                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.ShowUsage)), "Показати інструкції" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.ShowUsage)), "Показує короткі інструкції нижче." },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.UsageText)),
                    "<Панель у місті>\n▪ Виберіть одну ділянку або кілька перетягуванням. Задайте <Нову швидкість> і натисніть <Застосувати>.\n▪ <Готові значення> (цифри в колах) діють одразу.\n▪ <Скинути> відновлює вибрані ділянки.\n▪ <Невидимі>: пунктирна кнопка показує або приховує невидимі дороги й доріжки.\n<Усе місто>\n▪ Виберіть групу доріг і застосуйте нову швидкість.\n▪ <Червоні кнопки скидання>: дороги, колії, вода, доріжки або всі видаляють відповідні власні швидкості.\n▪ <Вкладка Велосипеди>: загальні обмеження швидкості велосипедних і спільних доріжок. 100% = стандарт гри; 200% подвоює обмеження.\n▪ <Власні зміни велодоріжок> мають пріоритет над загальним повзунком.\n▪ <Збережіть місто> після змін." },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.UsageText)), string.Empty },

                // About
                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.NameText)), "Мод" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.NameText)), string.Empty },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.VersionText)), "Версія" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.VersionText)), string.Empty },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.OpenParadox)), "Paradox Mods" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.OpenParadox)), "Відкрити сторінку автора на Paradox Mods." },

                // Debug
                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.DebugReportToLog)), "Звіт налагодження в журнал" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.DebugReportToLog)),
                    "<Не потрібен для звичайної гри.>\nОдноразовий звіт у Logs/AllSpeedLimits.log." },
 
                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.RoadsideReportToLog)), "Звіт про дорожнє обладнання" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.RoadsideReportToLog)),
                    "<Не потрібен для звичайної гри.>\nОдноразовий звіт у Logs/AllSpeedLimits.log." +
                    "Записує зведення про створене дорогами обладнання та ліхтарі в Logs/AllSpeedLimits.log."
                },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.RoadPrefabReportToLog)), "Звіт про типи доріг" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.RoadPrefabReportToLog)),
                    "<Не потрібен для звичайної гри.>\nОдноразовий звіт у Logs/AllSpeedLimits.log." +
                    "Записує список типів доріг та категорій ліхтарів у Logs/AllSpeedLimits.log."
                },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.RoadOverrideProbeToLog)), "Діагностика локальних налаштувань" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.RoadOverrideProbeToLog)),
                    "<Не потрібен для звичайної гри.>\nОдноразовий звіт у Logs/AllSpeedLimits.log." +
                    "Виберіть дороги інструментом швидкості, натисніть один раз, змініть ці дороги й натисніть знову. Результати в Logs/AllSpeedLimits.log."
                },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.OpenLog)), "Відкрити журнал" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.OpenLog)),
                    "Відкрити <Logs/AllSpeedLimits.log>. Якщо файл відсутній, відкриває папку Logs." },
            };
        }

        public void Unload()
        {
        }
    }
}
