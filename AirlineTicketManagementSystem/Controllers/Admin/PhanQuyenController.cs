using AirlineTicketManagementSystem.Data;
using AirlineTicketManagementSystem.Filters;
using AirlineTicketManagementSystem.Models;
using AirlineTicketManagementSystem.ViewModels;
using AirlineTicketManagementSystem.Enums; // Đảm bảo đã có Enum TrangThaiVaiTro
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AirlineTicketManagementSystem.Controllers.Admin
{
    [AuthFilter]
    [RoleFilter("Admin")]
    [Area("Admin")]
    public class PhanQuyenController : Controller
    {
        private readonly AppDbContext _context;

        public PhanQuyenController(AppDbContext context)
        {
            _context = context;
        }

        // ==========================================
        // 1. INDEX - Hiển thị giao diện Matrix
        // ==========================================
        public async Task<IActionResult> Index(int? roleId)
        {
            // A. Lấy danh sách vai trò cho Sidebar
            var roles = await _context.VaiTros
                .Select(r => new RoleItemVM
                {
                    Id = r.MaVaiTro,
                    Name = r.TenVaiTro,
                    Description = r.MoTa,
                    IsSystemRole = r.MaVaiTro <= 4 // Admin, Manager, Customer, Staff
                })
                .ToListAsync();

            // B. Xác định vai trò đang chọn
            int selectedId = roleId ?? roles.FirstOrDefault()?.Id ?? 0;
            var selectedRole = roles.FirstOrDefault(x => x.Id == selectedId);

            // C. Lấy toàn bộ chức năng và quyền của vai trò đó
            var allFunctions = await _context.ChucNangs.ToListAsync();
            var currentPermissions = await _context.PhanQuyens
                .Where(p => p.MaVaiTro == selectedId)
                .ToListAsync();

            // D. FIX LỖI CS1061: Vì DB không có cột MoTa, ta tạo 1 nhóm mặc định
            var permissionGroups = allFunctions
     .GroupBy(f => f.MoTa ?? "Chức năng khác") // Bây giờ cột MoTa đã tồn tại, sẽ không còn lỗi đỏ
     .Select(g => new PermissionGroupVM
     {
         GroupName = g.Key,
         Permissions = g.Select(f => {
             var p = currentPermissions.FirstOrDefault(x => x.MaChucNang == f.MaChucNang);
             return new PermissionItemVM
             {
                 FunctionId = f.MaChucNang,
                 FunctionName = f.Ten,
                 CanView = p?.Xem ?? false,
                 CanCreate = p?.Them ?? false,
                 CanUpdate = p?.Sua ?? false,
                 CanDelete = p?.Xoa ?? false
             };
         }).ToList()
     })
     .ToList();

            var model = new RolePermissionVM
            {
                Roles = roles,
                SelectedRoleId = selectedId,
                SelectedRoleInfo = selectedRole,
                PermissionGroups = permissionGroups,
                LastModified = DateTime.Now,
                ModifiedBy = User.Identity?.Name ?? "Quản trị viên"
            };

            return View("~/Views/Admin/PhanQuyen/Index.cshtml", model);
        }

        // ==========================================
        // 2. SAVE - Lưu Matrix qua AJAX
        // ==========================================
        [HttpPost]
        public async Task<IActionResult> Save([FromBody] SavePermissionRequest request)
        {
            if (request == null || request.RoleId <= 0)
                return Json(new { success = false, message = "Dữ liệu không hợp lệ." });

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // Xóa quyền cũ
                var oldData = _context.PhanQuyens.Where(p => p.MaVaiTro == request.RoleId);
                _context.PhanQuyens.RemoveRange(oldData);

                // Thêm quyền mới
                if (request.Permissions != null && request.Permissions.Any())
                {
                    var newEntries = request.Permissions
                        .Where(p => p.CanView || p.CanCreate || p.CanUpdate || p.CanDelete)
                        .Select(p => new PhanQuyen
                        {
                            MaVaiTro = request.RoleId,
                            MaChucNang = p.FunctionId,
                            Xem = p.CanView,
                            Them = p.CanCreate,
                            Sua = p.CanUpdate,
                            Xoa = p.CanDelete
                        });

                    await _context.PhanQuyens.AddRangeAsync(newEntries);
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Json(new { success = true, message = "Cập nhật phân quyền thành công!" });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return Json(new { success = false, message = "Lỗi: " + ex.Message });
            }
        }

        // ==========================================
        // 3. CLONE - Nhân bản vai trò
        // ==========================================
        [HttpPost]
        public async Task<IActionResult> CloneRole(int sourceRoleId, string newRoleName)
        {
            if (string.IsNullOrEmpty(newRoleName))
                return Json(new { success = false, message = "Tên vai trò mới không được để trống." });

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var newRole = new VaiTro
                {
                    TenVaiTro = newRoleName,
                    TrangThai =TrangThaiVaiTro.HoatDong
                };
                _context.VaiTros.Add(newRole);
                await _context.SaveChangesAsync();

                var sourcePerms = await _context.PhanQuyens
                    .Where(p => p.MaVaiTro == sourceRoleId)
                    .ToListAsync();

                var clonedPerms = sourcePerms.Select(p => new PhanQuyen
                {
                    MaVaiTro = newRole.MaVaiTro,
                    MaChucNang = p.MaChucNang,
                    Xem = p.Xem,
                    Them = p.Them,
                    Sua = p.Sua,
                    Xoa = p.Xoa
                });

                await _context.PhanQuyens.AddRangeAsync(clonedPerms);
                await _context.SaveChangesAsync();

                await transaction.CommitAsync();
                return Json(new { success = true, roleId = newRole.MaVaiTro });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return Json(new { success = false, message = "Lỗi nhân bản: " + ex.Message });
            }
        }

        // ==========================================
        // 4. ROLE MANAGEMENT - Tạo & Xóa
        // ==========================================
        [HttpPost]
        public async Task<IActionResult> CreateRole(string name, string desc)
        {
            if (string.IsNullOrEmpty(name)) return BadRequest();

            var role = new VaiTro
            {
                TenVaiTro = name,
                MoTa = desc,
                TrangThai = TrangThaiVaiTro.HoatDong
            };

            _context.VaiTros.Add(role);
            await _context.SaveChangesAsync();
            return RedirectToAction("Index", new { roleId = role.MaVaiTro });
        }

        [HttpPost]
        public async Task<IActionResult> DeleteRole(int id)
        {
            if (id <= 4)
                return Json(new { success = false, message = "Đây là vai trò hệ thống, không thể xóa." });

            var role = await _context.VaiTros.FindAsync(id);
            if (role == null) return Json(new { success = false, message = "Không tìm thấy vai trò." });

            _context.VaiTros.Remove(role);
            await _context.SaveChangesAsync();
            return Json(new { success = true });
        }
    }
}