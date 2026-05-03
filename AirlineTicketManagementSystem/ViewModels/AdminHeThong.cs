using System;
using System.Collections.Generic;
using AirlineTicketManagementSystem.Models;

namespace AirlineTicketManagementSystem.ViewModels
{
    public class AdminSystemViewModel
    {
        // ==========================================
        // 1. CHỈ SỐ TRẠNG THÁI HỆ THỐNG (STAT CARDS)
        // ==========================================
        public int TongSoTaiKhoan { get; set; }
        public int TaiKhoanDangHoatDong { get; set; }
        public int NhanVienMoiTrongThang { get; set; }
        public decimal DoanhThuHeThong { get; set; }

        // ==========================================
        // 2. HOẠT ĐỘNG GẦN ĐÂY (RECENT ACTIVITY)
        // Hiển thị: Tạo phiếu nhập, xuất vé, thanh toán...
        // ==========================================
        public List<SystemActivityItem> DanhSachHoatDong { get; set; }

        // ==========================================
        // 3. NHẬT KÝ TRUY CẬP (AUDIT / ACCESS LOG)
        // Hiển thị: Ai vừa đăng nhập, thiết bị nào
        // ==========================================
        public List<AccessLogItem> NhatKyTruyCap { get; set; }

        // ==========================================
        // 4. BỘ LỌC NGHIỆP VỤ (FILTERS)
        // ==========================================
        public List<string> DanhSachModules { get; set; } // ["Vé", "Hóa Đơn", "Nhân Sự", "Hệ Thống"]
        public string FilterModule { get; set; }
        public DateTime? FilterDate { get; set; }
    }

    // --- CLASS CHI TIẾT CHO TỪNG DÒNG LOG ---

    public class SystemActivityItem
    {
        public DateTime ThoiGian { get; set; }
        public string NguoiThucHien { get; set; }
        public string Module { get; set; } // Ví dụ: "Tài Chính", "Kho Vé", "Nhân Sự"
        public string HanhDong { get; set; } // "Lập hóa đơn", "Nhập vé", "Sửa lương"
        public string NoiDung { get; set; } // "Đã lập hóa đơn #HD102 cho khách hàng"
        public string MucDo { get; set; } // "success" (Xanh), "warning" (Cam), "danger" (Đỏ)
    }

    public class AccessLogItem
    {
        public string Username { get; set; }
        public string TenNhanVien { get; set; }
        public DateTime ThoiGianVao { get; set; }
        public string IPAddress { get; set; } // Giả lập để tăng tính chuyên nghiệp
        public string TrangThai { get; set; } // "Thành công", "Thất bại"
    }
}