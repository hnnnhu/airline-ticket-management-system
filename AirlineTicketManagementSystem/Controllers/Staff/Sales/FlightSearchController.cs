using AirlineTicketManagementSystem.Data;
using AirlineTicketManagementSystem.ViewModels.Staff;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace AirlineTicketManagementSystem.Controllers.Staff
{
    [Area("Staff")]
    public class FlightSearchController : Controller
    {
        private readonly AppDbContext _context;

        public FlightSearchController(AppDbContext context)
        {
            _context = context;
        }

        #region --- 1. CÁC HÀM GET ĐỂ HIỂN THỊ GIAO DIỆN (VIEW) ---

        // Hàm hỗ trợ: Lấy dữ liệu chung cho các Dropdown (Sân bay, Hãng bay...)
        private async Task<FlightSearchViewModel> PrepareSearchViewModel()
        {
            var vm = new FlightSearchViewModel();

            vm.ListSanBay = await _context.SanBays
    .AsNoTracking()
    .OrderBy(s => s.Ten)
    .Select(s => new SelectListItem
    {
        Value = s.MaSanBay.ToString(),
        Text = $"{s.MaSanBay} - {s.Ten}"
    })
    .ToListAsync();

            vm.ListSanBay.Insert(0, new SelectListItem
            {
                Value = "",
                Text = "-- Chọn sân bay --"
            });

            vm.ListHangHangKhong = await _context.HangHangKhongs
                .Select(h => new SelectListItem { Value = h.MaHangHangKhong.ToString(), Text = h.Ten })
                .ToListAsync();

            vm.ListHangDichVu = await _context.HangDichVus
                .Select(hdv => new SelectListItem { Value = hdv.MaHangDichVu.ToString(), Text = hdv.TenHang })
                .ToListAsync();

            return vm;
        }

        // 1.1 Luồng TÌM KIẾM ĐỘC LẬP (Menu Tìm chuyến bay)
        [HttpGet]
        public async Task<IActionResult> StandaloneSearch()
        {
            var model = await PrepareSearchViewModel();

            // Gắn cờ báo hiệu đây là chế độ xem độc lập
            ViewBag.Mode = "standalone";

            // Trả về file View Search.cshtml (Bạn đổi tên file View cho khớp nhé)
            return View("~/Views/Staff/Sales/FlightSearch/Index.cshtml", model);
        }

        // 1.2 Luồng TẠO ĐƠN HÀNG (Nút Tạo đơn đặt vé - Step 1)
        [HttpGet]
        public async Task<IActionResult> CreateOrderStep1()
        {
            var model = await PrepareSearchViewModel();

            // Gắn cờ báo hiệu đây là chế độ tạo đơn hàng
            ViewBag.Mode = "booking";

            // Vẫn trả về cùng 1 file View Search.cshtml như trên
            return View("~/Views/Staff/Sales/FlightSearch/Index.cshtml", model);
        }

        #endregion


        #region --- 2. API XỬ LÝ TÌM KIẾM (GIỮ NGUYÊN 100%) ---

        [HttpPost]
        public async Task<IActionResult> SearchFlights([FromBody] FlightSearchViewModel model)
        {
            if (model?.Request == null) return BadRequest("Dữ liệu không hợp lệ");


            int tongHanhKhach = model.Request.TongSoHanhKhach;
            // Lấy mốc bắt đầu ngày và kết thúc ngày
            DateTime dateStart = model.Request.NgayDi.Date;
            DateTime dateEnd = dateStart.AddDays(1);

            var query = _context.ChuyenBays
                .AsNoTracking()
                .Include(c => c.HangHangKhong)
                .Include(c => c.SanBayDi)
                .Include(c => c.SanBayDen)
                .Where(c =>
                    c.MaSanBayDi == model.Request.MaSanBayDi &&
                    c.MaSanBayDen == model.Request.MaSanBayDen &&
                    // Sử dụng khoảng để lọc chính xác ngày
                    c.NgayBay >= dateStart && c.NgayBay < dateEnd &&
                    c.TrangThai.Trim() == "Hoạt động"
                )
                .Select(c => new
                {
                    ChuyenBay = c,
                    // Tìm Kho vé thỏa mãn điều kiện chỗ trống
                    KhoVe = _context.KhoVes
                        .Where(k => k.MaChuyenBay == c.MaChuyenBay &&
                                    (model.Request.MaHangDichVu == 0 || k.MaHangDichVu == model.Request.MaHangDichVu) &&
                                    (k.TongVe - k.VeDaBan) >= tongHanhKhach)
                        .Select(k => new
                        {
                            k.MaKhoVe,
                            SoVeCon = k.TongVe - k.VeDaBan,
                            // Lấy giá vé (TienThue) thấp nhất đang còn trống (TrangThai = 0 theo SQL của bạn)
                            GiaVe = _context.Ves.Where(v => v.MaKhoVe == k.MaKhoVe && v.TrangThai == 0).Min(v => (decimal?)v.TienThue) ?? 0
                        })
                        .OrderBy(k => k.GiaVe)
                        .FirstOrDefault()
                })
                .Where(x => x.KhoVe != null && x.KhoVe.GiaVe > 0);

            // ==========================================
            // 2. FILTERS (Nâng cao)
            // ==========================================
            if (model.Filters != null)
            {
                // Lọc Hãng hàng không
                if (model.Filters.SelectedAirlines?.Any() == true)
                {
                    query = query.Where(x => model.Filters.SelectedAirlines.Contains(x.ChuyenBay.MaHangHangKhong));
                }

                // Lọc Khung giờ cất cánh
                if (model.Filters.DepTimeMin.HasValue)
                    query = query.Where(x => x.ChuyenBay.GioBay >= model.Filters.DepTimeMin);

                if (model.Filters.DepTimeMax.HasValue)
                    query = query.Where(x => x.ChuyenBay.GioBay <= model.Filters.DepTimeMax);

                // Lọc Mức giá
                if (model.Filters.PriceMin.HasValue)
                    query = query.Where(x => x.KhoVe.GiaVe >= model.Filters.PriceMin);

                if (model.Filters.PriceMax.HasValue && model.Filters.PriceMax.Value > 0)
                {
                    query = query.Where(x => x.KhoVe.GiaVe <= model.Filters.PriceMax.Value);
                }
            }


            // ==========================================
            // 3. EXECUTE & TÍNH THỜI GIAN BAY
            // ==========================================
            var mappedData = await query
                .Select(x => new FlightResultItemVM
                {
                    MaChuyenBay = x.ChuyenBay.MaChuyenBay,
                    MaKhoVe = x.KhoVe.MaKhoVe,

                    TenHangHangKhong = x.ChuyenBay.HangHangKhong.Ten,
                    TenChuyenBay = x.ChuyenBay.Ten,

                    GioCatCanh = x.ChuyenBay.GioBay,
                    GioHaCanh = x.ChuyenBay.GioDen,

                    IataDi = x.ChuyenBay.SanBayDi.MaIATA,
                    IataDen = x.ChuyenBay.SanBayDen.MaIATA,

                    GiaVe = x.KhoVe.GiaVe,
                    SoVeConLai = x.KhoVe.SoVeCon,

                    DurationMinutes = EF.Functions.DateDiffMinute(
                        x.ChuyenBay.GioBay,
                        x.ChuyenBay.GioDen
                    )
                })
                .Take(100) // 🚨 cực kỳ quan trọng
                .ToListAsync();

            foreach (var item in mappedData)
            {
                var duration = item.GioHaCanh - item.GioCatCanh;

                if (duration.TotalMinutes < 0)
                    duration = duration.Add(TimeSpan.FromHours(24));

                item.ThoiGianBayText =
                    $"{(int)duration.TotalHours}h {duration.Minutes}m";
            }


            // ==========================================
            // 4. SORTING
            // ==========================================
            mappedData = model.SortBy switch
            {
                SortOption.TimeDepAsc => mappedData.OrderBy(x => x.GioCatCanh).ToList(),
                SortOption.TimeDepDesc => mappedData.OrderByDescending(x => x.GioCatCanh).ToList(),
                SortOption.DurationAsc => mappedData.OrderBy(x => x.DurationMinutes).ToList(),
                _ => mappedData.OrderBy(x => x.GiaVe).ToList() // Mặc định Rẻ nhất
            };

            return Json(new { success = true, data = mappedData, count = mappedData.Count });
        }
        #endregion
    }
}