using AirlineTicketManagementSystem.Data;
using AirlineTicketManagementSystem.Models;
using AirlineTicketManagementSystem.ViewModels.Staff;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AirlineTicketManagementSystem.Controllers.Staff
{
    [Area("Staff")]
    [Route("Staff/[controller]")]
    public class CustomerController : Controller
    {
        private readonly AppDbContext _context;

        public CustomerController(AppDbContext context)
        {
            _context = context;
        }

        // ==========================================
        // 1. RENDER VIEW CHÍNH
        // ==========================================
        [HttpGet]
        [Route("Index")]
        public IActionResult Index()
        {
            return View("~/Views/Staff/Customer/Index.cshtml");
        }

        // ==========================================
        // 2. API: LẤY DANH SÁCH & FILTER (Khu vực 1 & 2)
        // ==========================================
        [HttpPost("GetProfile")]
        public async Task<IActionResult> GetCustomers([FromBody] CustomerFilterViewModel filter)
        {
            if (filter == null) filter = new CustomerFilterViewModel();

            // ==========================================
            // BƯỚC 1: TẠO BASE QUERY (CHỈ CHỨA ĐIỀU KIỆN LỌC)
            // ==========================================
            var baseQuery = _context.KhachHangs.AsNoTracking().AsQueryable();

            // --- A. Xử lý Search ---
            if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
            {
                var search = filter.SearchTerm.Trim().ToLower();
                baseQuery = baseQuery.Where(k =>
                    (k.Ho + " " + k.Ten).ToLower().Contains(search) ||
                    (k.Email != null && k.Email.ToLower().Contains(search)) ||
                    (k.SDT != null && k.SDT.Contains(search))
                );
            }

            // --- B. Xử lý Filter ---
            if (filter.Tiers != null && filter.Tiers.Any())
            {
                baseQuery = baseQuery.Where(k => k.HangKhachHang != null && filter.Tiers.Contains(k.HangKhachHang.TenHang));
            }

            if (filter.Statuses != null && filter.Statuses.Any())
            {
                baseQuery = baseQuery.Where(k => filter.Statuses.Contains(k.TrangThai));
            }

            // (Lưu ý: Lọc theo Sum và Count vẫn hơi nặng, nhưng bắt buộc phải nằm trước hàm CountAsync)
            if (filter.MinTotalSpend.HasValue)
            {
                baseQuery = baseQuery.Where(k => k.HoaDons.Sum(hd => hd.ThanhTien) >= filter.MinTotalSpend.Value);
            }

            if (filter.MinOrderCount.HasValue)
            {
                baseQuery = baseQuery.Where(k => k.HoaDons.Count() >= filter.MinOrderCount.Value);
            }

            // ==========================================
            // BƯỚC 2: THỰC HIỆN ĐẾM TỔNG (KHÔNG CÓ ORDER BY NÊN RẤT NHANH)
            // ==========================================
            var totalCount = await baseQuery.CountAsync();
            var totalPages = (int)Math.Ceiling(totalCount / (double)filter.PageSize);

            // Tối ưu: Nếu không tìm thấy ai, trả về danh sách rỗng luôn, không cần gọi DB nữa
            if (totalCount == 0)
            {
                return Json(new CustomerPagedListViewModel
                {
                    Items = new List<CustomerCardViewModel>(),
                    TotalCount = 0,
                    TotalPages = 0,
                    CurrentPage = filter.Page
                });
            }

            // ==========================================
            // BƯỚC 3: SẮP XẾP, PHÂN TRANG VÀ LẤY DỮ LIỆU
            // ==========================================
            // Gán lại baseQuery sang dataQuery để bắt đầu thao tác hiển thị
            var dataQuery = baseQuery;

            // --- C. Xử lý Sort ---
            dataQuery = filter.SortBy switch
            {
                "highest_spend" => dataQuery.OrderByDescending(k => k.HoaDons.Sum(hd => hd.ThanhTien)),
                "newest" => dataQuery.OrderByDescending(k => k.MaKH),
                _ => dataQuery.OrderByDescending(k => k.HoaDons.Max(hd => (DateTime?)hd.NgayLapHoaDon) ?? DateTime.MinValue)
            };

            // --- D. Phân trang & Map dữ liệu ---
            var items = await dataQuery
                .Skip((filter.Page - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .Select(kh => new CustomerCardViewModel
                {
                    Id = kh.MaKH.ToString(),
                    AvatarUrl = "/images/avatars/default.png",
                    FullName = kh.Ho + " " + kh.Ten,
                    Email = kh.Email,
                    Phone = kh.SDT,
                    Status = kh.TrangThai,
                    Tier = kh.HangKhachHang != null ? kh.HangKhachHang.TenHang : "Thành viên",
                    Tags = new List<string> { kh.TrangThai == "Hoạt động" ? "Active" : "Inactive" },
                    TotalSpend = kh.HoaDons.Sum(hd => (decimal?)hd.ThanhTien) ?? 0,
                    OrderCount = kh.HoaDons.Count(),
                    LastPurchase = kh.HoaDons.Max(hd => (DateTime?)hd.NgayLapHoaDon)
                })
                .ToListAsync();

            var response = new CustomerPagedListViewModel
            {
                Items = items,
                TotalCount = totalCount,
                TotalPages = totalPages,
                CurrentPage = filter.Page
            };

            return Json(response);
        }

        // ==========================================
        // 3. API: LẤY CHI TIẾT PROFILE (Khu vực 3)
        // ==========================================
        [HttpGet("GetProfile/{id}")]
        public async Task<IActionResult> GetProfile(int id)
        {
            var khachHang = await _context.KhachHangs
                .AsSplitQuery()
                .Include(k => k.HangKhachHang)
                .Include(k => k.HoaDons)
                .FirstOrDefaultAsync(k => k.MaKH == id);

            if (khachHang == null)
            {
                return NotFound(new { message = "Không tìm thấy thông tin khách hàng này." });
            }

            // Ép kiểu ID sang chuỗi để so sánh với cột KhoaChinh trong NhatKyHeThong
            string idStr = id.ToString();
            var today = DateTime.Now;

            // 1. Lấy Tab Activities từ Nhật Ký Hệ Thống
            var activities = await _context.NhatKyHeThongs
                .Where(n => n.TenBang == "KhachHang" && n.KhoaChinh == idStr)
                .OrderByDescending(n => n.ThoiGian)
                .Select(n => new ActivityTimelineViewModel
                {
                    ActivityId = n.Id.ToString(),
                    ActionType = n.HanhDong,
                    Description = n.HanhDong == "Thêm" ? "Tạo hồ sơ khách hàng mới" : $"Cập nhật: {n.GiaTriMoi}",
                    Timestamp = n.ThoiGian
                })
                .ToListAsync();

            // 2. Lấy Tab Promotions từ Chi Tiết Khuyến Mãi
            var promotions = new List<PromotionViewModel>();
            if (khachHang.MaHangKH != null)
            {
                promotions = await _context.ChiTietKhuyenMais
                    .Where(ct => ct.MaHangKH == khachHang.MaHangKH)
                    .Select(ct => new PromotionViewModel
                    {
                        PromotionId = ct.MaKM.ToString(),
                        Title = ct.ChuongTrinhKhuyenMai.Ten ?? "Chương trình ưu đãi",
                        Status = (ct.ChuongTrinhKhuyenMai.NgayKetThuc < today)
                            ? "Đã hết hạn"
                            : (ct.ChuongTrinhKhuyenMai.TrangThai ?? "Đang diễn ra"),
                        ExpiryDate = ct.ChuongTrinhKhuyenMai.NgayKetThuc
                    })
                    .GroupBy(x => x.PromotionId)
                    .Select(g => g.First())
                    .ToListAsync();
            }

            // Lắp ráp toàn bộ dữ liệu vào ViewModel
            var profile = new CustomerProfileViewModel
            {
                Id = khachHang.MaKH.ToString(),
                AvatarUrl = "/images/avatars/default.png",
                FullName = khachHang.Ho + " " + khachHang.Ten,
                Email = khachHang.Email,
                Phone = khachHang.SDT,
                Status = khachHang.TrangThai,
                Tier = khachHang.HangKhachHang != null ? khachHang.HangKhachHang.TenHang : "Thành viên",
                Tags = new List<string> { khachHang.HangKhachHang?.TenHang ?? "Thành viên mới" },
                TotalSpend = khachHang.HoaDons.Sum(hd => hd.ThanhTien),
                OrderCount = khachHang.HoaDons.Count,
                LastPurchase = khachHang.HoaDons.OrderByDescending(hd => hd.NgayLapHoaDon).Select(hd => (DateTime?)hd.NgayLapHoaDon).FirstOrDefault(),

                Gender = khachHang.GioiTinh,
                DateOfBirth = khachHang.NgaySinh,
                IdentityNumber = khachHang.CCCD,
                PassportNumber = khachHang.SoHoChieu,
                Nationality = khachHang.QuocTich,
                Address = khachHang.DiaChi,
                AccumulatedPoints = khachHang.DiemTichLuy,

                Orders = khachHang.HoaDons
                    .OrderByDescending(hd => hd.NgayLapHoaDon)
                    .Select(hd => new OrderMiniViewModel
                    {
                        OrderId = hd.MaHoaDon,
                        PNR = hd.PNR ?? "N/A",
                        OrderDate = hd.NgayLapHoaDon,
                        FinalAmount = hd.ThanhTien,
                        PaymentMethod = hd.PhuongThucThanhToan ?? "Chưa xác định",
                        Status = hd.TrangThai
                    }).ToList(),

                Activities = activities,
                Promotions = promotions,
                Notes = new List<NoteViewModel>()
            };

            return Json(profile);
        }

        // ==========================================
        // 4. API: CẬP NHẬT HỒ SƠ KHÁCH HÀNG
        // ==========================================
        [HttpPost("UpdateProfile")]
        public async Task<IActionResult> UpdateProfile([FromBody] CustomerUpdateViewModel model)
        {
            if (model == null || model.Id <= 0)
            {
                return BadRequest(new { message = "Dữ liệu không hợp lệ." });
            }

            // ĐÃ SỬA: Xóa bỏ .AsNoTracking() để Entity Framework theo dõi sự thay đổi của Object này
            var customer = await _context.KhachHangs
                .FirstOrDefaultAsync(k => k.MaKH == model.Id);

            if (customer == null)
            {
                return NotFound(new { message = "Không tìm thấy khách hàng trong hệ thống." });
            }

            // Ghi log
            var oldValues = $"Tên: {customer.Ho} {customer.Ten}, SDT: {customer.SDT}, Email: {customer.Email}, CCCD: {customer.CCCD}";
            var newValues = $"Tên: {model.Ho} {model.Ten}, SDT: {model.Phone}, Email: {model.Email}, CCCD: {model.IdentityNumber}";

            var log = new NhatKyHeThong
            {
                TenBang = "KhachHang",
                HanhDong = "Sửa",
                KhoaChinh = customer.MaKH.ToString(),
                GiaTriCu = oldValues,
                GiaTriMoi = newValues,
                ThoiGian = DateTime.Now,
                NguoiThucHien = "System"
            };
            _context.NhatKyHeThongs.Add(log);

            // Cập nhật Database
            customer.Ho = model.Ho;
            customer.Ten = model.Ten;
            customer.GioiTinh = model.GioiTinh;
            customer.NgaySinh = model.NgaySinh;
            customer.QuocTich = model.QuocTich;
            customer.Email = model.Email;
            customer.SDT = model.Phone;
            customer.DiaChi = model.Address;
            customer.CCCD = model.IdentityNumber;
            customer.SoHoChieu = model.PassportNumber;
            customer.NgayHetHanGiayTo = model.NgayHetHanGiayTo;

            try
            {
                // 👉 THÊM DÒNG NÀY VÀO ĐÂY:
                // Ép Entity Framework đánh dấu toàn bộ object này là "Đã bị thay đổi" và BẮT BUỘC phải update xuống SQL
                _context.KhachHangs.Update(customer);

                await _context.SaveChangesAsync();
                return Ok(new { message = "Cập nhật hồ sơ thành công!" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Lỗi hệ thống khi lưu dữ liệu.", error = ex.Message });
            }
        }

        // ==========================================
        // 5. API: TẠO MỚI KHÁCH HÀNG
        // ==========================================
        [HttpPost("CreateCustomer")]
        public async Task<IActionResult> CreateCustomer([FromBody] CustomerCreateViewModel model) // Đổi sang CreateViewModel
        {
            if (model == null) return BadRequest(new { message = "Dữ liệu không hợp lệ." });

            // Kiểm tra trùng lặp
            bool isExist = await _context.KhachHangs.AnyAsync(k => k.SDT == model.Phone || k.Email == model.Email);
            if (isExist) return BadRequest(new { message = "Số điện thoại hoặc Email đã tồn tại." });

            var newCustomer = new KhachHang
            {
                Ho = model.Ho,
                Ten = model.Ten,
                GioiTinh = model.GioiTinh,
                NgaySinh = model.NgaySinh,
                QuocTich = model.QuocTich,
                Email = model.Email,
                SDT = model.Phone,
                DiaChi = model.Address,
                CCCD = model.IdentityNumber,
                SoHoChieu = model.PassportNumber,
                NgayHetHanGiayTo = model.NgayHetHanGiayTo,
                TrangThai = "Hoạt động",
                DiemTichLuy = 0
            };

            _context.KhachHangs.Add(newCustomer);
            await _context.SaveChangesAsync();

            // ... phần ghi log giữ nguyên ...

            return Ok(new { message = "Tạo khách hàng mới thành công!" });
        }
    }
}