using AirlineTicketManagementSystem.Data;
using AirlineTicketManagementSystem.Enums;
using AirlineTicketManagementSystem.Models;
using AirlineTicketManagementSystem.ViewModels.Staff; // Thêm thư viện chứa ViewModel
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AirlineTicketManagementSystem.Services
{
    public class ChamCongService
    {
        private readonly AppDbContext _context;

        public ChamCongService(AppDbContext context)
        {
            _context = context;
        }

        // ==========================================
        // 1. XỬ LÝ CHECK-IN
        // ==========================================
        public async Task<(bool Success, string Message, ChamCong Data)> CheckInAsync(
            int maNV,
            string ipAddress,
            string deviceInfo)
        {
            var today = DateTime.Today;
            var currentTime = DateTime.Now.TimeOfDay;

            // 1. Validate: Hôm nay đã check-in chưa?
            var existingRecord = await _context.ChamCongs
                .FirstOrDefaultAsync(c => c.MaNV == maNV && c.NgayLamViec == today);

            if (existingRecord != null)
            {
                return (false, "Bạn đã Check-in trong ngày hôm nay rồi!", existingRecord);
            }

            // 2. Business Logic: Đi trễ (Sau 12:00) - Tùy chỉnh theo luật công ty bạn
            var timeLimit = new TimeSpan(12, 0, 0); // 12:00 PM
            var trangThai = currentTime > timeLimit
                ? TrangThaiChamCong.TreoVeSom // Enum đại diện cho đi trễ/có lỗi
                : TrangThaiChamCong.TrucTuyen; // Enum đại diện cho đi đúng giờ

            // 3. Tạo record mới
            var chamCong = new ChamCong
            {
                MaNV = maNV,
                NgayLamViec = today,
                GioVao = currentTime,
                TrangThai = trangThai,
                DiaChiIP = ipAddress,
                ThietBi = deviceInfo
            };

            _context.ChamCongs.Add(chamCong);
            await _context.SaveChangesAsync();

            return (true, "Check-in thành công!", chamCong);
        }

        // ==========================================
        // 2. XỬ LÝ CHECK-OUT
        // ==========================================
        public async Task<(bool Success, string Message, ChamCong Data)> CheckOutAsync(int maNV)
        {
            var today = DateTime.Today;
            var currentTime = DateTime.Now.TimeOfDay;

            // 1. Validate: Phải có record check-in hôm nay
            var record = await _context.ChamCongs
                .FirstOrDefaultAsync(c => c.MaNV == maNV && c.NgayLamViec == today);

            if (record == null || record.GioVao == null)
            {
                return (false, "Bạn chưa Check-in hôm nay, không thể Check-out!", null);
            }

            if (record.GioRa != null)
            {
                return (false, "Bạn đã hoàn thành Check-out hôm nay rồi!", record);
            }

            // 2. Cập nhật giờ ra
            record.GioRa = currentTime;

            // 3. Business Logic: Về sớm (Tổng giờ < 8h)
            // Lưu ý: Nếu sáng đã đi trễ thì giữ nguyên trạng thái đi trễ
            var tongGioLam = currentTime - record.GioVao.Value;
            if (tongGioLam.TotalHours < 8 && record.TrangThai == TrangThaiChamCong.TrucTuyen)
            {
                record.TrangThai = TrangThaiChamCong.TreoVeSom; // Cập nhật thành lỗi/về sớm
            }

            await _context.SaveChangesAsync();

            return (true, "Check-out thành công!", record);
        }

        // ==========================================
        // 3. GET DỮ LIỆU HIỂN THỊ LÊN UI (Trạng thái hôm nay)
        // Dùng ViewModel làm DTO để truyền dữ liệu hoàn hảo lên View
        // ==========================================
        public async Task<AttendanceDashboardViewModel> GetTodayDashboardAsync(int maNV)
        {
            var today = DateTime.Today;
            var record = await _context.ChamCongs
                .AsNoTracking() // Dùng AsNoTracking để đọc nhanh hơn vì chỉ hiển thị
                .FirstOrDefaultAsync(c => c.MaNV == maNV && c.NgayLamViec == today);

            // 1. Kịch bản 1: Nhân viên chưa chấm công lần nào trong ngày
            if (record == null)
            {
                return new AttendanceDashboardViewModel
                {
                    CurrentDate = DateTime.Now,
                    TrangThai = "Chưa check-in",
                    Timelines = new List<AttendanceTimelineItem>()
                };
            }

            // 2. Kịch bản 2: Đã có dữ liệu trong DB, tiến hành Mapping
            var vm = new AttendanceDashboardViewModel
            {
                CurrentDate = DateTime.Now,
                GioVao = record.GioVao,
                GioRa = record.GioRa,
                DiaChiIP = record.DiaChiIP ?? "Chưa ghi nhận",
                ThietBi = record.ThietBi ?? "Chưa ghi nhận",
                Timelines = new List<AttendanceTimelineItem>()
            };

            // 3. Mapping trạng thái UI từ Database
            if (record.GioRa.HasValue)
            {
                vm.TrangThai = "Đã check-out";
            }
            else if (record.GioVao.HasValue)
            {
                vm.TrangThai = record.TrangThai == TrangThaiChamCong.TreoVeSom ? "Đi trễ" : "Đã check-in";
            }

            // 4. Khởi tạo Timeline cho UI
            if (record.GioVao.HasValue)
            {
                vm.Timelines.Add(new AttendanceTimelineItem
                {
                    Time = record.GioVao.Value,
                    ActionName = "Check-in hệ thống",
                    DotColorClass = record.TrangThai == TrangThaiChamCong.TreoVeSom ? "text-warning" : "text-primary"
                });
            }

            if (record.GioRa.HasValue)
            {
                vm.Timelines.Add(new AttendanceTimelineItem
                {
                    Time = record.GioRa.Value,
                    ActionName = "Hoàn tất Check-out",
                    DotColorClass = "text-success"
                });
            }

            // Trả về ViewModel đã được nạp đầy đủ dữ liệu
            return vm;
        }
    }
}