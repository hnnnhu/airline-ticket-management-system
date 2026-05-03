using System;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation; // THÊM DÒNG NÀY
using AirlineTicketManagementSystem.Enums;
using System.Collections.Generic;

namespace AirlineTicketManagementSystem.ViewModels
{
    public class LeaveQuotaViewModel
    {
        public decimal TongPhepNam { get; set; } = 12;
        public decimal DaDung { get; set; }
        public decimal ConLai => TongPhepNam - DaDung;
        public int NamHienTai { get; set; } = DateTime.Now.Year;
    }

    public class CreateLeaveRequestViewModel : IValidatableObject
    {
        [Required(ErrorMessage = "Vui lòng chọn loại nghỉ phép.")]
        [Display(Name = "Loại nghỉ")]
        public LoaiNghiPhep LoaiNghi { get; set; } = LoaiNghiPhep.NghiPhepNam;

        [Required(ErrorMessage = "Vui lòng chọn ngày bắt đầu.")]
        [DataType(DataType.Date)]
        [Display(Name = "Từ ngày")]
        public DateTime NgayBatDau { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn ngày kết thúc.")]
        [DataType(DataType.Date)]
        [Display(Name = "Đến ngày")]
        public DateTime NgayKetThuc { get; set; }

        public bool NghiNuaNgay { get; set; } = false;

        // [ValidateNever] CHẶN ASP.NET CORE TỰ ĐỘNG SINH RA LỖI "REQUIRED" BẰNG TIẾNG ANH
        [ValidateNever]
        public string? BuoiNghi { get; set; }

        public decimal SoNgayNghi { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập lý do nghỉ phép.")]
        [MaxLength(500, ErrorMessage = "Lý do không được vượt quá 500 ký tự.")]
        [Display(Name = "Lý do nghỉ")]
        public string LyDo { get; set; }

        public int MaNguoiDuyet { get; set; }
        public string TenNguoiDuyet { get; set; }

        [DataType(DataType.Upload)]
        [Display(Name = "File đính kèm")]
        public IFormFile FileDinhKem { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (NgayKetThuc.Date < NgayBatDau.Date)
            {
                yield return new ValidationResult(
                    "Ngày kết thúc không được nhỏ hơn ngày bắt đầu.",
                    new[] { nameof(NgayKetThuc) });
            }

            if (NgayBatDau.Date < DateTime.Today)
            {
                yield return new ValidationResult(
                    "Không thể chọn ngày nghỉ trong quá khứ.",
                    new[] { nameof(NgayBatDau) });
            }

            if (LoaiNghi == LoaiNghiPhep.NghiOm && FileDinhKem == null)
            {
                yield return new ValidationResult(
                    "Vui lòng đính kèm giấy tờ/chẩn đoán của bác sĩ khi xin nghỉ ốm.",
                    new[] { nameof(FileDinhKem) });
            }

            // Xử lý Validation thủ công cho Nửa ngày
            if (NghiNuaNgay)
            {
                if (string.IsNullOrEmpty(BuoiNghi))
                {
                    yield return new ValidationResult(
                        "Vui lòng chọn ca nghỉ (Sáng/Chiều) khi nghỉ nửa ngày.",
                        new[] { nameof(BuoiNghi) });
                }

                if (NgayBatDau.Date != NgayKetThuc.Date)
                {
                    yield return new ValidationResult(
                        "Nghỉ nửa ngày chỉ áp dụng cho 1 ngày duy nhất.",
                        new[] { nameof(NgayKetThuc) });
                }
            }
        }
    }

    public class LeaveRequestHistoryViewModel
    {
        public int MaDonNghiPhep { get; set; }

        public string ThoiGianNghi =>
            NgayBatDau.Month == NgayKetThuc.Month && NgayBatDau.Year == NgayKetThuc.Year
            ? $"{NgayBatDau:dd}-{NgayKetThuc:dd/MM}"
            : $"{NgayBatDau:dd/MM} - {NgayKetThuc:dd/MM}";

        public DateTime NgayBatDau { get; set; }
        public DateTime NgayKetThuc { get; set; }
        public decimal SoNgayNghi { get; set; }
        public LoaiNghiPhep LoaiNghi { get; set; }
        public TrangThaiDonNghiPhep TrangThai { get; set; }

        public string BadgeColor => TrangThai switch
        {
            TrangThaiDonNghiPhep.DaDuyet => "bg-success text-white",
            TrangThaiDonNghiPhep.TuChoi => "bg-danger text-white",
            TrangThaiDonNghiPhep.ChoDuyet => "bg-warning text-dark",
            TrangThaiDonNghiPhep.YeuCauChinhSua => "bg-info text-white",
            _ => "bg-secondary text-white"
        };

        public string TrangThaiText => TrangThai switch
        {
            TrangThaiDonNghiPhep.ChoDuyet => "Chờ duyệt",
            TrangThaiDonNghiPhep.DaDuyet => "Đã duyệt",
            TrangThaiDonNghiPhep.TuChoi => "Từ chối",
            TrangThaiDonNghiPhep.YeuCauChinhSua => "Yêu cầu sửa",
            _ => "Không xác định"
        };
    }

    public class LeavePageViewModel
    {
        public LeaveQuotaViewModel QuotaSummary { get; set; }
        public CreateLeaveRequestViewModel LeaveForm { get; set; }
        public List<LeaveRequestHistoryViewModel> RecentRequests { get; set; }
    }
}