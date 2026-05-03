using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using AirlineTicketManagementSystem.Models;

namespace AirlineTicketManagementSystem.ViewModels.Inventory
{
    /// <summary>
    /// ViewModel tổng thể cho phân hệ Quản lý Giao dịch Kho (Xuất / Nhập / Thẻ kho)
    /// </summary>
    public class StockTransactionViewModel
    {
        // =============================================
        // PHẦN A: PROPERTIES TRẠNG THÁI GIAO DIỆN
        // =============================================

        public StockSummary DashboardSummary { get; set; } = new StockSummary();
        public TransactionFilter Filter { get; set; } = new TransactionFilter();

        // Danh sách giao dịch (Dùng chung cho cả Xuất và Nhập)
        public PagedResult<TransactionListItemViewModel> PagedTransactions { get; set; } = new PagedResult<TransactionListItemViewModel>();

        // Dùng khi xem Thẻ Kho (Lịch sử biến động của 1 kho vé cụ thể)
        public StockLedgerViewModel StockLedger { get; set; }

        // Dữ liệu Dropdown để lọc
        public List<HangHangKhong> Airlines { get; set; } = new List<HangHangKhong>();
        public List<SanBay> Airports { get; set; } = new List<SanBay>();


        // =============================================
        // PHẦN B: ĐỊNH NGHĨA CÁC LỚP (CLASSES DECLARATION)
        // =============================================

        #region 1. DASHBOARD & FILTER MODELS

        public class StockSummary
        {
            public int TotalTicketsImportedThisMonth { get; set; }
            public int TotalTicketsExportedThisMonth { get; set; }
            public decimal TotalImportValue { get; set; }
            public decimal TotalExportValue { get; set; }
            public int LowStockAlertCount { get; set; } // Số lượng chuyến bay sắp hết vé
        }

        public class TransactionFilter
        {
            public string TransactionType { get; set; } // "IMPORT" (Nhập) hoặc "EXPORT" (Xuất)
            public string ReceiptCode { get; set; } // Mã phiếu
            public DateTime? FromDate { get; set; }
            public DateTime? ToDate { get; set; }
            public int? NhanVienPhuTrachId { get; set; }
            public string Status { get; set; } // Draft, Completed, Cancelled
            public int CurrentPage { get; set; } = 1;
            public int PageSize { get; set; } = 20;
        }

        #endregion

        #region 2. DANH SÁCH & CHI TIẾT GIAO DỊCH (READ MODELS)

        public class TransactionListItemViewModel
        {
            public int TransactionId { get; set; }
            public string TransactionCode => $"{TransactionType}-{TransactionId:D6}";
            public string TransactionType { get; set; } // "IMPORT" | "EXPORT"
            public DateTime TransactionDate { get; set; }
            public string CreatedBy { get; set; } // Tên nhân viên
            public int TotalQuantity { get; set; }
            public decimal TotalValue { get; set; }
            public string Note { get; set; }
            public string Status { get; set; }
        }

        public class ImportReceiptDetailViewModel
        {
            public int MaPhieuNhap { get; set; }
            public string NhanVienNhan { get; set; }
            public DateTime NgayNhap { get; set; }
            public string GhiChu { get; set; }
            public string TrangThai { get; set; }
            public decimal TongTien { get; set; }

            public List<ReceiptItemDetail> Items { get; set; } = new List<ReceiptItemDetail>();
        }

        public class ReceiptItemDetail
        {
            public string FlightCode { get; set; }
            public string AirlineName { get; set; }
            public string ServiceClass { get; set; }
            public int Quantity { get; set; }
            public decimal UnitPrice { get; set; }
            public decimal TotalPrice => Quantity * UnitPrice;
        }

        #endregion

        #region 3. THẺ KHO (STOCK LEDGER) - TRUY VẾT BIẾN ĐỘNG

