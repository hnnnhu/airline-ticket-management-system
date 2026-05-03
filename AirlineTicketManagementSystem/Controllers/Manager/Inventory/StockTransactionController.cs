using AirlineTicketManagementSystem.Data;
using AirlineTicketManagementSystem.Enums;
using AirlineTicketManagementSystem.Models;
using AirlineTicketManagementSystem.ViewModels.Inventory;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http; // Thêm thư viện này để dùng Session
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

// Nếu bạn cài NuGet package "Rotativa.AspNetCore" để xuất file PDF trực tiếp, hãy bỏ comment dòng dưới
// using Rotativa.AspNetCore; 

namespace AirlineTicketManagementSystem.Controllers.Manager.Inventory
{
    [Area("Manager")]
    [Route("manager/stock-transaction")]
    public class StockTransactionController : Controller
    {
        private readonly AppDbContext _context;

        public StockTransactionController(AppDbContext context)
        {
            _context = context;
        }

        // ============================================================================
        // 📊 SCREEN 1: DANH SÁCH PHIẾU NHẬP/XUẤT (Transaction List)
        // ============================================================================
        [HttpGet("")]
        public async Task<IActionResult> Index([FromQuery] StockTransactionViewModel.TransactionFilter filter)
        {
            filter ??= new StockTransactionViewModel.TransactionFilter();
            filter.CurrentPage = filter.CurrentPage < 1 ? 1 : filter.CurrentPage;
            filter.PageSize = filter.PageSize < 10 ? 20 : filter.PageSize;

            var viewModel = new StockTransactionViewModel { Filter = filter };
            var transactions = new List<StockTransactionViewModel.TransactionListItemViewModel>();
            int totalRecords = 0;

            if (string.IsNullOrEmpty(filter.TransactionType) || filter.TransactionType == "IMPORT")
            {
                var queryIn = _context.PhieuNhapVes.Include(p => p.NhanVien).AsQueryable();

                if (!string.IsNullOrEmpty(filter.ReceiptCode) && int.TryParse(filter.ReceiptCode, out int id))
                    queryIn = queryIn.Where(p => p.MaPhieuNhap == id);
                if (filter.FromDate.HasValue) queryIn = queryIn.Where(p => p.NgayNhap >= filter.FromDate);
                if (filter.ToDate.HasValue) queryIn = queryIn.Where(p => p.NgayNhap <= filter.ToDate);

                totalRecords += await queryIn.CountAsync();
                var imports = await queryIn
                    .OrderByDescending(p => p.NgayNhap)
                    .Skip((filter.CurrentPage - 1) * filter.PageSize).Take(filter.PageSize)
                    .Select(p => new StockTransactionViewModel.TransactionListItemViewModel
                    {
                        TransactionId = p.MaPhieuNhap,
                        TransactionType = "IMPORT",
                        TransactionDate = p.NgayNhap,
                        CreatedBy = p.NhanVien.Ho + " " + p.NhanVien.Ten,
                        TotalValue = p.TongTien,
                        Note = p.GhiChu,
                        Status = p.TrangThai
                    }).ToListAsync();

                foreach (var item in imports)
                {
                    item.TotalQuantity = await _context.ChiTietPhieuNhaps.Where(c => c.MaPhieuNhap == item.TransactionId).SumAsync(c => c.SoLuong);
                }
                transactions.AddRange(imports);
            }

            viewModel.PagedTransactions = new StockTransactionViewModel.PagedResult<StockTransactionViewModel.TransactionListItemViewModel>
            {
                Items = transactions.OrderByDescending(t => t.TransactionDate).ToList(),
                TotalRecords = totalRecords,
                CurrentPage = filter.CurrentPage,
                PageSize = filter.PageSize
            };

            return View("~/Views/Manager/Inventory/StockTransaction/Index.cshtml", viewModel);
        }

        // ============================================================================
        // 📥 SCREEN 2: PHIẾU NHẬP KHO (Goods Receipt) - Thiết kế Form + Line Items
        // ============================================================================
        [HttpGet("create-import")]
        public async Task<IActionResult> CreateImport()
        {
            ViewBag.Flights = await _context.ChuyenBays.Select(c => new { c.MaChuyenBay, Display = $"{c.SoHieuMayBay} - {c.Ten}" }).ToListAsync();
            ViewBag.ServiceClasses = await _context.HangDichVus.ToListAsync();

            return View("~/Views/Manager/Inventory/StockTransaction/CreateImport.cshtml", new StockTransactionViewModel.CreateImportReceiptInputModel());
        }

