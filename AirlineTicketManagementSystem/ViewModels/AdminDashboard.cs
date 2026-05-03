using System;
using System.Collections.Generic;

namespace AirlineTicketManagementSystem.ViewModels
{
    public class AdminDashboardVM
    {
        // ================= KPI =================

        public decimal DoanhThuThang { get; set; }
        public decimal DoanhThuThangTruoc { get; set; }
        public double TyLeTangTruongDoanhThu { get; set; }

        public int TongVeDaBan { get; set; }
        public int TongVe { get; set; }
        public double TyLeLapDay { get; set; }

        public int TongVeCon { get; set; }
        public bool CanhBaoSapHetVe { get; set; }

        public int SoLuongVeNhap { get; set; }
        public decimal TongTienNhap { get; set; }

        public int TongNhanVien { get; set; }
        public int NhanVienDangHoatDong { get; set; }

        public int TongTaiKhoan { get; set; }
        public int TaiKhoanBiKhoa { get; set; }
        public int TaiKhoanMoi { get; set; }
        public List<int> TaiKhoanMoi7Ngay { get; set; } = new();
        public List<double> Revenue7Days { get; set; } = new();
        public List<string> Last7DaysLabels { get; set; } = new();

        // ================= CHART =================

        public List<string> NgayTrongThang { get; set; } = new();
        public List<decimal> DoanhThuTheoNgay { get; set; } = new();

        public List<string> HangVeLabels { get; set; } = new();
        public List<decimal> DoanhThuPhoThong { get; set; } = new();
        public List<decimal> DoanhThuPhoThongCaoCap { get; set; } = new();
        public List<decimal> DoanhThuThuongGia { get; set; } = new();
        public List<decimal> DoanhThuHangNhat { get; set; } = new();

        public int VeDaBan { get; set; }
        public int VeConTrong { get; set; }

        public List<TopChuyenBayVM> TopChuyenBays { get; set; } = new();


        // ================= TABLE =================

        public List<HoaDonGanDayVM> HoaDonGanDays { get; set; } = new();
        public List<ChuyenBaySapBayVM> ChuyenBaySapBays { get; set; } = new();


        // ================= WARNING =================

        public List<CanhBaoVM> CanhBaos { get; set; } = new();
        public List<TonKhoVM> TonKhoTheoChuyenBay { get; set; } = new();
    }


    public class TopChuyenBayVM
    {
        public string TenChuyenBay { get; set; }
        public int SoVeDaBan { get; set; }
    }

    public class HoaDonGanDayVM
    {
        public int MaHoaDon { get; set; }
        public string TenKhachHang { get; set; }
        public string TenNhanVien { get; set; }
        public DateTime NgayLap { get; set; }
        public decimal ThanhTien { get; set; }
        public string TrangThai { get; set; }
    }

    public class ChuyenBaySapBayVM
    {
        public string TenChuyenBay { get; set; }
        public string TuyenBay { get; set; }
        public DateTime NgayBay { get; set; }
        public int VeConLai { get; set; }
    }

    public class CanhBaoVM
    {
        public string Loai { get; set; }      // Ví dụ: "Hệ thống", "Bảo mật", "Kho"
        public string NoiDung { get; set; }
        public string MucDo { get; set; }     // "Cao", "Trung binh", "Thấp" để tô màu
        public DateTime ThoiGian { get; set; }
        public string NguoiThucHien { get; set; }
        public string HanhDong { get; set; }
    }

    public class TonKhoVM
    {
        public string TenChuyenBay { get; set; }
        public int TongVe { get; set; }
        public int VeDaBan { get; set; }
        public int VeCon => TongVe - VeDaBan;
    }
}