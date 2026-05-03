using AirlineTicketManagementSystem.Data;
using AirlineTicketManagementSystem.Filters;
using AirlineTicketManagementSystem.Models;
using AirlineTicketManagementSystem.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using AirlineTicketManagementSystem.Enums;

namespace AirlineTicketManagementSystem.Controllers.Admin
{
    [AuthFilter]
    [RoleFilter("Admin")]
    [Area("Admin")]
    public class UserController : Controller
    {
        private readonly AppDbContext _context;

        public UserController(AppDbContext context)
        {
            _context = context;
        }

        // ===================== LIST =====================
        public IActionResult Index(string search, int? roleFilter, bool? statusFilter, int page = 1)
        {
            const int pageSize = 10;

            var query = _context.TaiKhoans
                .Include(x => x.VaiTro)
                .AsNoTracking()
                .AsQueryable();

            // 🔍 SEARCH
            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(x =>
                    x.Username.Contains(search) ||
                    x.Email.Contains(search));
            }

            // 🎭 ROLE FILTER
            if (roleFilter.HasValue)
            {
                query = query.Where(x => x.MaVaiTro == roleFilter.Value);
            }

            // 🔒 STATUS FILTER
            if (statusFilter.HasValue)
            {
                query = query.Where(x => x.TrangThai == statusFilter.Value);
            }

            // 📊 COUNT
            int totalItems = query.Count();

            // 📄 DATA
            var users = query
                .OrderByDescending(x => x.NgayTao)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new UserItemVM
                {
                    MaTK = x.MaTK,
                    Username = x.Username,
                    Email = x.Email,
                    MaVaiTro = x.MaVaiTro,
                    VaiTro = x.VaiTro.TenVaiTro,
                    TrangThai = x.TrangThai,
                    NgayTao = x.NgayTao
                })
                .ToList();

            var model = new AdminUser
            {
                Users = users,
                Search = search,
                RoleFilter = roleFilter,
                StatusFilter = statusFilter,
                CurrentPage = page,
                TotalPages = (int)Math.Ceiling((double)totalItems / pageSize),

                // 🔥 load roles trực tiếp
                Roles = _context.VaiTros
                    .AsNoTracking()
                    .Where(r => r.TrangThai == TrangThaiVaiTro.HoatDong)
                    .ToList()
            };

            return View("~/Views/Admin/User/Index.cshtml", model);
        }

        // ===================== CREATE / UPDATE =====================
        [HttpPost]
        public IActionResult Save([FromBody] UserItemVM vm)
        {
            if (vm == null)
                return BadRequest();

            TaiKhoan entity;

            if (vm.MaTK == 0)
            {
                // CREATE
                entity = new TaiKhoan
                {
                    Username = vm.Username,
                    Email = vm.Email,
                    Password = BCrypt.Net.BCrypt.HashPassword("123456"),  // ⚠️ TODO: hash
                    MaVaiTro = vm.MaVaiTro,
                    TrangThai = true,
                    NgayTao = DateTime.Now
                };

                _context.TaiKhoans.Add(entity);
            }
            else
            {
                // UPDATE
                entity = _context.TaiKhoans.Find(vm.MaTK);
                if (entity == null) return NotFound();

                entity.Username = vm.Username;
                entity.Email = vm.Email;
                entity.MaVaiTro = vm.MaVaiTro;
            }

            _context.SaveChanges();
            return Ok();
        }

        // ===================== DELETE =====================
        [HttpDelete]
        public IActionResult Delete(int id)
        {
            var user = _context.TaiKhoans.Find(id);
            if (user == null) return NotFound();

            _context.TaiKhoans.Remove(user);
            _context.SaveChanges();

            return Ok();
        }

        // ===================== LOCK / UNLOCK =====================
        [HttpPost]
        public IActionResult ToggleStatus(int id)
        {
            var user = _context.TaiKhoans.Find(id);
            if (user == null) return NotFound();

            user.TrangThai = !user.TrangThai;
            _context.SaveChanges();

            return Ok();
        }

        // ===================== GET DETAIL =====================
        [HttpGet]
        public IActionResult Get(int id)
        {
            var user = _context.TaiKhoans
                .Include(x => x.VaiTro)
                .Where(x => x.MaTK == id)
                .Select(x => new UserItemVM
                {
                    MaTK = x.MaTK,
                    Username = x.Username,
                    Email = x.Email,
                    MaVaiTro = x.MaVaiTro,
                    VaiTro = x.VaiTro.TenVaiTro,
                    TrangThai = x.TrangThai,
                    NgayTao = x.NgayTao
                })
                .FirstOrDefault();

            if (user == null) return NotFound();

            return Json(user);
        }

        [HttpGet]
        public IActionResult Export(string search, int? roleFilter, bool? statusFilter)
        {
            var query = _context.TaiKhoans
                .Include(x => x.VaiTro)
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(x =>
                    x.Username.Contains(search) ||
                    x.Email.Contains(search));
            }

            if (roleFilter.HasValue)
            {
                query = query.Where(x => x.MaVaiTro == roleFilter.Value);
            }

            if (statusFilter.HasValue)
            {
                query = query.Where(x => x.TrangThai == statusFilter.Value);
            }

            var users = query.Select(x => new
            {
                x.Username,
                x.Email,
                VaiTro = x.VaiTro.TenVaiTro,
                TrangThai = x.TrangThai ? "Hoạt động" : "Bị khóa",
                NgayTao = x.NgayTao
            }).ToList();


            using (var package = new ExcelPackage())
            {
                var ws = package.Workbook.Worksheets.Add("Users");

                ws.Cells[1, 1].Value = "Username";
                ws.Cells[1, 2].Value = "Email";
                ws.Cells[1, 3].Value = "Vai trò";
                ws.Cells[1, 4].Value = "Trạng thái";
                ws.Cells[1, 5].Value = "Ngày tạo";

                for (int i = 0; i < users.Count; i++)
                {
                    ws.Cells[i + 2, 1].Value = users[i].Username;
                    ws.Cells[i + 2, 2].Value = users[i].Email;
                    ws.Cells[i + 2, 3].Value = users[i].VaiTro;
                    ws.Cells[i + 2, 4].Value = users[i].TrangThai;
                    ws.Cells[i + 2, 5].Value = users[i].NgayTao.ToString("dd/MM/yyyy");
                }

                ws.Cells.AutoFitColumns();

                var file = package.GetAsByteArray();

                return File(file,
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    $"Users_{DateTime.Now:yyyyMMddHHmmss}.xlsx");
            }
        }
    }
}