        [HttpPost("create-import")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateImport([FromBody] StockTransactionViewModel.CreateImportReceiptInputModel model)
        {
            // --- ĐOẠN CODE "CHỤP X-QUANG" LỖI ---
            if (model == null)
            {
                return BadRequest(new { success = false, message = "Model bị null. JS đã gửi sai định dạng JSON." });
            }

            if (!ModelState.IsValid)
            {
                // Gom tất cả các lỗi chi tiết của ModelState thành 1 chuỗi
                var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList();
                var errorString = string.Join(" | ", errors);

                return BadRequest(new { success = false, message = "Chi tiết lỗi: " + errorString });
            }

            if (model.Items == null || !model.Items.Any())
                return BadRequest(new { success = false, message = "Phải có ít nhất 1 sản phẩm (chuyến bay) để nhập kho." });

            // 2. LẤY MaNV TỪ SESSION ĐĂNG NHẬP
            int? currentUserId = 133;

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // 3. Tạo Phiếu Nhập (Header)
                var phieuNhap = new PhieuNhapVe
                {
                    MaNV = currentUserId.Value,
                    NgayNhap = DateTime.Now,
                    GhiChu = model.GhiChu,
                    TrangThai = "Completed",
                    TongTien = model.Items.Sum(i => i.SoLuong * i.DonGiaNhap)
                };
                _context.PhieuNhapVes.Add(phieuNhap);
                await _context.SaveChangesAsync(); // Lưu để lấy MaPhieuNhap

                // 4. Xử lý Line Items
                foreach (var item in model.Items)
                {
                    var khoVe = await _context.KhoVes.FirstOrDefaultAsync(k => k.MaChuyenBay == item.MaChuyenBay && k.MaHangDichVu == item.MaHangDichVu);
                    if (khoVe == null)
                    {
                        khoVe = new KhoVe
                        {
                            MaChuyenBay = item.MaChuyenBay,
                            MaHangDichVu = item.MaHangDichVu,
                            GiaVeCoBan = item.DonGiaNhap,
                            TongVe = 0,
                            VeDaBan = 0,
                            TrangThai = "Active",
                            NgayCapNhat = DateTime.Now
                        };
                        _context.KhoVes.Add(khoVe);
                        await _context.SaveChangesAsync(); // Lưu để lấy MaKhoVe
                    }

                    // Cập nhật Snapshot Tồn Kho
                    khoVe.TongVe += item.SoLuong;
                    khoVe.NgayCapNhat = DateTime.Now;

                    // Lưu Chi Tiết Line Item
                    _context.ChiTietPhieuNhaps.Add(new ChiTietPhieuNhap
                    {
                        MaPhieuNhap = phieuNhap.MaPhieuNhap,
                        MaKhoVe = khoVe.MaKhoVe,
                        SoLuong = item.SoLuong,
                        DonGia = item.DonGiaNhap
                    });

                    // Sinh vé vật lý nếu có truyền danh sách ghế
                    if (!string.IsNullOrEmpty(item.DanhSachSoGhe))
                    {
                        var seats = item.DanhSachSoGhe.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
                        foreach (var seat in seats)
                        {
                            _context.Ves.Add(new Ve { MaKhoVe = khoVe.MaKhoVe, SoGhe = seat.Trim(), TrangThai = TrangThaiVe.Available });
                        }
                    }
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Json(new { success = true, message = "Tạo phiếu nhập kho thành công.", maPhieu = phieuNhap.MaPhieuNhap });
            }
            catch (Microsoft.EntityFrameworkCore.DbUpdateException dbEx)
            {
                await transaction.RollbackAsync();
                var innerMessage = dbEx.InnerException != null ? dbEx.InnerException.Message : dbEx.Message;
                return Json(new { success = false, message = "Lỗi Database: " + innerMessage });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return Json(new { success = false, message = "Lỗi hệ thống: " + ex.Message });
            }
        }

        // ============================================================================
        // 📤 SCREEN 3: PHIẾU XUẤT KHO (Goods Issue)
        // ============================================================================
        [HttpPost("create-export")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateExport([FromBody] StockTransactionViewModel.CreateExportReceiptInputModel model)
        {
            if (model.Items == null || !model.Items.Any())
                return BadRequest(new { success = false, message = "Vui lòng chọn vé cần xuất." });

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                foreach (var item in model.Items)
                {
                    var khoVe = await _context.KhoVes.FromSqlInterpolated($"SELECT * FROM KhoVe WITH (UPDLOCK) WHERE MaKhoVe = {item.MaKhoVe}").FirstOrDefaultAsync();

                    if (khoVe == null) throw new Exception($"Kho vé {item.MaKhoVe} không tồn tại.");

                    int availableStock = khoVe.TongVe - khoVe.VeDaBan;

                    if (availableStock < item.SoLuong)
                        throw new Exception($"Vượt tồn kho! Kho {item.MaKhoVe} chỉ còn {availableStock} vé.");

                    khoVe.VeDaBan += item.SoLuong;
                    khoVe.NgayCapNhat = DateTime.Now;

                    _context.NhatKyHeThongs.Add(new NhatKyHeThong
                    {
                        TenBang = "KhoVe",
                        KhoaChinh = khoVe.MaKhoVe.ToString(),
                        HanhDong = $"Xuất kho: {model.LyDoXuat} ({item.SoLuong} vé)",
                        ThoiGian = DateTime.Now,
                        NguoiThucHien = User.Identity?.Name ?? "System"
                    });
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
                return Json(new { success = true, message = "Xác nhận xuất kho thành công." });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return Json(new { success = false, message = ex.Message });
            }
        }

        // ============================================================================
        // 📄 SCREEN 4: CHI TIẾT PHIẾU (Drawer / Modal)
        // ============================================================================
        [HttpGet("detail/import/{id}")]
        public async Task<IActionResult> ImportDetail(int id)
        {
            var receipt = await _context.PhieuNhapVes
                .Include(p => p.NhanVien)
                .Include(p => p.ChiTietPhieuNhaps).ThenInclude(c => c.KhoVe).ThenInclude(k => k.ChuyenBay).ThenInclude(cb => cb.HangHangKhong)
                .Include(p => p.ChiTietPhieuNhaps).ThenInclude(c => c.KhoVe).ThenInclude(k => k.HangDichVu)
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.MaPhieuNhap == id);

            if (receipt == null) return NotFound("Không tìm thấy phiếu.");

            var vm = new StockTransactionViewModel.ImportReceiptDetailViewModel
            {
                MaPhieuNhap = receipt.MaPhieuNhap,
                NgayNhap = receipt.NgayNhap,
                GhiChu = receipt.GhiChu,
                TrangThai = receipt.TrangThai,
                TongTien = receipt.TongTien,
                NhanVienNhan = receipt.NhanVien != null ? $"{receipt.NhanVien.Ho} {receipt.NhanVien.Ten}" : "N/A",
                Items = receipt.ChiTietPhieuNhaps.Select(c => new StockTransactionViewModel.ReceiptItemDetail
                {
                    FlightCode = c.KhoVe.ChuyenBay.SoHieuMayBay,
                    AirlineName = c.KhoVe.ChuyenBay.HangHangKhong.Ten,
                    ServiceClass = c.KhoVe.HangDichVu.TenHang,
                    Quantity = c.SoLuong,
                    UnitPrice = c.DonGia
                }).ToList()
            };

            return PartialView("~/Views/Manager/Inventory/StockTransaction/_ImportDetailDrawer.cshtml", vm);
        }

        // ============================================================================
        // 🖨️ SCREEN 5: XUẤT FILE PDF PHIẾU NHẬP
        // ============================================================================
        [HttpGet("export-pdf/{id}")]
        public async Task<IActionResult> ExportImportReceiptPdf(int id)
        {
            // 1. Lấy dữ liệu hoàn chỉnh từ Database
            var receipt = await _context.PhieuNhapVes
                .Include(p => p.NhanVien)
                .Include(p => p.ChiTietPhieuNhaps).ThenInclude(c => c.KhoVe).ThenInclude(k => k.ChuyenBay).ThenInclude(cb => cb.HangHangKhong)
                .Include(p => p.ChiTietPhieuNhaps).ThenInclude(c => c.KhoVe).ThenInclude(k => k.HangDichVu)
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.MaPhieuNhap == id);

            if (receipt == null) return NotFound("Không tìm thấy phiếu nhập.");

            // 2. Map sang ViewModel
            var vm = new StockTransactionViewModel.ImportReceiptDetailViewModel
            {
                MaPhieuNhap = receipt.MaPhieuNhap,
                NgayNhap = receipt.NgayNhap,
                GhiChu = receipt.GhiChu,
                TrangThai = receipt.TrangThai,
                TongTien = receipt.TongTien,
                NhanVienNhan = receipt.NhanVien != null ? $"{receipt.NhanVien.Ho} {receipt.NhanVien.Ten}" : "N/A",
                Items = receipt.ChiTietPhieuNhaps.Select(c => new StockTransactionViewModel.ReceiptItemDetail
                {
                    FlightCode = c.KhoVe.ChuyenBay.SoHieuMayBay,
                    AirlineName = c.KhoVe.ChuyenBay.HangHangKhong.Ten,
                    ServiceClass = c.KhoVe.HangDichVu.TenHang,
                    Quantity = c.SoLuong,
                    UnitPrice = c.DonGia
                }).ToList()
            };

            // --- CÁCH 1: TRẢ VỀ DẠNG FILE DOWNLOAD PDF (Cần dùng Rotativa.AspNetCore) ---
            // Nếu bạn đã cài Rotativa, chỉ cần mở comment dòng code bên dưới:
            /*
            return new ViewAsPdf("~/Views/Manager/Inventory/StockTransaction/ImportReceiptPdfTemplate.cshtml", vm)
            {
                FileName = $"PhieuNhapKho_{id}.pdf",
                PageOrientation = Rotativa.AspNetCore.Options.Orientation.Portrait,
                PageSize = Rotativa.AspNetCore.Options.Size.A4
            };
            */

            // --- CÁCH 2: TRẢ VỀ TRANG HTML ĐỂ IN (Mặc định không cần cài thêm thư viện) ---
            // Frontend sẽ mở trang này lên và tự động gọi window.print() để người dùng lưu PDF
            return View("~/Views/Manager/Inventory/StockTransaction/ImportReceiptPdfTemplate.cshtml", vm);
        }

