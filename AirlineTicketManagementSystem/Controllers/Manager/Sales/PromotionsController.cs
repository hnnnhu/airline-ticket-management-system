using AirlineTicketManagementSystem.Data;
using AirlineTicketManagementSystem.Models;
using AirlineTicketManagementSystem.ViewModels.Promotions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AirlineTicketManagementSystem.Controllers
{
    [Area("Manager")]
    // [Authorize(Roles = "Admin, Marketing")] 
    public class PromotionsController : Controller
    {
        private readonly AppDbContext _context;

        public PromotionsController(AppDbContext context)
        {
            _context = context;
        }

        #region 1. Danh sách & Bộ lọc (Index)
        // GET: /Manager/Promotions
        public async Task<IActionResult> Index(PromotionFilterViewModel filter)
        {
            // JOIN với ChiTietKhuyenMai để lấy phần trăm giảm giá
            var query = _context.ChuongTrinhKhuyenMais
                                .Include(c => c.ChiTietKhuyenMais)
                                .AsQueryable();

            // --- 2.1 & 3. Filter Bar Logic ---
            if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
            {
                query = query.Where(x => x.Ten.Contains(filter.SearchTerm) || x.NoiDung.Contains(filter.SearchTerm));
            }
            if (filter.Status.HasValue)
            {
                // Map Enum sang string Database
                string dbStatus = filter.Status.Value switch
                {
                    PromotionStatus.Active => "Đang áp dụng",
                    PromotionStatus.Expired => "Đã kết thúc",
                    PromotionStatus.Draft => "Lưu nháp",
                    PromotionStatus.Disabled => "Ngừng áp dụng",
                    _ => "Đang áp dụng"
                };
                query = query.Where(x => x.TrangThai == dbStatus);
            }
            if (filter.StartDate.HasValue)
            {
                query = query.Where(x => x.NgayBatDau >= filter.StartDate.Value);
            }
            if (filter.EndDate.HasValue)
            {
                query = query.Where(x => x.NgayKetThuc <= filter.EndDate.Value);
            }

            // --- 4.2. Sorting Logic ---
            query = filter.SortBy switch
            {
                "Name" => filter.SortDirection == SortDirection.Ascending ? query.OrderBy(x => x.Ten) : query.OrderByDescending(x => x.Ten),
                "Status" => filter.SortDirection == SortDirection.Ascending ? query.OrderBy(x => x.TrangThai) : query.OrderByDescending(x => x.TrangThai),
                _ => filter.SortDirection == SortDirection.Ascending ? query.OrderBy(x => x.NgayBatDau) : query.OrderByDescending(x => x.NgayBatDau)
            };

            // --- Pagination ---
            int totalRecords = await query.CountAsync();
            var rawData = await query
                .Skip((filter.PageIndex - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .ToListAsync();

            // Map sang ViewModel (Xử lý các cột DB thiếu)
            var items = rawData.Select(x => new PromotionListItemViewModel
            {
                MaKM = x.MaKM,
                Ten = x.Ten,
                Code = $"KM{x.MaKM:D4}", // Fake Code vì DB không có cột này
                Type = PromotionType.DiscountPercent, // DB chỉ hỗ trợ % qua cột PhanTramKM

                // Lấy PhanTramKM từ bảng ChiTiet (lấy dòng đầu tiên đại diện)
                GiaTriDisplay = $"-{x.ChiTietKhuyenMais.FirstOrDefault()?.PhanTramKM ?? 0}%",
                SoLanDaSuDung = _context.ChiTietHoaDons.Count(ct => ct.MaKM == x.MaKM),

                TongGioiHan = x.TongGioiHan,
                NgayBatDau = x.NgayBatDau,
                NgayKetThuc = x.NgayKetThuc,

                TrangThai = x.TrangThai switch
                {
                    "Đang áp dụng" => PromotionStatus.Active,
                    "Đã kết thúc" => PromotionStatus.Expired,
                    "Lưu nháp" => PromotionStatus.Draft,
                    "Ngừng áp dụng" => PromotionStatus.Disabled,
                    _ => PromotionStatus.Active
                },

            }).ToList();

            // Auto Status Rule
            UpdateDynamicStatuses(items);

            var viewModel = new PromotionListPagedViewModel
            {
                Filter = filter,
                Items = items,
                TotalRecords = totalRecords
            };

            return View("~/Views/Manager/Sales/Promotions/Index.cshtml", viewModel);
        }

        private void UpdateDynamicStatuses(List<PromotionListItemViewModel> items)
        {
            var now = DateTime.Now;
            foreach (var item in items)
            {
                if (item.TrangThai == PromotionStatus.Disabled || item.TrangThai == PromotionStatus.Draft) continue;

                if (now < item.NgayBatDau)
                    item.TrangThai = PromotionStatus.Scheduled;
                else if (now >= item.NgayBatDau && now <= item.NgayKetThuc)
                    item.TrangThai = PromotionStatus.Active;
                else if (now > item.NgayKetThuc)
                    item.TrangThai = PromotionStatus.Expired;
            }
        }
        #endregion

        #region 2. Tạo Mới Khuyến Mãi (Create)
        // GET: /Manager/Promotions/Create
        public async Task<IActionResult> Create()
        {
            var model = new PromotionMutateViewModel
            {
                NgayBatDau = DateTime.Now,
                NgayKetThuc = DateTime.Now.AddMonths(1),
                LoaiKhuyenMai = PromotionType.DiscountPercent,

            };

            ViewBag.DropdownData = await GetDropdownOptionsAsync();
            return View(model);
        }

        // POST: /Manager/Promotions/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(PromotionMutateViewModel model, string actionType)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.DropdownData = await GetDropdownOptionsAsync();
                return View(model);
            }

            // 1. Lưu thông tin vào ChuongTrinhKhuyenMai
            // 1. Lưu thông tin vào ChuongTrinhKhuyenMai
            var promotion = new ChuongTrinhKhuyenMai
            {
                Ten = model.Ten,
                NoiDung = model.MoTa ?? model.Ten,
                NgayBatDau = model.NgayBatDau,
                NgayKetThuc = model.NgayKetThuc,

                // SỬA TẠI ĐÂY:
                // Khi tạo mới, số lần sử dụng mặc định nên là 0
                SoLanDaSuDung = 0,

                TongGioiHan = model.TongGioiHan,

                TrangThai = actionType == "save_activate" ? "Đang áp dụng" : "Lưu nháp"
            };

            _context.ChuongTrinhKhuyenMais.Add(promotion);
            await _context.SaveChangesAsync(); // Cần Save để sinh MaKM

            // 2. Lưu ChiTietKhuyenMai (Tạo các tổ hợp áp dụng)
            var chiTietList = GenerateChiTietKhuyenMai(promotion.MaKM, model);
            if (chiTietList.Any())
            {
                _context.ChiTietKhuyenMais.AddRange(chiTietList);
                await _context.SaveChangesAsync();
            }

            TempData["SuccessMessage"] = "Tạo chương trình khuyến mãi thành công!";
            return RedirectToAction(nameof(Index));
        }
        #endregion

        #region 3. Cập nhật Khuyến Mãi (Edit)
        // GET: /Manager/Promotions/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var promotion = await _context.ChuongTrinhKhuyenMais
                                          .Include(c => c.ChiTietKhuyenMais)
                                          .FirstOrDefaultAsync(x => x.MaKM == id);
            if (promotion == null) return NotFound();

            var firstChiTiet = promotion.ChiTietKhuyenMais.FirstOrDefault();

            var model = new PromotionMutateViewModel
            {
                MaKM = promotion.MaKM,
                Ten = promotion.Ten,
                MoTa = promotion.NoiDung,
                LoaiKhuyenMai = PromotionType.DiscountPercent,
                PhanTramGiam = firstChiTiet?.PhanTramKM, // Lấy từ bảng chi tiết
                NgayBatDau = promotion.NgayBatDau,
                NgayKetThuc = promotion.NgayKetThuc,

                // Map lại danh sách đã chọn
                MaHangHangKhongApDungs = promotion.ChiTietKhuyenMais.Select(x => x.MaHangHangKhong).Distinct().ToList(),
                MaTuyenBayApDungs = promotion.ChiTietKhuyenMais.Select(x => x.MaChuyenBay).Distinct().ToList(),
                MaHangVeApDungs = promotion.ChiTietKhuyenMais.Select(x => x.MaHangDichVu).Distinct().ToList(),
                MaLoaiKhachApDungs = promotion.ChiTietKhuyenMais.Select(x => x.MaHangKH).Distinct().ToList()
            };

            ViewBag.DropdownData = await GetDropdownOptionsAsync();
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, PromotionMutateViewModel model)
        {
            if (id != model.MaKM) return BadRequest();

            if (!ModelState.IsValid)
            {
                ViewBag.DropdownData = await GetDropdownOptionsAsync();
                return View(model);
            }

            var promotion = await _context.ChuongTrinhKhuyenMais.FindAsync(id);
            if (promotion == null) return NotFound();

            // Update bảng cha
            promotion.Ten = model.Ten;
            promotion.NoiDung = model.MoTa ?? model.Ten;
            promotion.NgayBatDau = model.NgayBatDau;
            promotion.NgayKetThuc = model.NgayKetThuc;

            _context.Update(promotion);

            // Update bảng con (Xóa cũ, Thêm mới)
            var oldChiTiet = _context.ChiTietKhuyenMais.Where(x => x.MaKM == id);
            _context.ChiTietKhuyenMais.RemoveRange(oldChiTiet);

            var newChiTiet = GenerateChiTietKhuyenMai(id, model);
            if (newChiTiet.Any())
            {
                _context.ChiTietKhuyenMais.AddRange(newChiTiet);
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Cập nhật khuyến mãi thành công!";
            return RedirectToAction(nameof(Index));
        }
        #endregion

        #region 4. Bulk Actions
        [HttpPost]
        public async Task<IActionResult> BulkAction([FromBody] PromotionBulkActionRequestVM request)
        {
            if (request == null || request.PromotionIds == null || !request.PromotionIds.Any())
                return BadRequest("Không có dữ liệu hợp lệ.");

            var promos = await _context.ChuongTrinhKhuyenMais
                .Where(p => request.PromotionIds.Contains(p.MaKM))
                .ToListAsync();

            foreach (var promo in promos)
            {
                switch (request.Action)
                {
                    case BulkActionType.Activate:
                        promo.TrangThai = "Đang áp dụng";
                        break;
                    case BulkActionType.Disable:
                        promo.TrangThai = "Ngừng áp dụng";
                        break;
                    case BulkActionType.Delete:
                        _context.ChuongTrinhKhuyenMais.Remove(promo); // Xoá cứng
                        break;
                }
            }

            await _context.SaveChangesAsync();
            return Ok(new { success = true, message = $"Đã xử lý {promos.Count} chương trình." });
        }
        #endregion

        #region 5. Helpers
        // Hàm tạo Cartesian Product (Tổ hợp chéo) để insert vào ChiTietKhuyenMai theo chuẩn DB của bạn
        private List<ChiTietKhuyenMai> GenerateChiTietKhuyenMai(int maKM, PromotionMutateViewModel model)
        {
            var chiTiets = new List<ChiTietKhuyenMai>();
            int phanTram = (int)(model.PhanTramGiam ?? 0);

            // Xử lý list null (Gán list có 1 phần tử = 0 nếu không chọn gì để tránh lỗi vòng lặp)
            var hhkList = model.MaHangHangKhongApDungs?.Any() == true ? model.MaHangHangKhongApDungs : new List<int> { 0 };
            var cbList = model.MaTuyenBayApDungs?.Any() == true ? model.MaTuyenBayApDungs : new List<int> { 0 };
            var hdvList = model.MaHangVeApDungs?.Any() == true ? model.MaHangVeApDungs : new List<int> { 0 };
            var khList = model.MaLoaiKhachApDungs?.Any() == true ? model.MaLoaiKhachApDungs : new List<int> { 0 };

            foreach (var hhk in hhkList)
            {
                foreach (var cb in cbList)
                {
                    foreach (var hdv in hdvList)
                    {
                        foreach (var kh in khList)
                        {
                            chiTiets.Add(new ChiTietKhuyenMai
                            {
                                MaKM = maKM,
                                MaHangHangKhong = hhk,
                                MaChuyenBay = cb, // Map đúng cột DB
                                MaHangDichVu = hdv,
                                MaHangKH = kh,
                                PhanTramKM = phanTram
                            });
                        }
                    }
                }
            }
            return chiTiets;
        }

        private async Task<dynamic> GetDropdownOptionsAsync()
        {
            return new
            {
                Airlines = await _context.HangHangKhongs
                            .Select(x => new SelectListItem { Value = x.MaHangHangKhong.ToString(), Text = x.Ten })
                            .ToListAsync(),

                // Đổi TuyenBays thành ChuyenBays vì DB ảnh 2 dùng MaChuyenBay
                Routes = await _context.ChuyenBays
                            .Select(x => new SelectListItem { Value = x.MaChuyenBay.ToString(), Text = $"{x.MaSanBayDi} - {x.MaSanBayDen}" })
                            .ToListAsync(),

                TicketClasses = await _context.HangDichVus
                            .Select(x => new SelectListItem { Value = x.MaHangDichVu.ToString(), Text = x.TenHang })
                            .ToListAsync(),

                CustomerTypes = await _context.HangKhachHangs // DB ảnh 2 dùng MaHangKH
                            .Select(x => new SelectListItem { Value = x.MaHangKH.ToString(), Text = x.TenHang })
                            .ToListAsync()
            };
        }
        #endregion
    }
}