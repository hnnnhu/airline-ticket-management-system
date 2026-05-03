using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AirlineTicketManagementSystem.ViewModels.Promotions
{
    // =========================================================================
    // 1. ENUMS (Chuẩn hóa 100% theo UI Spec)
    // =========================================================================
    public enum PromotionStatus
    {
        Draft,      // Trạng thái lưu nháp (Tương ứng action [Lưu])
        Active,     // Đang chạy
        Scheduled,  // Sắp chạy (Chờ đến ngày)
        Expired,    // Đã hết hạn
        Disabled    // Đã tắt (Manual)
    }

    public enum PromotionType
    {
        DiscountPercent,    // %
        DiscountAmount,     // Fixed / Số tiền cố định
        Voucher,            // Voucher code
        Combo               // Combo
    }

    public enum SortDirection
    {
        Ascending,
        Descending
    }

    // =========================================================================
    // 2. VIEWMODELS CHO MÀN HÌNH DANH SÁCH & BỘ LỌC (Filter Bar & Data Table)
    // =========================================================================

    public class PromotionFilterViewModel
    {
        // 3.1 Search & 3.2, 3.3, 3.4 Filters
        public string SearchTerm { get; set; } // Debounce 500ms frontend
        public PromotionStatus? Status { get; set; }
        public PromotionType? Type { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }

        // Paging (2. Layout - Pagination)
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 20;

        // Sorting (4.2 UI Table - Sortable: Name, Start Date, Status)
        public string SortBy { get; set; } = "StartDate"; // Default sort
        public SortDirection SortDirection { get; set; } = SortDirection.Descending;
    }

    public class PromotionListItemViewModel
    {
        // 4.1 Columns
        public int MaKM { get; set; }

        public string Ten { get; set; }
        public string Code { get; set; }

        public PromotionType Type { get; set; }
        public string GiaTriDisplay { get; set; } // Trả về dạng string: "-10%" hoặc "-200,000đ"

        public DateTime NgayBatDau { get; set; }
        public DateTime NgayKetThuc { get; set; }

        public PromotionStatus TrangThai { get; set; }

        // Giới hạn sử dụng (Usage: 120 / 500)
        public int SoLanDaSuDung { get; set; } = 0;
        public int? TongGioiHan { get; set; }// Null = Không giới hạn
    }

    public class PromotionListPagedViewModel
    {
        public PromotionFilterViewModel Filter { get; set; }
        public IEnumerable<PromotionListItemViewModel> Items { get; set; }
        public int TotalRecords { get; set; }
        public int TotalPages => (int)Math.Ceiling((double)TotalRecords / Filter.PageSize);
    }

    // =========================================================================
    // 3. VIEWMODELS CHO TẠO/SỬA (FORM UI) - Kèm Validation (Mục 6 & 14)
    // =========================================================================

    public class PromotionMutateViewModel : IValidatableObject
    {
        public int? MaKM { get; set; } // Null = Tạo mới, Có giá trị = Cập nhật

        // --- 6.1. Thông tin cơ bản ---
        [Required(ErrorMessage = "Tên chương trình là bắt buộc")]
        [MaxLength(200, ErrorMessage = "Tên chương trình tối đa 200 ký tự")]
        [Display(Name = "Tên chương trình")]
        public string Ten { get; set; }

        [MaxLength(50)]
        [Display(Name = "Mã chương trình (Để trống hệ thống tự sinh)")]
        public string Code { get; set; }

        [MaxLength(1000)]
        [Display(Name = "Mô tả")]
        public string MoTa { get; set; }

        // --- 6.2. Điều kiện áp dụng ---
        [Display(Name = "Hãng bay áp dụng")]
        public List<int> MaHangHangKhongApDungs { get; set; }

        [Display(Name = "Tuyến bay áp dụng")]
        public List<int> MaTuyenBayApDungs { get; set; }

        [Display(Name = "Hạng vé áp dụng")]
        public List<int> MaHangVeApDungs { get; set; }

        [Display(Name = "Loại khách hàng áp dụng")]
        public List<int> MaLoaiKhachApDungs { get; set; }

        // --- 6.3. Giá trị khuyến mãi ---
        [Required(ErrorMessage = "Vui lòng chọn loại khuyến mãi")]
        [Display(Name = "Loại khuyến mãi")]
        public PromotionType LoaiKhuyenMai { get; set; }

        [Range(0, 100, ErrorMessage = "Phần trăm giảm phải từ 0 đến 100")]
        [Display(Name = "Phần trăm (%)")]
        public double? PhanTramGiam { get; set; }

        [Display(Name = "Số tiền cố định (Fixed Value)")]
        public decimal? SoTienGiam { get; set; }

        // --- 6.4. Thời gian ---
        [Required(ErrorMessage = "Vui lòng chọn ngày bắt đầu")]
        [Display(Name = "Ngày bắt đầu")]
        public DateTime NgayBatDau { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn ngày kết thúc")]
        [Display(Name = "Ngày kết thúc")]
        public DateTime NgayKetThuc { get; set; }

        // --- 6.5. Giới hạn sử dụng ---
        [Range(1, int.MaxValue, ErrorMessage = "Tổng số lượt phải lớn hơn 0")]
        [Display(Name = "Tổng số lượt")]
        // Đổi tên từ TongSoLuot thành TongGioiHan
        public int? TongGioiHan { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Số lượt/user phải lớn hơn 0")]
        [Display(Name = "Số lượt / User")]
        public int? SoLuotTrenUser { get; set; }
        public int SoLanDaSuDung { get; set; }

        // --- Validation Logic (Mục 14) ---
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            // 1. Validate Date: End > Start
            if (NgayKetThuc <= NgayBatDau)
            {
                yield return new ValidationResult(
                    "Ngày kết thúc phải lớn hơn ngày bắt đầu.",
                    new[] { nameof(NgayKetThuc) }
                );
            }

            // 2. Validate Value dựa trên Type
            if (LoaiKhuyenMai == PromotionType.DiscountPercent)
            {
                if (!PhanTramGiam.HasValue || PhanTramGiam <= 0)
                {
                    yield return new ValidationResult(
                        "Vui lòng nhập phần trăm giảm giá (lớn hơn 0).",
                        new[] { nameof(PhanTramGiam) }
                    );
                }
            }
            else if (LoaiKhuyenMai == PromotionType.DiscountAmount)
            {
                if (!SoTienGiam.HasValue || SoTienGiam <= 0)
                {
                    yield return new ValidationResult(
                        "Vui lòng nhập số tiền giảm cố định (lớn hơn 0).",
                        new[] { nameof(SoTienGiam) }
                    );
                }
            }
        }
    }

    // =========================================================================
    // 4. VIEWMODELS HỖ TRỢ BULK ACTION (Mục 5 & 8.4)
    // =========================================================================

    public class PromotionBulkActionRequestVM
    {
        [Required]
        public List<int> PromotionIds { get; set; }

        [Required]
        public BulkActionType Action { get; set; }
    }

    public enum BulkActionType
    {
        Activate,
        Disable,
        Delete
    }
}