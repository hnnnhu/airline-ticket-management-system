using System;
using System.Collections.Generic;
using System.Linq;

using System;
using System.Collections.Generic;

namespace AirlineTicketManagementSystem.ViewModels

{
    // ==========================================================
    // 🟦 MODULE 1: VÉ & KHO (Inventory + Sales)
    // ==========================================================

    // 1. FILTER MODEL
    public class TicketFilterVM
    {
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }

        // THÊM DẤU ? VÀO STRING VÀ LIST
        public string? DateFilterType { get; set; }
        public List<string>? Statuses { get; set; }
        public int? FlightId { get; set; }

        public decimal? MinCostPrice { get; set; }
        public decimal? MaxCostPrice { get; set; }
        public decimal? MinSellPrice { get; set; }
        public decimal? MaxSellPrice { get; set; }
        public int? SellerId { get; set; }

        // THÊM DẤU ?
        public string? TicketCode { get; set; }
    }

    // 2. TABLE MODEL (Dữ liệu hiển thị trên lưới)
    public class TicketGridVM
        {
            public int TicketId { get; set; }           // Identity
            public string TicketCode { get; set; }      // Mã vé (SoGhe)
            public string FlightInfo { get; set; }      // Chuyến bay (VD: VN001 Hà Nội - TP.HCM)
            public string SeatClass { get; set; }       // Hạng ghế (Inventory)

            public DateTime ImportDate { get; set; }    // Ngày nhập kho
            public DateTime? SellDate { get; set; }     // Ngày bán (nếu có)

            public decimal CostPrice { get; set; }      // Giá vốn (Từ bảng ChiTietPhieuNhap)
            public decimal? SellPrice { get; set; }     // Giá bán (Từ bảng ChiTietHoaDon)
            public decimal? Profit => SellPrice.HasValue ? SellPrice.Value - CostPrice : null; // Lợi nhuận

            public string SellerName { get; set; }      // Nhân viên bán (Sales)
            public string Status { get; set; }          // Trạng thái (Tự động tính dựa trên SellDate)
        }

        // 3. DRILL-DOWN MODEL (Chi tiết vòng đời vé)
        public class TicketDetailVM
        {
            public int TicketId { get; set; }
            public string TicketCode { get; set; }

            // Timeline & Actor
            public DateTime ImportDate { get; set; }
            public string ImporterName { get; set; }    // Người nhập kho

            public DateTime? SellDate { get; set; }
            public string SellerName { get; set; }      // Người bán
            public string CustomerName { get; set; }    // Khách hàng mua vé

            // Audit Logs (Lịch sử chỉnh sửa)
            public List<TicketAuditLogVM> AuditLogs { get; set; } = new List<TicketAuditLogVM>();
        }

        public class TicketAuditLogVM
        {
            public DateTime ActionDate { get; set; }
            public string ActionType { get; set; }      // "Nhập", "Bán", "Đổi vé", "Hủy vé"
            public string ActorName { get; set; }
            public string Notes { get; set; }
        }


    // ==========================================================
    // 🟨 MODULE 2: QUẢN LÝ XUẤT NHẬP (Inventory Movement)
    // ==========================================================

    // 1. FILTER MODEL
    public class InventoryMovementFilterVM
    {
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }

        // THÊM DẤU ?
        public string? TransactionType { get; set; }
        public string? ReceiptCode { get; set; }
        public int? ActorId { get; set; }
        public string? Reason { get; set; }
    }

    // 2. TABLE MODEL (Dữ liệu danh sách phiếu)
    public class InventoryTransactionVM
        {
            public int TransactionId { get; set; }      // Identity (Mã phiếu)
            public string ReceiptCode { get; set; }
            public string TransactionType { get; set; } // Nhập / Xuất
            public string ItemType { get; set; }        // Loại vé / Chuyến bay
            public int TotalQuantity { get; set; }      // Tổng số lượng vé
            public DateTime TransactionDate { get; set; } // Ngày thực hiện
            public string ActorName { get; set; }       // Người thực hiện
            public string Reason { get; set; }          // Lý do
            public string Status { get; set; }          // Hoàn tất / Hủy
        }

        // 3. DRILL-DOWN MODEL (Chi tiết phiếu nhập/xuất)
        public class TransactionDetailVM
        {
            public int TransactionId { get; set; }
            public string ReceiptCode { get; set; }
            public string TransactionType { get; set; }
            public string ActorName { get; set; }
            public DateTime TransactionDate { get; set; }

            // Chi tiết danh sách vé thay đổi tồn kho
            public List<TransactionItemVM> Items { get; set; } = new List<TransactionItemVM>();

            // Audit log riêng cho phiếu này
            public string AuditNotes { get; set; }
        }

        public class TransactionItemVM
        {
            public string TicketCode { get; set; }
            public string SeatClass { get; set; }
            public decimal UnitPrice { get; set; }      // Giá đơn vị lúc nhập/xuất
        }


        // ==========================================================
        // 🟩 MODULE 3: NHÂN SỰ & LƯƠNG (HR & Payroll)
        // ==========================================================

        // 1. FILTER MODEL
        public class PayrollFilterVM
        {
            public int? Month { get; set; }
            public int? Year { get; set; }
            public int? DepartmentId { get; set; }      // Phòng ban / Vai trò

            // Advanced
            public int? EmployeeId { get; set; }
            public decimal? MinSalary { get; set; }
            public decimal? MaxSalary { get; set; }
            public int? MinTicketsSold { get; set; }    // Lọc theo hiệu suất
        }

        // 2. TABLE MODEL (Bảng lương tổng hợp)
        public class EmployeePayrollVM
        {
            public int PayrollId { get; set; }          // Identity (MaLuong)
            public int EmployeeId { get; set; }         // MaNV
            public string EmployeeName { get; set; }    // Tên nhân viên
            public string Department { get; set; }      // Vai trò (VD: Bán vé, Quản lý)

            public decimal BaseSalary { get; set; }     // Lương cơ bản
            public decimal Bonus { get; set; }          // Thưởng (Thuong)
            public decimal Commission { get; set; }     // Hoa hồng (Tính từ tổng số vé bán được)
            public decimal Deductions { get; set; }     // Khấu trừ (KhauTru)

            public int TicketsSold { get; set; }        // Số vé bán được trong tháng

            // Logic: Tổng lương = Base + Bonus + Commission - Deductions
            public decimal TotalSalary => (BaseSalary + Bonus + Commission) - Deductions;

            public string Status { get; set; }          // Đã trả / Chưa trả
        }

        // 3. DRILL-DOWN MODEL (Chi tiết lương & Hiệu suất)
        public class PayrollDetailVM
        {
            public int EmployeeId { get; set; }
            public string EmployeeName { get; set; }
            public int Month { get; set; }
            public int Year { get; set; }

            // Phân tích hiệu suất (Insight)
            public List<SoldTicketLogVM> SoldTickets { get; set; } = new List<SoldTicketLogVM>();
            public PaymentHistoryVM PaymentInfo { get; set; }
        }

        public class SoldTicketLogVM
        {
            public string TicketCode { get; set; }
            public DateTime SellDate { get; set; }
            public decimal TicketPrice { get; set; }
            public decimal CommissionEarned { get; set; } // Hoa hồng nhận được từ vé này
        }

        public class PaymentHistoryVM
        {
            public DateTime? PaymentDate { get; set; }
            public string PaymentMethod { get; set; }
            public string Status { get; set; }
        }


        // ==========================================================
        // 📤 MODULE CHUNG: EXPORT, REPORTS & SYSTEM STATES
        // ==========================================================

        // 1. EXPORT MODEL
        public class ExportRequestVM
        {
            public string Format { get; set; }          // "Excel", "PDF"
            public string Scope { get; set; }           // "CurrentFilter", "All"
            public string ModuleName { get; set; }      // "Inventory", "Movement", "Payroll"
            public List<string> SelectedColumns { get; set; } // Các cột người dùng chọn để xuất

            // Đính kèm Filter hiện tại dưới dạng JSON để server biết đang xuất data nào
            public string CurrentFilterJson { get; set; }
        }

        // 2. SAVED REPORT MODEL
        public class SavedReportVM
        {
            public int ReportId { get; set; }
            public string ReportName { get; set; }      // VD: "Báo cáo vé tháng 1"
            public string ModuleName { get; set; }      // Áp dụng cho module nào
            public string FilterJson { get; set; }      // Chuỗi JSON lưu cấu hình filter
            public DateTime CreatedAt { get; set; }
        }

        // 3. SYSTEM STATES (Wrapper trả về cho Frontend)
        public class ApiResponse<T>
        {
            public bool IsSuccess { get; set; }
            public string ErrorMessage { get; set; }    // Error (retry) state
            public T Data { get; set; }                 // Dữ liệu chính
            public bool IsEmpty => Data == null || (Data is IEnumerable<object> list && !list.Any()); // Empty state
        }
    }
