using AirlineTicketManagementSystem.Data;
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
    [Route("Staff/PromotionLookup")]
    public class PromotionLookupController : Controller
    {
        private readonly AppDbContext _context;

        public PromotionLookupController(AppDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// VIEW ROUTE: Trả về giao diện chính
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            // Lấy trước danh sách khuyến mãi đang áp dụng để hiển thị ở Cột 2
            var activePromotions = await _context.ChuongTrinhKhuyenMais
     .AsNoTracking()
     .Where(km => km.TrangThai == "Đang áp dụng")
     .OrderByDescending(km => km.NgayBatDau)
     .ToListAsync();

            // Tính toán Discount tối đa cho từng khuyến mãi
            var kmIds = activePromotions.Select(k => k.MaKM).ToList();
            var maxDiscounts = await _context.ChiTietKhuyenMais
                .Where(ct => kmIds.Contains(ct.MaKM))
                .GroupBy(ct => ct.MaKM)
                .Select(g => new { MaKM = g.Key, MaxPercent = g.Max(ct => ct.PhanTramKM) })
                .ToDictionaryAsync(x => x.MaKM, x => x.MaxPercent);

            // Chuẩn bị Model
            var viewModel = activePromotions.Select(km => new PromotionCardVM
            {
                MaKM = km.MaKM,
                Title = km.Ten,
                Description = km.NoiDung,
                TrangThai = km.TrangThai,
                NgayBatDau = km.NgayBatDau,
                NgayKetThuc = km.NgayKetThuc,
                DiscountValue = maxDiscounts.ContainsKey(km.MaKM) ? maxDiscounts[km.MaKM] : 0,
                DiscountUnit = "%"
            }).ToList();

            // Truyền Model sang View
            return View("~/Views/Staff/Customer/PromotionLookup.cshtml", viewModel);
        }

        /// <summary>
        /// [CỘT 1] API: Customer Context
        /// </summary>
        [HttpGet("CustomerContext/{customerId}")]
        public async Task<IActionResult> GetCustomerContext(int customerId)
        {
            var khachHang = await _context.KhachHangs
                .Include(k => k.HangKhachHang)
                .FirstOrDefaultAsync(k => k.MaKH == customerId);

            if (khachHang == null)
                return NotFound(new { message = "Không tìm thấy khách hàng" });

            var lifetimeValue = await _context.HoaDons
                .Where(hd => hd.MaKH == customerId && hd.TrangThai == "Đã thanh toán")
                .SumAsync(hd => hd.ThanhTien);

            var lastPurchase = await _context.HoaDons
                .Where(hd => hd.MaKH == customerId && hd.TrangThai == "Đã thanh toán")
                .OrderByDescending(hd => hd.NgayLapHoaDon)
                .Select(hd => hd.NgayLapHoaDon)
                .FirstOrDefaultAsync();

            var activePromosCount = await _context.ChuongTrinhKhuyenMais
                .CountAsync(km => km.TrangThai == "Đang áp dụng" && km.NgayKetThuc >= DateTime.Now);

            // Dựa vào dữ liệu "Bạc", "Vàng", "Bạch Kim", "Kim Cương" trong DB
            string tierName = khachHang.HangKhachHang?.TenHang ?? "Standard";
            string mappedTierForColor = tierName switch
            {
                "Kim Cương" => "VIP",
                "Bạch Kim" => "VIP",
                "Vàng" => "Gold",
                _ => "Standard"
            };

            var result = new CustomerContextVM
            {
                Id = khachHang.MaKH.ToString(),
                Name = $"{khachHang.Ho} {khachHang.Ten}",
                Tier = mappedTierForColor, // Truyền keyword để SemanticColor trong VM tự map (#1E40AF, #D97706...)
                LifetimeValue = lifetimeValue,
                LastPurchaseDate = lastPurchase == DateTime.MinValue ? null : lastPurchase,
                EligiblePromoCount = activePromosCount,
                ExpiringSoonCount = await _context.ChuongTrinhKhuyenMais
                    .CountAsync(km => km.TrangThai == "Đang áp dụng" && km.NgayKetThuc >= DateTime.Now && km.NgayKetThuc <= DateTime.Now.AddDays(7)),
                RfmScore = "Champion"
            };

            return Json(result);
        }

        /// <summary>
        /// [CỘT 2] API: Advanced Search & Enterprise Grid
        /// </summary>
        [HttpPost("SearchPromotions")]
        public async Task<IActionResult> SearchPromotions([FromBody] PromotionFilterVM filter)
        {
            var query = _context.ChuongTrinhKhuyenMais.AsQueryable();

            if (!string.IsNullOrEmpty(filter.SelectedStatus))
                query = query.Where(km => km.TrangThai == filter.SelectedStatus);
            else
                query = query.Where(km => km.TrangThai == "Đang áp dụng");

            if (!string.IsNullOrEmpty(filter.SearchKeyword))
            {
                var kw = filter.SearchKeyword.ToLower();
                query = query.Where(km => km.Ten.ToLower().Contains(kw) || km.NoiDung.ToLower().Contains(kw));
            }

            if (filter.ValidAtDate.HasValue)
            {
                var date = filter.ValidAtDate.Value.Date;
                query = query.Where(km => km.NgayBatDau.Date <= date && km.NgayKetThuc.Date >= date);
            }

            // Lọc logic nghiệp vụ sâu từ bảng ChiTietKhuyenMai
            if (filter.MaChuyenBayId.HasValue || (filter.MaHangHangKhongIds != null && filter.MaHangHangKhongIds.Any()) || filter.TargetMaKH.HasValue)
            {
                int? targetTier = null;
                if (filter.TargetMaKH.HasValue)
                {
                    targetTier = await _context.KhachHangs
                        .Where(k => k.MaKH == filter.TargetMaKH.Value)
                        .Select(k => k.MaHangKH)
                        .FirstOrDefaultAsync();
                }

                var kmIds = await _context.ChiTietKhuyenMais
                    .Where(ct =>
                        (!filter.MaChuyenBayId.HasValue || ct.MaChuyenBay == filter.MaChuyenBayId.Value || ct.MaChuyenBay == 0) &&
                        (filter.MaHangHangKhongIds == null || !filter.MaHangHangKhongIds.Any() || filter.MaHangHangKhongIds.Contains(ct.MaHangHangKhong) || ct.MaHangHangKhong == 0) &&
                        (!targetTier.HasValue || ct.MaHangKH == targetTier.Value || ct.MaHangKH == 0)
                    )
                    .Select(ct => ct.MaKM)
                    .Distinct()
                    .ToListAsync();

                query = query.Where(km => kmIds.Contains(km.MaKM));
            }

            var kmList = await query.OrderByDescending(km => km.NgayBatDau).ToListAsync();

            // Trích xuất Discount Value làm Visual Anchor
            var kmIdsForDiscount = kmList.Select(k => k.MaKM).ToList();
            var maxDiscounts = await _context.ChiTietKhuyenMais
                .Where(ct => kmIdsForDiscount.Contains(ct.MaKM))
                .GroupBy(ct => ct.MaKM)
                .Select(g => new { MaKM = g.Key, MaxPercent = g.Max(ct => ct.PhanTramKM) })
                .ToDictionaryAsync(x => x.MaKM, x => x.MaxPercent);

            var resultList = kmList.Select(km => new PromotionCardVM
            {
                MaKM = km.MaKM,
                Title = km.Ten,
                Description = km.NoiDung,
                TrangThai = km.TrangThai,
                NgayBatDau = km.NgayBatDau,
                NgayKetThuc = km.NgayKetThuc,
                DiscountValue = maxDiscounts.ContainsKey(km.MaKM) ? maxDiscounts[km.MaKM] : 0,
                DiscountUnit = "%",
                IsEligible = true, // Xử lý sâu hơn nếu làm rule check riêng
                IsSelected = false
            }).ToList();

            return Json(resultList);
        }

        /// <summary>
        /// [CỘT 3] API: Promotion Detail & Rule Engine Builder
        /// </summary>
        [HttpGet("Detail/{maKm}")]
        public async Task<IActionResult> GetPromotionDetail(int maKm, [FromQuery] int customerId)
        {
            var km = await _context.ChuongTrinhKhuyenMais.FirstOrDefaultAsync(k => k.MaKM == maKm);
            if (km == null) return NotFound();

            var currentCustomerTier = await _context.KhachHangs
                .Where(k => k.MaKH == customerId)
                .Select(k => k.MaHangKH)
                .FirstOrDefaultAsync();

            // Kéo data kèm thông tin chi tiết để build Rule UI
            var chiTiets = await _context.ChiTietKhuyenMais
                .Where(ct => ct.MaKM == maKm)
                .ToListAsync();

            // Bóc tách tên để render
            var hangKhachIds = chiTiets.Select(c => c.MaHangKH).Distinct();
            var hangKhachDict = await _context.HangKhachHangs.Where(h => hangKhachIds.Contains(h.MaHangKH)).ToDictionaryAsync(h => h.MaHangKH, h => h.TenHang);

            var hangBayIds = chiTiets.Select(c => c.MaHangHangKhong).Distinct();
            var hangBayDict = await _context.HangHangKhongs.Where(h => hangBayIds.Contains(h.MaHangHangKhong)).ToDictionaryAsync(h => h.MaHangHangKhong, h => h.Ten);

            var resultVM = new PromotionDetailVM
            {
                MaKM = km.MaKM,
                TenKM = km.Ten,
                Status = km.TrangThai,
                SemanticStatusColor = km.TrangThai == "Đang áp dụng" ? "success" : "neutral",
                StartDate = km.NgayBatDau,
                EndDate = km.NgayKetThuc,
                MaxPercent = chiTiets.Any() ? chiTiets.Max(ct => ct.PhanTramKM) : 0,
                TimeRemainingText = km.NgayKetThuc > DateTime.Now ? $"Còn {(km.NgayKetThuc - DateTime.Now).Days} ngày" : "Đã hết hạn",
                VisualRules = new List<LogicRuleBlockVM>()
            };

            // BUILD RULE ENGINE (Priority 3 Audit)
            int ruleId = 1;
            foreach (var ct in chiTiets)
            {
                var logicBlock = new LogicRuleBlockVM
                {
                    RuleId = ruleId++,
                    IsSatisfied = (ct.MaHangKH == currentCustomerTier || ct.MaHangKH == 0 || ct.MaHangKH == null),
                    Action = new RuleActionVM { Type = "Giảm", Value = ct.PhanTramKM, Unit = "%" }
                };

                // Tách từng cột thành 1 condition
                if (ct.MaChuyenBay != 0 && ct.MaChuyenBay != null)
                {
                    logicBlock.Conditions.Add(new RuleConditionVM { Field = "Mã chuyến bay", Operator = "=", Value = ct.MaChuyenBay.ToString() });
                }
                if (ct.MaHangHangKhong != 0 && ct.MaHangHangKhong != null)
                {
                    logicBlock.Conditions.Add(new RuleConditionVM { Field = "Hãng bay", Operator = "=", Value = hangBayDict.GetValueOrDefault(ct.MaHangHangKhong, ct.MaHangHangKhong.ToString()) });
                }
                if (ct.MaHangKH != 0 && ct.MaHangKH != null)
                {
                    logicBlock.Conditions.Add(new RuleConditionVM { Field = "Hạng thành viên", Operator = "Là", Value = hangKhachDict.GetValueOrDefault(ct.MaHangKH, ct.MaHangKH.ToString()) });
                }

                // Nếu quy định áp dụng toàn hệ thống (không gò bó gì)
                if (!logicBlock.Conditions.Any())
                {
                    logicBlock.Conditions.Add(new RuleConditionVM { Field = "Áp dụng", Operator = "=", Value = "Tất cả chuyến bay" });
                }

                resultVM.VisualRules.Add(logicBlock);
            }

            return Json(resultVM);
        }

        /// <summary>
        /// [SMART UX] Gợi ý AI - High Priority
        /// </summary>
        [HttpGet("Recommend/{customerId}")]
        public async Task<IActionResult> GetRecommendations(int customerId)
        {
            var customer = await _context.KhachHangs.FindAsync(customerId);
            var recommendations = new List<RecommendationVM>();

            if (customer == null) return Json(recommendations);

            var targetRule = await _context.ChiTietKhuyenMais
                .Include(ct => ct.ChuongTrinhKhuyenMai)
                .Where(ct => ct.MaHangKH == customer.MaHangKH && ct.ChuongTrinhKhuyenMai.TrangThai == "Đang áp dụng")
                .OrderByDescending(ct => ct.PhanTramKM)
                .FirstOrDefaultAsync();

            if (targetRule != null)
            {
                recommendations.Add(new RecommendationVM
                {
                    MaKM = targetRule.MaKM,
                    Priority = "High",
                    Reason = $"Khuyến mãi độc quyền lớn nhất ({targetRule.PhanTramKM}%) dành cho hạng thành viên {customer.MaHangKH}."
                });
            }

            return Json(recommendations);
        }

        /// <summary>
        /// [SMART UX] Real-time Validation Engine
        /// </summary>
        [HttpPost("Validate")]
        public async Task<IActionResult> ValidatePromotion([FromBody] ValidationRequestDTO req)
        {
            var result = new RealTimeValidationVM { IsApplyAllowed = true };

            var km = await _context.ChuongTrinhKhuyenMais.FindAsync(req.MaKM);
            if (km == null || km.TrangThai != "Đang áp dụng" || km.NgayKetThuc < DateTime.Now)
            {
                result.IsApplyAllowed = false;
                result.ErrorMessages.Add("Khuyến mãi không tồn tại hoặc đã hết hạn.");
                return Json(result);
            }

            var rules = await _context.ChiTietKhuyenMais.Where(ct => ct.MaKM == req.MaKM).ToListAsync();

            // Nếu KM có giới hạn chuyến bay cụ thể
            if (rules.Any(r => r.MaChuyenBay != 0 && r.MaChuyenBay != null))
            {
                bool isFlightValid = rules.Any(r => r.MaChuyenBay == req.MaChuyenBayDangChon);
                if (!isFlightValid)
                {
                    result.IsApplyAllowed = false;
                    result.ErrorMessages.Add($"Mã ưu đãi này không áp dụng cho chuyến bay {req.MaChuyenBayDangChon}.");

                    var suggestedFlight = rules.FirstOrDefault(r => r.MaChuyenBay != 0)?.MaChuyenBay;
                    if (suggestedFlight != null)
                        result.UpsellSuggestions.Add($"Gợi ý: Cân nhắc đổi sang chuyến bay mã {suggestedFlight} để tiết kiệm chi phí.");
                }
            }

            return Json(result);
        }
    }

    /// <summary>
    /// Payload DTO cho API Validate (Tránh lộ cấu trúc Entity ra ngoài)
    /// </summary>
    public class ValidationRequestDTO
    {
        public int MaKM { get; set; }
        public int MaKHDangChon { get; set; }
        public int MaChuyenBayDangChon { get; set; }
        public decimal TongTienGioHang { get; set; }
    }
}