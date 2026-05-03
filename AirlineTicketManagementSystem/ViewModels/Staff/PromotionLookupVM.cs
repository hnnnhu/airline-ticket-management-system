using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;

namespace AirlineTicketManagementSystem.ViewModels.Staff
{
    [Area("Staff")]
    public class PromotionLookupVM
    {
        public bool IsLoading { get; set; }

        // --- CỘT 1: CUSTOMER CONTEXT (Nâng cấp Weight & Trục ổn định) ---
        public CustomerContextVM? Customer { get; set; }

        // --- CỘT 2: PROMOTION LIST & FILTERS (Hỗ trợ 8px Grid & Card Active State) ---
        public PromotionFilterVM Filters { get; set; } = new();
        public List<PromotionCardVM> Promotions { get; set; } = [];

        // --- CỘT 3: PROMOTION DETAIL (Giảm nhiễu, Tái cấu trúc Rule Engine) ---
        public PromotionDetailVM? SelectedPromotion { get; set; }

        // --- SMART UX LAYER ---
        public List<RecommendationVM> Recommendations { get; set; } = [];
        public RealTimeValidationVM Validation { get; set; } = new();
    }

    #region --- CỘT 1: CUSTOMER CONTEXT ---
    public class CustomerContextVM
    {
        public required string Id { get; set; }
        public string? AvatarUrl { get; set; }
        public required string Name { get; set; }

        // Hỗ trợ hiển thị Badge tier khách hàng
        public string Tier { get; set; } = "Standard";
        public string TierSemanticColor => Tier switch
        {
            "VIP" => "primary",     // #1E40AF
            "Gold" => "warning",    // #D97706
            _ => "neutral"          // #475569
        };

        public decimal LifetimeValue { get; set; }
        public DateTime? LastPurchaseDate { get; set; }

        public string RfmScore { get; set; } = string.Empty;

        public int EligiblePromoCount { get; set; }
        public int ExpiringSoonCount { get; set; }
    }
    #endregion

    #region --- CỘT 2: PROMOTION LIST & FILTERS ---
    public class PromotionFilterVM
    {
        public string? SearchKeyword { get; set; }
        public string? SelectedStatus { get; set; }
        public DateTime? ValidAtDate { get; set; }

        public List<int> MaHangHangKhongIds { get; set; } = [];
        public List<int> MaHangDichVuIds { get; set; } = [];
        public int? MaChuyenBayId { get; set; }

        public double? MinDiscountPercent { get; set; }
        public int? TargetMaKH { get; set; }
    }

    public class PromotionCardVM
    {
        public int MaKM { get; set; }
        public required string Title { get; set; }
        public string Description { get; set; } = string.Empty;
        public string TrangThai { get; set; } = string.Empty;

        public DateTime NgayBatDau { get; set; }
        public DateTime NgayKetThuc { get; set; }

        // --- FIX FOCAL POINT & ACTIVE STATE ---
        public bool IsSelected { get; set; } // Nếu True -> Border 2px solid #2563EB, BG #EFF6FF, Title 700

        // --- FIX SEMANTIC COLOR & TYPE SCALE ---
        public bool IsActive => TrangThai == "Đang áp dụng";
        public string StatusColor => IsActive ? "success" : "neutral"; // Success: #16A34A

        // Tách riêng con số giảm giá để làm Visual Anchor (Badge lớn, Color: #1D4ED8, tabular-nums)
        public double DiscountValue { get; set; }
        public string DiscountUnit { get; set; } = "%"; // "%" hoặc "VND"

        public List<string> Tags { get; set; } = [];
        public bool IsEligible { get; set; }
    }
    #endregion

    #region --- CỘT 3: PROMOTION DETAIL (RULE ENGINE VISUALIZATION) ---
    public class PromotionDetailVM
    {
        public int MaKM { get; set; }
        public required string TenKM { get; set; }
        public string Status { get; set; } = string.Empty;
        public string SemanticStatusColor { get; set; } = "primary"; // #2563EB

        public double MaxPercent { get; set; }

        // --- FIX TÁI CẤU TRÚC RULE ENGINE UI ---
        // Thay vì dùng string đơn thuần, truyền list các rule đã được bóc tách cấu trúc
        public List<LogicRuleBlockVM> VisualRules { get; set; } = [];

        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string TimeRemainingText { get; set; } = string.Empty;
    }

    // Lớp này thay thế cho PromotionRuleDetailVM cũ để Frontend có thể render "Visual logic block"
    public class LogicRuleBlockVM
    {
        public int RuleId { get; set; }
        public bool IsSatisfied { get; set; } // Hiển thị checkmark xanh lá/xám thay vì text "Đạt/Không đạt" gây nhiễu

        // Phần IF (Danh sách các điều kiện liên kết bằng AND)
        public List<RuleConditionVM> Conditions { get; set; } = [];

        // Phần THEN (Kết quả)
        public RuleActionVM Action { get; set; } = new();
    }

    public class RuleConditionVM
    {
        // Ví dụ: Field = "Chuyến bay", Operator = "Bằng", Value = "VN123"
        // UI sẽ render: <span class="text-blue">IF</span> Chuyến bay <span class="text-gray">Bằng</span> <b>VN123</b>
        public required string Field { get; set; }
        public string Operator { get; set; } = "=";
        public required string Value { get; set; }
    }

    public class RuleActionVM
    {
        // Ví dụ: Type = "Giảm", Value = 20, Unit = "%"
        // UI sẽ render: <span class="text-green">THEN</span> Giảm <b>20%</b>
        public string Type { get; set; } = "Giảm";
        public double Value { get; set; }
        public string Unit { get; set; } = "%";
    }
    #endregion

    #region --- SMART UX LAYER ---
    public class RecommendationVM
    {
        public int MaKM { get; set; }
        public string Reason { get; set; } = string.Empty;

        // Áp dụng semantic color: High = primary/info (#2563EB), Medium = neutral
        public string Priority { get; set; } = "Medium";
    }

    public class RealTimeValidationVM
    {
        public bool IsApplyAllowed { get; set; }

        // Errors sẽ mặc định map với Semantic Color Error (#DC2626)
        public List<string> ErrorMessages { get; set; } = [];

        // Gợi ý Upsell
        public List<string> UpsellSuggestions { get; set; } = [];
    }
    #endregion
}