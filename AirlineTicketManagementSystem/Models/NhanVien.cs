using AirlineTicketManagementSystem.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AirlineTicketManagementSystem.Models
{
    [Table("NhanVien")]
    public class NhanVien
    {
        [Key]
        public int MaNV { get; set; }

        [Required]
        public int MaTaiKhoan { get; set; }

        // MỚI: Khóa ngoại chỉ định ai là người quản lý trực tiếp của nhân viên này
        public int? MaNguoiQuanLy { get; set; }

        [Required]
        [MaxLength(50)]
        public string Ho { get; set; }

        [Required]
        [MaxLength(50)]
        public string Ten { get; set; }

        [MaxLength(10)]
        public string GioiTinh { get; set; }

        public DateTime? NgaySinh { get; set; }

        [MaxLength(12)]
        public string CCCD { get; set; }

        [MaxLength(15)]
        public string SDT { get; set; }

        [MaxLength(100)]
        public string Email { get; set; }

        [MaxLength(200)]
        public string DiaChi { get; set; }

        public DateTime NgayVaoLam { get; set; }

        public string Avatar { get; set; }

        public decimal? LuongCoBan { get; set; }

        [Column("TrangThaiEnum")]
        public TrangThaiNhanVien TrangThai { get; set; }

        // ======================
        // Navigation Properties
        // ======================

        [ForeignKey("MaTaiKhoan")]
        public TaiKhoan TaiKhoan { get; set; }

        // MỚI: Liên kết với Quản lý và Nhân viên cấp dưới
        [ForeignKey("MaNguoiQuanLy")]
        public NhanVien NguoiQuanLy { get; set; }
        public ICollection<NhanVien> NhanVienCapDuois { get; set; } // Danh sách lính của người này (nếu họ là quản lý)

        // Các liên kết cũ
        public ICollection<Luong> Luongs { get; set; }
        public ICollection<DonNghiPhep> DonXinNghis { get; set; }
        public ICollection<DonNghiPhep> DonDaDuyets { get; set; }
        public ICollection<HoaDon> HoaDons { get; set; }
        public ICollection<PhieuNhapVe> PhieuNhapVes { get; set; }

        // MỚI: Liên kết với các bảng vừa tạo để khép kín hệ thống HRM
        public ICollection<ChamCong> ChamCongs { get; set; }
        public ICollection<NghiPhepNam> NghiPhepNams { get; set; }
    }
}