        /// <summary>
        /// Theo dõi biến động nhập/xuất của một kho vé (1 chuyến bay + 1 hạng dịch vụ)
        /// </summary>
        public class StockLedgerViewModel
        {
            public int MaKhoVe { get; set; }
            public string FlightCode { get; set; }
            public string ServiceClass { get; set; }
            public int OpeningBalance { get; set; } // Tồn đầu kỳ
            public int ClosingBalance { get; set; } // Tồn cuối kỳ

            public List<LedgerEntry> Entries { get; set; } = new List<LedgerEntry>();
        }

        public class LedgerEntry
        {
            public DateTime Date { get; set; }
            public string DocumentRef { get; set; } // Mã chứng từ (Mã phiếu nhập / Mã hóa đơn bán)
            public string Description { get; set; } // Diễn giải (Nhập từ hãng / Bán cho khách H / Khách trả vé)
            public int QuantityIn { get; set; } // SL Nhập
            public int QuantityOut { get; set; } // SL Xuất
            public int RunningTotal { get; set; } // Tồn lũy kế sau giao dịch
        }

        #endregion

        #region 4. INPUT MODELS (CHO CREATE / UPDATE FORMS)

        /// <summary>
        /// Payload dùng khi user submit Form Lập Phiếu Nhập Vé
        /// </summary>
        public class CreateImportReceiptInputModel
        {
            // Bỏ [Required] để Controller tự lấy từ Session, tránh lỗi ModelState.IsValid
            public int MaNV { get; set; }

            public string? GhiChu { get; set; }

            [Required(ErrorMessage = "Phải có ít nhất 1 dòng chi tiết.")]
            [MinLength(1, ErrorMessage = "Phải có ít nhất 1 dòng chi tiết.")]
            public List<ImportReceiptItemInput> Items { get; set; } = new List<ImportReceiptItemInput>();
        }

        public class ImportReceiptItemInput
        {
            [Required(ErrorMessage = "Vui lòng chọn chuyến bay.")]
            public int MaChuyenBay { get; set; }

            [Required(ErrorMessage = "Vui lòng chọn hạng dịch vụ.")]
            public int MaHangDichVu { get; set; }

            [Required]
            [Range(1, 1000, ErrorMessage = "Số lượng nhập phải từ 1 đến 1000.")]
            public int SoLuong { get; set; }

            [Required]
            [Range(0, double.MaxValue, ErrorMessage = "Đơn giá không hợp lệ.")]
            public decimal DonGiaNhap { get; set; }

            // Danh sách số ghế vật lý (nếu có yêu cầu nhập đích danh số ghế từ hãng)
            // Có thể là chuỗi cách nhau dấu phẩy: "1A, 1B, 1C"
            public string? DanhSachSoGhe { get; set; }
        }

        /// <summary>
        /// Payload dùng khi xuất vé thủ công (ví dụ: Xuất trả hãng, xuất nội bộ)
        /// Lưu ý: Xuất bán cho khách hàng thường được tự động trigger qua hệ thống Hóa Đơn (Order/Invoice)
        /// </summary>
        public class CreateExportReceiptInputModel
        {
            // Bỏ [Required] tương tự như Form Nhập để dùng Session
            public int MaNV { get; set; }

            [Required(ErrorMessage = "Vui lòng chọn lý do xuất kho.")]
            public string LyDoXuat { get; set; } // Xuất trả hãng, Hủy do lỗi...

            public string? GhiChu { get; set; }

            public List<ExportReceiptItemInput> Items { get; set; } = new List<ExportReceiptItemInput>();
        }

        public class ExportReceiptItemInput
        {
            [Required]
            public int MaKhoVe { get; set; }

            [Required]
            [Range(1, 1000, ErrorMessage = "Số lượng xuất phải lớn hơn 0.")]
            public int SoLuong { get; set; }
        }

        #endregion

        #region 5. SHARED HELPERS

        public class PagedResult<T>
        {
            public List<T> Items { get; set; } = new List<T>();
            public int TotalRecords { get; set; }
            public int CurrentPage { get; set; }
            public int PageSize { get; set; }
            public int TotalPages => (int)Math.Ceiling(TotalRecords / (double)(PageSize > 0 ? PageSize : 1));
        }

        #endregion
    }
}