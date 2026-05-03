using AirlineTicketManagementSystem.Data;
using AirlineTicketManagementSystem.Enums;
using AirlineTicketManagementSystem.Models;
using AirlineTicketManagementSystem.ViewModels.AirlinePolicy;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace AirlineTicketManagementSystem.Controllers.Staff
{
    [Area("Staff")]
    [Route("Staff/[controller]")]
    public class AirlinePolicyController : Controller
    {
        private readonly AppDbContext _context;

        public AirlinePolicyController(AppDbContext context)
        {
            _context = context;
        }

        // ====================================================================
        // 1. ENTRY POINT - GIAO DIỆN CHÍNH
        // ====================================================================
        [HttpGet]
        public IActionResult Index()
        {
            return View("~/Views/Staff/FlightAudit/AirlinePolicy.cshtml");
        }

        // ====================================================================
        // 2. LẤY DANH SÁCH HÃNG BAY (CHO DROPDOWN)
        // ====================================================================
        [HttpGet("GetAirlines")]
        public async Task<IActionResult> GetAirlines()
        {
            // Bảng này trong CSDL của bạn tên là HangHangKhongs
            var airlines = await _context.HangHangKhongs
                .AsNoTracking()
                .Where(a => a.TrangThai == "Hoạt động" || a.TrangThai == "Active") // Tùy thuộc data của bạn
                .Select(a => new
                {
                    id = a.MaHangHangKhong,
                    name = a.Ten
                })
                .OrderBy(a => a.name)
                .ToListAsync();

            return Json(airlines);
        }

        // ====================================================================
        // 3. DATA GRID - TÌM KIẾM & PHÂN TRANG
        // ====================================================================
        [HttpGet("GetPolicies")]
        public async Task<IActionResult> GetPolicies([FromQuery] PolicySearchViewModel searchModel)
        {
            // ĐÃ SỬA: Trả lại đúng tên thuộc tính Navigation là p.Airline
            var query = _context.AirlinePolicies
                .Include(p => p.Airline)
                .AsNoTracking()
                .AsQueryable();

            // --- LỌC DỮ LIỆU ---
            if (searchModel.AirlineId.HasValue)
            {
                // ĐÃ SỬA: Trả lại đúng tên thuộc tính C# là x.AirlineId
                if (int.TryParse(searchModel.AirlineId.ToString(), out int airlineIdInt))
                {
                    query = query.Where(x => x.AirlineId == airlineIdInt);
                }
            }

            if (searchModel.Category.HasValue)
                query = query.Where(x => x.Category == (int)searchModel.Category.Value);

            if (searchModel.Status.HasValue)
                query = query.Where(x => x.Status == (int)searchModel.Status.Value);

            if (!string.IsNullOrEmpty(searchModel.Keyword))
            {
                var keyword = searchModel.Keyword.Trim().ToLower();
                query = query.Where(x => x.Code.ToLower().Contains(keyword) || x.Title.ToLower().Contains(keyword));
            }

            if (searchModel.ValidFrom.HasValue)
                query = query.Where(x => x.ValidFrom >= searchModel.ValidFrom.Value);

            if (searchModel.ValidTo.HasValue)
                query = query.Where(x => x.ValidTo <= searchModel.ValidTo.Value);

            var totalRecords = await query.CountAsync();

            if (totalRecords == 0)
            {
                return Json(new { data = new List<PolicyListItemViewModel>(), total = 0, page = searchModel.PageIndex });
            }

            var policies = await query
                .OrderByDescending(x => x.LastModifiedAt)
                .Skip((searchModel.PageIndex - 1) * searchModel.PageSize)
                .Take(searchModel.PageSize)
                .Select(x => new PolicyListItemViewModel
                {
                    Id = x.Id,
                    Code = x.Code,
                    Title = x.Title,
                    // ĐÃ SỬA: x.Airline thay vì x.HangHangKhong
                    AirlineName = x.Airline != null ? x.Airline.Ten : "Tất cả mạng bay",
                    CategoryName = ((PolicyCategory)x.Category).ToString(),
                    ValidFrom = x.ValidFrom,
                    ValidTo = x.ValidTo,
                    Status = (PolicyStatus)x.Status,
                    Version = x.Version,
                    LastModifiedAt = x.LastModifiedAt,
                    LastModifiedBy = x.LastModifiedBy
                })
                .ToListAsync();

            return Json(new { data = policies, total = totalRecords, page = searchModel.PageIndex });
        }

        // ====================================================================
        // 4. PANEL CHI TIẾT & LỊCH SỬ (READ-ONLY)
        // ====================================================================
        [HttpGet("GetPolicyDetail/{id}")]
        public async Task<IActionResult> GetPolicyDetail(Guid id)
        {
            // ĐÃ SỬA: Trả lại đúng tên thuộc tính Navigation là p.Airline
            var policy = await _context.AirlinePolicies
                .Include(p => p.Airline)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (policy == null) return NotFound(new { message = "Không tìm thấy quy định trong hệ thống." });

            string idStr = id.ToString();
            var auditLogs = await _context.NhatKyHeThongs
                .Where(log => log.TenBang == "AirlinePolicy" && log.KhoaChinh == idStr)
                .OrderByDescending(log => log.ThoiGian)
                .ToListAsync();

            var detailModel = new PolicyDetailViewModel
            {
                Id = policy.Id,
                Code = policy.Code,
                Title = policy.Title,
                // ĐÃ SỬA: Lấy đúng AirlineId của Entity
                AirlineId = policy.AirlineId,
                Category = (PolicyCategory)policy.Category,
                Description = policy.Description,
                Status = (PolicyStatus)policy.Status,
                ValidFrom = policy.ValidFrom,
                ValidTo = policy.ValidTo,
                RuleJson = policy.RuleJson,
                CurrentVersion = policy.Version,
                CreatedAt = policy.CreatedAt,
                CreatedBy = policy.CreatedBy,

                AppliedRoutes = string.IsNullOrEmpty(policy.AppliedRoutesJson)
                    ? new List<string>()
                    : JsonSerializer.Deserialize<List<string>>(policy.AppliedRoutesJson),

                AppliedFareClasses = string.IsNullOrEmpty(policy.AppliedFareClassesJson)
                    ? new List<string>()
                    : JsonSerializer.Deserialize<List<string>>(policy.AppliedFareClassesJson),

                AuditLogs = auditLogs.Select((a, index) => new PolicyAuditLogViewModel
                {
                    Id = Guid.NewGuid(),
                    Version = policy.Version - index,
                    ChangedBy = a.NguoiThucHien,
                    ChangedAt = a.ThoiGian,
                    Reason = a.HanhDong,
                    ChangesDetail = a.GiaTriMoi
                }).ToList()
            };

            return Json(detailModel);
        }

        // ====================================================================
        // 5. LƯU (TẠO MỚI / CẬP NHẬT)
        // ====================================================================
        [HttpPost("SavePolicy")]
        public async Task<IActionResult> SavePolicy([FromBody] PolicyCreateUpdateViewModel model)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            string currentUser = User.Identity?.Name ?? "SystemAdmin";

            bool isCodeExists = await _context.AirlinePolicies
                .AnyAsync(x => x.Code.Trim().ToLower() == model.Code.Trim().ToLower() && x.Id != model.Id);
            if (isCodeExists) return BadRequest("Mã quy định đã tồn tại trong hệ thống.");

            int selectedAirlineId = 0;
            if (int.TryParse(model.AirlineId.ToString(), out int parsedId))
            {
                selectedAirlineId = parsedId;
            }

            if (model.Id == null || model.Id == Guid.Empty)
            {
                var newPolicy = new AirlinePolicy
                {
                    Id = Guid.NewGuid(),
                    Code = model.Code.Trim(),
                    Title = model.Title.Trim(),
                    // ĐÃ SỬA: Map đúng AirlineId
                    AirlineId = selectedAirlineId > 0 ? selectedAirlineId : 0,
                    Category = (int)model.Category,
                    Description = model.Description,
                    Status = (int)model.Status,
                    ValidFrom = model.ValidFrom,
                    ValidTo = model.ValidTo,
                    RuleJson = string.IsNullOrEmpty(model.RuleJson) ? "{}" : model.RuleJson,
                    AppliedRoutesJson = JsonSerializer.Serialize(model.AppliedRoutes ?? new List<string>()),
                    AppliedFareClassesJson = JsonSerializer.Serialize(model.AppliedFareClasses ?? new List<string>()),
                    Version = 1,
                    CreatedAt = DateTime.Now,
                    CreatedBy = currentUser,
                    LastModifiedAt = DateTime.Now,
                    LastModifiedBy = currentUser
                };

                _context.AirlinePolicies.Add(newPolicy);
                LogSystemAction("Tạo mới", "AirlinePolicy", newPolicy.Id.ToString(), currentUser, "", $"[{newPolicy.Code}] {newPolicy.Title}");
            }
            else
            {
                var existingPolicy = await _context.AirlinePolicies.FirstOrDefaultAsync(p => p.Id == model.Id);
                if (existingPolicy == null) return NotFound(new { message = "Quy định không còn tồn tại." });

                string oldValues = $"Phiên bản: {existingPolicy.Version} | Trạng thái: {existingPolicy.Status}";

                existingPolicy.Version += 1;
                existingPolicy.Code = model.Code.Trim();
                existingPolicy.Title = model.Title.Trim();
                // ĐÃ SỬA: Map đúng AirlineId
                existingPolicy.AirlineId = selectedAirlineId > 0 ? selectedAirlineId : existingPolicy.AirlineId;
                existingPolicy.Category = (int)model.Category;
                existingPolicy.Description = model.Description;
                existingPolicy.Status = (int)model.Status;
                existingPolicy.ValidFrom = model.ValidFrom;
                existingPolicy.ValidTo = model.ValidTo;
                existingPolicy.RuleJson = string.IsNullOrEmpty(model.RuleJson) ? "{}" : model.RuleJson;
                existingPolicy.AppliedRoutesJson = JsonSerializer.Serialize(model.AppliedRoutes ?? new List<string>());
                existingPolicy.AppliedFareClassesJson = JsonSerializer.Serialize(model.AppliedFareClasses ?? new List<string>());
                existingPolicy.LastModifiedAt = DateTime.Now;
                existingPolicy.LastModifiedBy = currentUser;

                _context.AirlinePolicies.Update(existingPolicy);

                string logAction = string.IsNullOrEmpty(model.ChangeReason) ? "Cập nhật" : $"Cập nhật: {model.ChangeReason}";
                LogSystemAction(logAction, "AirlinePolicy", existingPolicy.Id.ToString(), currentUser, oldValues, $"Phiên bản mới: {existingPolicy.Version}");
            }

            try
            {
                await _context.SaveChangesAsync();
                return Ok(new { message = "Lưu quy định thành công!" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Lỗi hệ thống khi lưu dữ liệu.", error = ex.Message });
            }
        }

        // ====================================================================
        // 6. ĐỔI TRẠNG THÁI NHANH
        // ====================================================================
        [HttpPost("ChangeStatus")]
        public async Task<IActionResult> ChangeStatus(Guid id, [FromBody] PolicyStatus newStatus)
        {
            var policy = await _context.AirlinePolicies.FindAsync(id);
            if (policy == null) return NotFound(new { message = "Không tìm thấy quy định." });

            string currentUser = User.Identity?.Name ?? "SystemAdmin";
            string oldStatus = ((PolicyStatus)policy.Status).ToString();

            policy.Status = (int)newStatus;
            policy.LastModifiedAt = DateTime.Now;
            policy.LastModifiedBy = currentUser;

            _context.AirlinePolicies.Update(policy);
            LogSystemAction("Đổi trạng thái", "AirlinePolicy", policy.Id.ToString(), currentUser, oldStatus, newStatus.ToString());

            await _context.SaveChangesAsync();
            return Ok(new { message = "Cập nhật trạng thái thành công!" });
        }

        [HttpPost("EvaluatePolicy")]
        public IActionResult EvaluatePolicy([FromBody] object flightContextData)
        {
            return Ok(new { success = true, isAllowed = true, appliedFee = 0 });
        }

        private void LogSystemAction(string hanhDong, string tenBang, string khoaChinh, string nguoiThucHien, string giaTriCu, string giaTriMoi)
        {
            _context.NhatKyHeThongs.Add(new NhatKyHeThong
            {
                HanhDong = hanhDong,
                TenBang = tenBang,
                KhoaChinh = khoaChinh,
                ThoiGian = DateTime.Now,
                NguoiThucHien = nguoiThucHien,
                GiaTriCu = giaTriCu,
                GiaTriMoi = giaTriMoi
            });
        }
    }
}