        // ============================================================================
        // 📦 SCREEN 6: TỒN KHO (Inventory Snapshot & Ledger)
        // ============================================================================
        [HttpGet("stock-ledger/{maKhoVe}")]
        public async Task<IActionResult> StockLedger(int maKhoVe)
        {
            var khoVe = await _context.KhoVes
                .Include(k => k.ChuyenBay)
                .Include(k => k.HangDichVu)
                .AsNoTracking()
                .FirstOrDefaultAsync(k => k.MaKhoVe == maKhoVe);

            if (khoVe == null) return NotFound();

            var vm = new StockTransactionViewModel.StockLedgerViewModel
            {
                MaKhoVe = khoVe.MaKhoVe,
                FlightCode = khoVe.ChuyenBay.SoHieuMayBay,
                ServiceClass = khoVe.HangDichVu.TenHang,
                OpeningBalance = 0,
                ClosingBalance = khoVe.TongVe - khoVe.VeDaBan
            };

            return PartialView("~/Views/Manager/Inventory/StockTransaction/_StockLedgerModal.cshtml", vm);
        }

        // ============================================================================
        // 🧠 SMART FEATURES (API hỗ trợ Frontend UX)
        // ============================================================================
        [HttpGet("api/check-stock/{maKhoVe}")]
        public async Task<IActionResult> CheckRealTimeStock(int maKhoVe)
        {
            var khoVe = await _context.KhoVes.AsNoTracking().FirstOrDefaultAsync(k => k.MaKhoVe == maKhoVe);
            if (khoVe == null) return NotFound();

            return Json(new
            {
                Available = khoVe.TongVe - khoVe.VeDaBan,
                BasePrice = khoVe.GiaVeCoBan,
                IsLowStock = (khoVe.TongVe - khoVe.VeDaBan) <= 5
            });
        }
    }
}