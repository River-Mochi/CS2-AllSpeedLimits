// <copyright file="LocaleVI.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// File: Localization/LocaleVI.cs
// Purpose: Vietnamese locale Options UI settings.

using System.Collections.Generic;
using Colossal;

namespace RoadRailSpeeds
{

    public sealed class LocaleVI : IDictionarySource
    {
        private readonly SpeedLimitsSetting m_Setting;

        public LocaleVI(SpeedLimitsSetting setting)
        {
            m_Setting = setting;
        }

        public IEnumerable<KeyValuePair<string, string>> ReadEntries(
            IList<IDictionaryEntryError> errors,
            Dictionary<string, int> indexCounts)
        {
            // Options menu title keeps English first for stable sorting.
            string title = $"{Mod.ModName} (Mọi giới hạn tốc độ)";

            return new Dictionary<string, string>
            {
                // Mod title and tabs
                { m_Setting.GetSettingsLocaleID(), title },
                { m_Setting.GetOptionTabLocaleID(SpeedLimitsSetting.kMainTab), "Thao tác" },
                { m_Setting.GetOptionTabLocaleID(SpeedLimitsSetting.kBicycleTab), "Xe đạp" },
                { m_Setting.GetOptionTabLocaleID(SpeedLimitsSetting.kAboutTab), "Giới thiệu" },

                // Groups
                { m_Setting.GetOptionGroupLocaleID(SpeedLimitsSetting.kDisplayGroup), "Tùy chọn hiển thị" },
                { m_Setting.GetOptionGroupLocaleID(SpeedLimitsSetting.kKeybindsGroup), "Phím tắt" },
                { m_Setting.GetOptionGroupLocaleID(SpeedLimitsSetting.kPersonalStatusGroup),     "Trạng thái xe cá nhân" },
                { m_Setting.GetOptionGroupLocaleID(SpeedLimitsSetting.kResetGroup), "Khôi phục mặc định game" },
                { m_Setting.GetOptionGroupLocaleID(SpeedLimitsSetting.kUsageGroup), "Cách dùng" },
                { m_Setting.GetOptionGroupLocaleID(SpeedLimitsSetting.kAboutInfoGroup), string.Empty },
                { m_Setting.GetOptionGroupLocaleID(SpeedLimitsSetting.kAboutLinksGroup), string.Empty },
                { m_Setting.GetOptionGroupLocaleID(SpeedLimitsSetting.kAboutDebugGroup), "Gỡ lỗi / Nhật ký" },

                // Optional invisible-network hotkey (unassigned by default).
                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.ToggleInvisibleMarkersBinding)), "Phím tắt mạng lưới ẩn" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.ToggleInvisibleMarkersBinding)), "Nhấp vào 'chưa đặt' rồi chọn phím. Dùng được cả khi đóng bảng ASL." },

                // Speed unit preference
                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.PanelButtonLocation)), "Vị trí nút bảng" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.PanelButtonLocation)), "Chọn góc trên bên phải hoặc trái, hoặc chỉ dùng menu mod chung (UMM)." },
                { m_Setting.GetEnumValueLocaleID(SpeedLimitsSetting.ButtonLocation.TopRight), "Góc trên bên phải + UMM (mặc định)" },
                { m_Setting.GetEnumValueLocaleID(SpeedLimitsSetting.ButtonLocation.TopLeft), "Góc trên bên trái + UMM" },
                { m_Setting.GetEnumValueLocaleID(SpeedLimitsSetting.ButtonLocation.UniversalMenu), "Chỉ menu mod chung (UMM)" },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.SpeedUnitPreference)), "Đơn vị tốc độ" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.SpeedUnitPreference)),
                    "Chọn đơn vị cho bảng và biển nổi.\n" +
                    "<AUTO> theo loại bản đồ:\n" +
                    "- EU = KM/H, NA = MPH.\n" +
                    "Chọn <KM/H hoặc MPH> để cố định kiểu hiển thị đó."
                },

                // Panel behavior
                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.SyncSliderWithSelection)), "Đồng bộ thanh trượt với đoạn chọn" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.SyncSliderWithSelection)),
                    "**[ ✓ ] Nên bật**\n" +
                    "Bật: bấm một đoạn sẽ đưa thanh trượt đến tốc độ hiện tại của đoạn đó thay vì bắt đầu từ 5.\n" +
                    "- Nếu chọn nhiều đoạn, đoạn đầu tiên vẫn đặt vị trí bắt đầu của thanh trượt.\n" +
                    "Tắt: bấm đoạn khác vẫn giữ mục tiêu thanh trượt trước đó."
                },

                // Slider increment
                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.PanelSliderIncrement)), "Bước thanh trượt" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.PanelSliderIncrement)),
                    "Đặt bước nhảy của thanh trượt trong bảng giới hạn tốc độ thành phố.\n" +
                    "<Mặc định = 10>"
                },

                // Tooltip font scale
                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.TooltipFontScale)), "Cỡ chữ trợ giúp" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.TooltipFontScale)),
                    "Mod này cho phép chữ lớn hơn trong ô trợ giúp khi trỏ chuột lên các tính năng giới hạn tốc độ.\n" +
                    "<Mặc định 115%>"
                },

                // Double speed display
                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.DoubleSpeedDisplay)), "Hiện tốc độ nhân đôi của game" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.DoubleSpeedDisplay)),
                    "<Tắt> hiển thị thang đơn giản hơn, thường gần với ký hiệu trên đường.\n" +
                    "<Bật> bảng và chữ nổi hiển thị thang tốc độ nội bộ cao hơn của game.\n" +
                    "Hữu ích nếu mod chú thích khác hoặc Scene Explorer hiện giá trị nội bộ nhân đôi của game và bạn muốn chúng khớp nhau.\n" +
                    "**Chỉ phần hiển thị thay đổi;** tốc độ đã lưu <không thật sự thay đổi>.\n" +
                    "Nếu thấy khó hiểu, cứ để Tắt. Xe vẫn di chuyển như nhau dù Bật hay Tắt.\n" +
                    "Lưu ý: <ký hiệu trên đường là hình trang trí> nên có thể không khớp dữ liệu tốc độ thật của mẫu game. Biển 35 mph có thể là ~31 mph. Game định nghĩa tốc độ đường theo hệ mét trước rồi mới chuyển đổi."
                },

                // Enum values
                { m_Setting.GetEnumValueLocaleID(SpeedLimitsSetting.SpeedUnit.Auto), "AUTO" },
                { m_Setting.GetEnumValueLocaleID(SpeedLimitsSetting.SpeedUnit.Metric), "KM/H" },
                { m_Setting.GetEnumValueLocaleID(SpeedLimitsSetting.SpeedUnit.Imperial), "MPH" },

                // Personal vehicle status
                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.StatusSummary1)), "Nhóm xe đạp" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.StatusSummary1)),
                    "Xe đạp và scooter điện.\n" +
                    "**Đang chạy** = có làn hiện tại (đang di chuyển).\n" +
                    "**Tổng đang đỗ** = gồm mọi cờ Parked ở mọi nơi, không chỉ bãi đỗ."
                },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.StatusSummary2)), "Nhóm ô tô" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.StatusSummary2)),
                    "Chỉ xe cá nhân (không gồm nhóm xe đạp).\n" +
                    "**Đang chạy** = có làn hiện tại (đang di chuyển).\n" +
                    "**Đang đỗ** = mọi **ParkedCar**, không chỉ bãi đỗ.\n" +
                    "Quét chỉ chạy khi menu Options mở, không chạy trong lúc chơi thành phố, nên không lo FPS."
                },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.StatusSummary3)), "Xe đỗ ẩn" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.StatusSummary3)),
                    "**Tổng ở biên OC** = xe trong nhóm ô tô có ParkedCar tại kết nối Outside City (OC).\n" +
                    "Một số thành phố có nhiều xe bị kẹt ở trạng thái đỗ tại kết nối Outside City.\n" +
                    "Dùng <Log hidden cars> để xem phân nhóm mẫu của xe ẩn."
                },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.LogBorderHiddenCars)), "Ghi log xe ẩn" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.LogBorderHiddenCars)),
                    "Ghi báo cáo một lần vào **Logs/AllSpeedLimits.log**.\n" +
                    "Có tổng số + phân nhóm Bucket A/B/C và số ID mẫu.\n" +
                    "Dùng mod Scene Explorer để nhảy tới ID thực thể Vehicle được liệt kê và kiểm tra."
                },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.OpenLogFromStatus)), "Mở log" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.OpenLogFromStatus)),
                    "Mở **Logs/AllSpeedLimits.log** nếu có.\n" +
                    "Nếu chưa tìm thấy file, sẽ mở thư mục Logs."
                },

                // Status fallback keys
                { "ASL_PERSONAL_STATUS_NOT_LOADED",     "Chưa tải trạng thái." },
                { "ASL_PERSONAL_STATS_NOT_AVAIL",       "Chưa có thành phố... ¯\\_(ツ)_/¯ ...Không có thống kê" },
                { "ASL_PERSONAL_STATS_CARS_NOT_AVAIL",  "chạy thành phố vài phút để có dữ liệu." },

                // Status rows
                { "ASL_PERSONAL_STATS_BIKES_ROW1", "{0} chạy | {1} xe đạp | {2} scooter | {3} / {4} đỗ/tổng" },
                { "ASL_PERSONAL_STATS_CARS_ROW2",  "{0} chạy | {1} đỗ | {2} tổng | {3} rơ moóc" },

                // Row3 shows TOTAL OC hidden
                { "ASL_PERSONAL_STATS_CARS_ROW3",  "{0} ẩn ở biên OC | cập nhật {1}" },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.ClearAllCustomSpeeds)), "Khôi phục tốc độ mặc định của game" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.ClearAllCustomSpeeds)),
                    "Dọn dẹp tùy chọn trước khi gỡ mod.\n" +
                    "<Chỉ> dùng mục này nếu bạn không muốn giữ tốc độ tùy chỉnh của mod này.\n" +
                    "Không bắt buộc để gỡ mod. Tốc độ tùy chỉnh vẫn có thể ở lại trong thành phố khi không có mod này.\n" +
                    "<============>\n" +
                    "\n" +
                    "Nút này khôi phục mặc định game đã biết ở mọi nơi mod đã áp dụng tốc độ tùy chỉnh.\n" +
                    "Sau khi xong, hãy tạo **BẢN LƯU MỚI** trước khi gỡ mod.\n" +
                    "Nếu gỡ mod mà không dùng mục này, tốc độ tùy chỉnh sẽ còn lại cho đến khi bạn đổi đường bộ, đường ray hoặc đường thủy."
                },

                { m_Setting.GetOptionWarningLocaleID(nameof(SpeedLimitsSetting.ClearAllCustomSpeeds)),
                    "Mục này khôi phục mọi giới hạn tốc độ tùy chỉnh do mod áp dụng về mặc định game đã biết.\n" +
                    "Không thể tự động hoàn tác.\n" +
                    "Sau khi xong, hãy lưu thành phố thành một bản lưu MỚI trước khi gỡ mod."
                },

                // Usage instructions
                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.ShowUsage)), "Hiện hướng dẫn" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.ShowUsage)), "Hiện ghi chú nhanh bên dưới." },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.UsageText)),
                    "<Bảng thành phố>\n" +
                    "▪ Nhấp chọn một đoạn hoặc kéo chọn nhiều đoạn. Đặt <Tốc độ mới>, rồi <Áp dụng>.\n" +
                    "▪ <Nút đặt sẵn> (số trong vòng tròn) áp dụng ngay, không cần nút Áp dụng.\n" +
                    "▪ <Đặt lại> khôi phục các đoạn đã chọn.\n" +
                    "▪ <Mạng lưới ẩn>: nút nét đứt hiện/ẩn đường và lối đi ẩn.\n" +
                    "<Toàn thành phố>\n" +
                    "▪ Chọn nhóm đường rồi áp dụng tốc độ mới.\n" +
                    "▪ <Nút đặt lại màu đỏ>: đường bộ, đường sắt, đường thủy, lối đi hoặc tất cả xóa tốc độ tùy chỉnh tương ứng.\n" +
                    "▪ <Tab Xe đạp>: Đặt giới hạn tốc độ xe đạp trên đường xe đạp và đường dùng chung trong toàn thành phố. 100% = mặc định; 200% gấp đôi giới hạn.\n" +
                    "▪ <Chỉnh riêng đường xe đạp> được ưu tiên.\n" +
                    "▪ <Lưu thành phố> để giữ thay đổi khi tải lại."
                },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.UsageText)), string.Empty },

                // About
                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.NameText)), "Mod" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.NameText)), string.Empty },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.VersionText)), "Phiên bản" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.VersionText)), string.Empty },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.OpenParadox)), "Paradox Mods" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.OpenParadox)), "Mở trang Paradox Mods của tác giả." },

                // Debug
                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.DebugReportToLog)), "Ghi báo cáo gỡ lỗi vào nhật ký" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.DebugReportToLog)),
                    "<Không cần cho chơi bình thường.>\n" +
                    "Ghi một báo cáo một lần vào Logs/AllSpeedLimits.log."
                },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.RoadsideReportToLog)), "Báo cáo thiết bị ven đường" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.RoadsideReportToLog)),
                    "<Không cần cho chơi bình thường.>\n" +
                    "Ghi tổng hợp thiết bị do đường tạo ra và đèn đường vào Logs/AllSpeedLimits.log."
                },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.RoadPrefabReportToLog)), "Báo cáo loại đường" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.RoadPrefabReportToLog)),
                    "<Không cần cho chơi bình thường.>\n" +
                    "Ghi danh sách loại đường và nhóm đèn đường vào Logs/AllSpeedLimits.log."
                },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.RoadOverrideProbeToLog)), "Chẩn đoán thiết lập riêng" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.RoadOverrideProbeToLog)),
                    "<Không cần cho chơi bình thường.>\n" +
                    "Chọn đường bằng công cụ tốc độ, nhấn một lần, sửa các đường đó rồi nhấn lại. Kết quả trong Logs/AllSpeedLimits.log."
                },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.OpenLog)), "Mở nhật ký" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.OpenLog)),
                    "Mở <Logs/AllSpeedLimits.log>. Nếu tệp không tồn tại, sẽ mở thư mục Logs." },
            };
        }

        public void Unload()
        {
        }
    }
}
