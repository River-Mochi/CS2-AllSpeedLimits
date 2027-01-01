// <copyright file="LocaleJA.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// File: Localization/LocaleJA.cs
// Purpose: Japanese locale Options UI settings.

using System.Collections.Generic;
using Colossal;

namespace RoadRailSpeeds
{

    public sealed class LocaleJA : IDictionarySource
    {
        private readonly SpeedLimitsSetting m_Setting;

        public LocaleJA(SpeedLimitsSetting setting)
        {
            m_Setting = setting;
        }

        public IEnumerable<KeyValuePair<string, string>> ReadEntries(
            IList<IDictionaryEntryError> errors,
            Dictionary<string, int> indexCounts)
        {
            // Options menu title keeps English first for stable sorting.
            // Version still appears on the About tab through VersionText.
            string title = $"{Mod.ModName} (全速度制限)";

            return new Dictionary<string, string>
            {
                // Mod title and tabs
                { m_Setting.GetSettingsLocaleID(), title },
                { m_Setting.GetOptionTabLocaleID(SpeedLimitsSetting.kMainTab), "操作" },
                { m_Setting.GetOptionTabLocaleID(SpeedLimitsSetting.kBicycleTab), "自転車" },
                { m_Setting.GetOptionTabLocaleID(SpeedLimitsSetting.kAboutTab), "情報" },

                // Groups
                { m_Setting.GetOptionGroupLocaleID(SpeedLimitsSetting.kDisplayGroup), "表示オプション" },
                { m_Setting.GetOptionGroupLocaleID(SpeedLimitsSetting.kKeybindsGroup), "キー割り当て" },
                { m_Setting.GetOptionGroupLocaleID(SpeedLimitsSetting.kPersonalStatusGroup),     "個人車両ステータス" },
                { m_Setting.GetOptionGroupLocaleID(SpeedLimitsSetting.kResetGroup), "ゲーム既定に戻す" },
                { m_Setting.GetOptionGroupLocaleID(SpeedLimitsSetting.kUsageGroup), "使い方" },
                { m_Setting.GetOptionGroupLocaleID(SpeedLimitsSetting.kAboutInfoGroup), string.Empty },
                { m_Setting.GetOptionGroupLocaleID(SpeedLimitsSetting.kAboutLinksGroup), string.Empty },
                { m_Setting.GetOptionGroupLocaleID(SpeedLimitsSetting.kAboutDebugGroup), "デバッグ / ログ" },

                // Optional invisible-network hotkey (unassigned by default).
                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.ToggleInvisibleMarkersBinding)), "非表示ネットワークのショートカット" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.ToggleInvisibleMarkersBinding)), "「未設定」をクリックしてキーを割り当てます。ASLを閉じていても使用できます。" },

                // Speed unit preference
                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.PanelButtonLocation)), "パネルボタンの位置" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.PanelButtonLocation)), "右上または左上、もしくはユニバーサルMODメニュー（UMM）のみを選択します。" },
                { m_Setting.GetEnumValueLocaleID(SpeedLimitsSetting.ButtonLocation.TopRight), "右上 + UMM（既定）" },
                { m_Setting.GetEnumValueLocaleID(SpeedLimitsSetting.ButtonLocation.TopLeft), "左上 + UMM" },
                { m_Setting.GetEnumValueLocaleID(SpeedLimitsSetting.ButtonLocation.UniversalMenu), "ユニバーサルMODメニュー（UMM）のみ" },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.SpeedUnitPreference)), "速度単位" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.SpeedUnitPreference)),
                    "パネルと浮動標識の単位を選びます。\n" +
                    "<AUTO> はマップ種別に従います:\n" +
                    "- EU = KM/H、NA = MPH。\n" +
                    "<KM/H または MPH> を選ぶと表示を固定します。"
                },

                // Panel behavior
                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.SyncSliderWithSelection)), "選択セグメントにスライダーを同期" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.SyncSliderWithSelection)),
                    "**[ ✓ ] 有効を推奨**\n" +
                    "有効: セグメントをクリックすると、5 からではなくその現在速度にスライダーを合わせます。\n" +
                    "- 複数選択時も、最初のセグメントがスライダーの開始位置になります。\n" +
                    "無効: 別のセグメントをクリックしても、最後の目標値を保ちます。"
                },

                // Slider increment
                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.PanelSliderIncrement)), "パネルのスライダー刻み" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.PanelSliderIncrement)),
                    "都市の速度制限パネルで、スライダーの刻み幅を設定します。\n" +
                    "<既定 = 10>"
                },

                // Tooltip font scale
                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.TooltipFontScale)), "ヘルプ文字サイズ" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.TooltipFontScale)),
                    "速度制限機能にカーソルを合わせた時のヘルプ文字を大きくできます。\n" +
                    "<既定 115%>"
                },

                // Double speed display
                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.DoubleSpeedDisplay)), "ゲーム内の倍速表示を使う" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.DoubleSpeedDisplay)),
                    "<オフ> はよりシンプルな目盛りで、道路表示に近いことが多いです。\n" +
                    "<オン> はパネルと浮動テキストにゲーム内部の高い速度目盛りを表示します。\n" +
                    "別のツールチップ Mod や Scene Explorer がゲーム内部の2倍値を表示していて、それに合わせたい場合に便利です。\n" +
                    "**変わるのは表示だけです。** 保存される速度は<実際には変わりません>。\n" +
                    "分かりにくい場合はオフのままで大丈夫です。オン/オフで車の動きは変わりません。\n" +
                    "注: <道路の表示は見た目用>で、ゲームの実際の速度データと一致しないことがあります。35 mph の標識が実際には ~31 mph の場合もあります。ゲームは道路速度を先にメートル法で定義し、その後に換算します。"
                },

                // Enum values
                { m_Setting.GetEnumValueLocaleID(SpeedLimitsSetting.SpeedUnit.Auto), "AUTO" },
                { m_Setting.GetEnumValueLocaleID(SpeedLimitsSetting.SpeedUnit.Metric), "KM/H" },
                { m_Setting.GetEnumValueLocaleID(SpeedLimitsSetting.SpeedUnit.Imperial), "MPH" },

                // Personal vehicle status
                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.StatusSummary1)), "自転車グループ" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.StatusSummary1)),
                    "自転車と電動スクーター。\n" +
                    "**Active** = 現在のレーンがある（移動中）。\n" +
                    "**Total Parked** = 駐車場だけでなく、どこにある Parked フラグも含みます。"
                },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.StatusSummary2)), "車グループ" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.StatusSummary2)),
                    "個人車のみ（自転車グループを除く）。\n" +
                    "**Active** = 現在のレーンがある（移動中）。\n" +
                    "**Parked** = 駐車場だけでなく、すべての **ParkedCar**。\n" +
                    "スキャンは Options メニューが開いている時だけ実行され、都市プレイ中は動かないので FPS の心配はありません。"
                },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.StatusSummary3)), "隠れた駐車車両" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.StatusSummary3)),
                    "**OC 境界の合計** = Outside City (OC) 接続にある ParkedCar の車グループ車両。\n" +
                    "都市によっては、Outside City 接続で駐車状態のまま詰まった車が大量に出ることがあります。\n" +
                    "隠れた車のサンプル内訳は <Log hidden cars> を使ってください。"
                },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.LogBorderHiddenCars)), "隠れた車をログ出力" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.LogBorderHiddenCars)),
                    "**Logs/AllSpeedLimits.log** に 1 回だけレポートを書き込みます。\n" +
                    "合計 + Bucket A/B/C の内訳とサンプル ID 番号を含みます。\n" +
                    "Scene Explorer mod で一覧の Vehicle エンティティ ID へジャンプして調査できます。"
                },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.OpenLogFromStatus)), "ログを開く" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.OpenLogFromStatus)),
                    "**Logs/AllSpeedLimits.log** があれば開きます。\n" +
                    "ファイルがまだ見つからない場合は、代わりに Logs フォルダーを開きます。"
                },

                // Status fallback keys
                { "ASL_PERSONAL_STATUS_NOT_LOADED",     "ステータス未読み込み。" },
                { "ASL_PERSONAL_STATS_NOT_AVAIL",       "都市なし... ¯\\_(ツ)_/¯ ...統計なし" },
                { "ASL_PERSONAL_STATS_CARS_NOT_AVAIL",  "データ取得のため、都市を数分動かしてください。" },

                // Status rows
                { "ASL_PERSONAL_STATS_BIKES_ROW1", "{0} 稼働中 | 自転車 {1} | スクーター {2} | 駐車/合計 {3} / {4}" },
                { "ASL_PERSONAL_STATS_CARS_ROW2",  "{0} 稼働中 | 駐車 {1} | 合計 {2} | トレーラー {3}" },

                // Row3 shows TOTAL OC hidden
                { "ASL_PERSONAL_STATS_CARS_ROW3",  "{0} OC 境界で非表示 | 更新 {1}" },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.ClearAllCustomSpeeds)), "ゲーム既定の速度に戻す" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.ClearAllCustomSpeeds)),
                    "Mod を削除する前の任意のクリーンアップです。\n" +
                    "この Mod のカスタム速度を<残したくない場合だけ>使ってください。\n" +
                    "Mod の削除に必須ではありません。カスタム速度は、この Mod がなくても都市に残せます。\n" +
                    "<============>\n" +
                    "\n" +
                    "このボタンは、この Mod がカスタム速度を適用した場所を、分かっているゲーム既定値に戻します。\n" +
                    "完了後、Mod を削除する前に **新規セーブ** を作ってください。\n" +
                    "これを使わずに Mod を削除すると、道路、鉄道、水路を変更するまでカスタム速度は残ります。"
                },

                { m_Setting.GetOptionWarningLocaleID(nameof(SpeedLimitsSetting.ClearAllCustomSpeeds)),
                    "この Mod が適用したすべてのカスタム速度制限を、分かっているゲーム既定値に戻します。\n" +
                    "自動では元に戻せません。\n" +
                    "完了後、Mod を削除する前に都市を新しいセーブデータとして保存してください。"
                },

                // Usage instructions
                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.ShowUsage)), "説明を表示" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.ShowUsage)), "下に短い使い方メモを表示します。" },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.UsageText)),
                    "<都市パネル>\n" +
                    "▪ クリックで1区間、ドラッグで複数区間を選択。<新しい速度>を設定して<適用>。\n" +
                    "▪ <プリセット>（丸数字）は即時適用。適用ボタンは不要。\n" +
                    "▪ <リセット>で選択区間を復元。\n" +
                    "▪ <非表示>：破線ボタンで隠れた道路や経路を表示/非表示。\n" +
                    "<市内全体>\n" +
                    "▪ 道路グループを選び、新しい速度を適用。\n" +
                    "▪ <赤いリセットボタン>：道路、線路、水路、経路、全ての個別設定を解除。\n" +
                    "▪ <自転車タブ>：市内全体の自転車道と歩行者・自転車共用道で、自転車の制限速度を設定。100% = ゲーム標準、200%で2倍。\n" +
                    "▪ 自転車道の<個別設定>を優先。\n" +
                    "▪ 変更後は<セーブ>して再ロード時に保持。"
                },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.UsageText)), string.Empty },

                // About
                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.NameText)), "Mod" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.NameText)), string.Empty },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.VersionText)), "バージョン" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.VersionText)), string.Empty },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.OpenParadox)), "Paradox Mods" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.OpenParadox)), "作者の Paradox Mods ページを開きます。" },

                // Debug
                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.DebugReportToLog)), "デバッグレポートをログへ" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.DebugReportToLog)),
                    "<通常プレイでは不要です。>\n" +
                    "Logs/AllSpeedLimits.log に一度だけレポートを書き込みます。"
                },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.RoadsideReportToLog)), "道路設備レポート" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.RoadsideReportToLog)),
                    "<通常プレイでは不要です。>\n" +
                    "道路が生成した設備と街灯の概要を Logs/AllSpeedLimits.log に出力します。"
                },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.RoadPrefabReportToLog)), "道路タイプレポート" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.RoadPrefabReportToLog)),
                    "<通常プレイでは不要です。>\n" +
                    "道路タイプと街灯の分類一覧を Logs/AllSpeedLimits.log に出力します。"
                },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.RoadOverrideProbeToLog)), "個別設定の診断" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.RoadOverrideProbeToLog)),
                    "<通常プレイでは不要です。>\n" +
                    "速度ツールで道路を選択して一度押し、道路を編集した後でもう一度押します。結果は Logs/AllSpeedLimits.log に出力されます。"
                },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.OpenLog)), "ログを開く" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.OpenLog)),
                    "<Logs/AllSpeedLimits.log> を開きます。ファイルがない場合は Logs フォルダーを開きます。" },
            };
        }

        public void Unload()
        {
        }
    }
}
