using AirlineTicketManagementSystem.Data;
using AirlineTicketManagementSystem.ViewModels.Staff;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ClosedXML.Excel;
using System.IO;

using AirlineTicketManagementSystem.Enums;

namespace AirlineTicketManagementSystem.Controllers.Staff
{
    [Area("Staff")]
    public class OrderManagementController : Controller
    {
        private readonly AppDbContext _context;

        public OrderManagementController(AppDbContext context)
        {
            _context = context;
        }

        #region 0. DANH SÁCH & TÌM KIẾM (INDEX)

        /// <summary>
        /// Màn hình chính: Render Grid danh sách đơn hàng với Search, Filter, Sort & Pagination
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Index([FromQuery] OrderSearchRequest request)
        {
            var query = _context.HoaDons
                .AsNoTracking()
                .AsQueryable();

            // 1. Áp dụng Keyword Search (Nâng cấp độ chính xác)
            if (!string.IsNullOrWhiteSpace(request.Keyword))
            {
                var keyword = request.Keyword.Trim();
                var keywordLower = keyword.ToLower();

                int? searchId = null;
                if (keywordLower.StartsWith("ord") && int.TryParse(keywordLower.Replace("ord", ""), out int parsedId))
                {
                    searchId = parsedId;
                }

                query = query.Where(h =>
                    (searchId.HasValue && h.MaHoaDon == searchId.Value) ||
                    h.KhachHang.Email.Contains(keyword) ||
                    h.KhachHang.SDT.Contains(keyword) ||
                    h.KhachHang.Ho.Contains(keyword) ||
                    h.KhachHang.Ten.Contains(keyword)
                );
            }

            // 2. Áp dụng Filter Trạng thái
            if (!string.IsNullOrWhiteSpace(request.Status))
            {
                query = query.Where(h => h.TrangThai == request.Status);
            }

            // 3. Áp dụng Filter theo Hãng bay
            if (!string.IsNullOrWhiteSpace(request.AirlineCode))
            {
                var airlineSearch = request.AirlineCode.Trim();
                query = query.Where(h => h.ChiTietHoaDons.Any(ct =>
                    ct.VeKhachHang.Ve.KhoVe.ChuyenBay.HangHangKhong.Ten.Contains(airlineSearch)));
            }

            // 4. Lọc theo Ngày bay 
            if (request.FromDate.HasValue)
            {
                var fromDate = request.FromDate.Value.Date;
                query = query.Where(h => h.ChiTietHoaDons.Any(ct =>
                    ct.VeKhachHang.Ve.KhoVe.ChuyenBay.NgayBay >= fromDate));
            }
            if (request.ToDate.HasValue)
            {
                var toDate = request.ToDate.Value.Date.AddDays(1);
                query = query.Where(h => h.ChiTietHoaDons.Any(ct =>
                    ct.VeKhachHang.Ve.KhoVe.ChuyenBay.NgayBay < toDate));
            }

            // 5. Áp dụng Sorting
            query = request.SortBy switch
            {
                "PriceDesc" => query.OrderByDescending(h => h.ThanhTien),
                "PriceAsc" => query.OrderBy(h => h.ThanhTien),
                "Status" => query.OrderBy(h => h.TrangThai).ThenByDescending(h => h.NgayLapHoaDon),
                _ => query.OrderByDescending(h => h.NgayLapHoaDon) // Mặc định "Newest"
            };

            // 6. Pagination
            int totalRecords = await query.CountAsync();

            // 7. Projection trực tiếp 
            var orderIds = await query
                // ĐÃ SỬA: Xóa bỏ .OrderByDescending(h => h.MaHoaDon) để giữ nguyên cấu trúc Sort ở bước 5
                .Skip((request.PageIndex - 1) * request.PageSize)
                .Take(request.PageSize)
                .Select(h => h.MaHoaDon)
                .ToListAsync();

            var items = await _context.HoaDons
                .Where(h => orderIds.Contains(h.MaHoaDon))
                .Select(h => new OrderCardViewModel

                {
                    OrderId = h.MaHoaDon,
                    Status = h.TrangThai,

                    CanEdit = h.TrangThai == "Chờ thanh toán",
                    CanCancel = h.TrangThai == "Chờ thanh toán" || h.TrangThai == "Đã thanh toán",

                    CustomerName = h.KhachHang != null
                        ? h.KhachHang.Ho + " " + h.KhachHang.Ten
                        : "Khách vãng lai",

                    CustomerEmail = h.KhachHang != null
                        ? h.KhachHang.Email
                        : "",

                    TotalAmount = h.ThanhTien,

                    Tags = h.ChiTietHoaDons.Count() > 1
                        ? new List<string> { "Nhiều vé" }
                        : new List<string> { "1 chiều" },

                    DepartureIATA = h.ChiTietHoaDons
                        .Select(x => x.VeKhachHang.Ve.KhoVe.ChuyenBay.SanBayDi.MaIATA)
                        .FirstOrDefault(),

                    ArrivalIATA = h.ChiTietHoaDons
                        .Select(x => x.VeKhachHang.Ve.KhoVe.ChuyenBay.SanBayDen.MaIATA)
                        .FirstOrDefault(),

                    AirlineName = h.ChiTietHoaDons
                        .Select(x => x.VeKhachHang.Ve.KhoVe.ChuyenBay.HangHangKhong.Ten)
                        .FirstOrDefault(),

                    FlightDate = h.ChiTietHoaDons
                        .Select(x => x.VeKhachHang.Ve.KhoVe.ChuyenBay.NgayBay)
                        .FirstOrDefault()
                })
                .ToListAsync();

            // ĐÃ SỬA: Sắp xếp lại danh sách items theo đúng thứ tự của orderIds ban đầu (khắc phục lỗi Contains làm lộn xộn dữ liệu)
            items = items.OrderBy(i => orderIds.IndexOf(i.OrderId)).ToList();

            var result = new PagedResult<OrderCardViewModel>
            {
                Items = items,
                TotalRecords = totalRecords,
                PageIndex = request.PageIndex,
                PageSize = request.PageSize
            };

            // 8. Truyền dữ liệu cho View
            ViewBag.SearchRequest = request;
            ViewBag.Statuses = new List<string> { "Đã thanh toán", "Chờ thanh toán", "Đã hủy", "Hoàn tất" };
            ViewBag.Airlines = await _context.HangHangKhongs.Select(a => a.Ten).Distinct().ToListAsync();

            return View("~/Views/Staff/Sales/OrderManagement/Index.cshtml", result);
        }
        #endregion

        #region 0.5 CHI TIẾT ĐƠN HÀNG (DRAWER API)
        /// <summary>
        /// API lấy chi tiết đơn hàng cho Drawer / Modal 
        /// </summary>
        /// 

        [HttpGet]
        public async Task<IActionResult> GetOrderDetails(int id)
        {
            var order = await _context.HoaDons
                .Include(h => h.KhachHang)
                .Include(h => h.ChiTietHoaDons).ThenInclude(ct => ct.VeKhachHang).ThenInclude(vkh => vkh.Ve).ThenInclude(v => v.KhoVe).ThenInclude(kv => kv.ChuyenBay).ThenInclude(cb => cb.HangHangKhong)
                .Include(h => h.ChiTietHoaDons).ThenInclude(ct => ct.VeKhachHang).ThenInclude(vkh => vkh.Ve).ThenInclude(v => v.KhoVe).ThenInclude(kv => kv.ChuyenBay).ThenInclude(cb => cb.SanBayDi)
                .Include(h => h.ChiTietHoaDons).ThenInclude(ct => ct.VeKhachHang).ThenInclude(vkh => vkh.Ve).ThenInclude(v => v.KhoVe).ThenInclude(kv => kv.ChuyenBay).ThenInclude(cb => cb.SanBayDen)
                .AsNoTracking()
                .FirstOrDefaultAsync(h => h.MaHoaDon == id);

            if (order == null)
                return NotFound(new { success = false, message = "Không tìm thấy đơn hàng!" });

            var detailVm = new OrderDetailViewModel
            {
                OrderId = order.MaHoaDon,
                CreatedDate = order.NgayLapHoaDon,
                Status = order.TrangThai,
                OriginalPrice = order.TongTien,
                DiscountAmount = order.TongTienKM,
                FinalPrice = order.ThanhTien,

                Buyer = order.KhachHang != null ? new OrderCustomerViewModel
                {
                    CustomerId = order.KhachHang.MaKH,
                    FullName = order.KhachHang.Ho + " " + order.KhachHang.Ten,
                    Phone = order.KhachHang.SDT,
                    Email = order.KhachHang.Email,
                    IdentityNumber = order.KhachHang.SoHoChieu
                } : null,

                Tickets = order.ChiTietHoaDons.Select(ct => new OrderTicketViewModel
                {
                    TicketId = ct.MaVeKhachHang,
                    PassengerName = "Hành khách " + (ct.MaVeKhachHang),

                    Route = $"{ct.VeKhachHang?.Ve?.KhoVe?.ChuyenBay?.SanBayDi?.MaIATA} → {ct.VeKhachHang?.Ve?.KhoVe?.ChuyenBay?.SanBayDen?.MaIATA}",
                    AirlineName = ct.VeKhachHang?.Ve?.KhoVe?.ChuyenBay?.HangHangKhong?.Ten,
                    FlightNumber = ct.VeKhachHang?.Ve?.KhoVe?.ChuyenBay?.SoHieuMayBay,
                    FlightDate = ct.VeKhachHang?.Ve?.KhoVe?.ChuyenBay?.NgayBay ?? DateTime.MinValue,
                    DepartureTime = ct.VeKhachHang?.Ve?.KhoVe?.ChuyenBay?.GioBay ?? TimeSpan.Zero,
                    ArrivalTime = ct.VeKhachHang?.Ve?.KhoVe?.ChuyenBay?.GioDen ?? TimeSpan.Zero,

                    SeatClass = "Phổ thông",
                    SeatNumber = ct.VeKhachHang?.Ve?.SoGhe,
                    BaggageAllowance = ct.VeKhachHang?.HanhLy ?? 0,

                    TicketPrice = (ct.GiaSauKhuyenMai > 0 ? ct.GiaSauKhuyenMai : ct.GiaGoc),
                }).ToList()
            };

            return Json(new { success = true, data = detailVm });
        }
        #endregion

        #region 1. CHỈNH SỬA ĐƠN HÀNG (EDIT)

        [HttpGet]
        [Route("Staff/OrderManagement/Edit/{id}")]
        public async Task<IActionResult> Edit(int id)
        {
            var order = await _context.HoaDons
                .Include(h => h.KhachHang)
                .Include(h => h.ChiTietHoaDons).ThenInclude(ct => ct.VeKhachHang).ThenInclude(vkh => vkh.Ve)
                .FirstOrDefaultAsync(h => h.MaHoaDon == id);

            if (order == null) return NotFound("Không tìm thấy đơn hàng.");
            return View("~/Views/Staff/Sales/OrderManagement/Edit.cshtml", order);
        }

        /// <summary>
        /// Trả về View giao diện chỉnh sửa đơn hàng
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Route("Staff/OrderManagement/Edit/{id}")]
        public async Task<IActionResult> Edit(
            int id,
            [FromForm] string Ho,
            [FromForm] string Ten,
            [FromForm] string SDT,
            [FromForm] string Email,
            [FromForm] string newStatus) // Bắt buộc phải có [FromForm] để nhận dữ liệu từ JS FormData
        {
            // 1. Lấy hóa đơn kèm thông tin khách hàng và chi tiết vé để xử lý kho nếu cần
            var order = await _context.HoaDons
                .Include(h => h.KhachHang)
                .Include(h => h.ChiTietHoaDons)
                    .ThenInclude(ct => ct.VeKhachHang)
                        .ThenInclude(vkh => vkh.Ve)
                .FirstOrDefaultAsync(h => h.MaHoaDon == id);

            if (order == null)
                return Json(new { success = false, message = "Không tìm thấy đơn hàng trên hệ thống!" });

            // Lưu lại trạng thái cũ để so sánh logic nghiệp vụ
            string oldStatus = order.TrangThai;

            try
            {
                // 2. Cập nhật thông tin khách hàng (Null-safety)
                if (order.KhachHang != null)
                {
                    // Lấy dữ liệu mới từ Form truyền lên
                    order.KhachHang.Ho = Ho?.Trim();
                    order.KhachHang.Ten = Ten?.Trim();
                    order.KhachHang.SDT = SDT?.Trim();
                    order.KhachHang.Email = Email?.Trim();

                    // Yêu cầu EF Core đánh dấu bảng Khách Hàng đã bị chỉnh sửa
                    _context.Entry(order.KhachHang).State = EntityState.Modified;
                }

                // 3. Xử lý Logic nghiệp vụ khi thay đổi Trạng Thái
                if (oldStatus != newStatus)
                {
                    // TRƯỜNG HỢP: Khôi phục đơn hàng từ "Đã hủy" sang trạng thái hoạt động
                    if (oldStatus == "Đã hủy" && newStatus != "Đã hủy")
                    {
                        foreach (var detail in order.ChiTietHoaDons)
                        {
                            var ve = detail.VeKhachHang?.Ve;
                            if (ve != null)
                            {
                                // Kiểm tra xem ghế này có bị ai khác đặt mất trong lúc đơn này bị hủy không
                                if (ve.TrangThai != 0) // Giả sử 0 là 'Còn trống'
                                {
                                    return Json(new { success = false, message = $"Ghế {ve.SoGhe} đã được người khác đặt, không thể khôi phục trạng thái!" });
                                }
                                ve.TrangThai = AirlineTicketManagementSystem.Enums.TrangThaiVe.Sold; // Đặt lại thành 'Đã bán'
                            }
                        }
                    }

                    // TRƯỜNG HỢP: Chuyển sang "Đã hủy" (Nếu người dùng đổi thủ công trong màn hình Edit)
                    if (newStatus == "Đã hủy")
                    {
                        foreach (var detail in order.ChiTietHoaDons)
                        {
                            if (detail.VeKhachHang?.Ve != null)
                            {
                                detail.VeKhachHang.Ve.TrangThai = 0; // Trả ghế về kho
                            }
                        }
                    }

                    order.TrangThai = newStatus;
                }

                // 4. Lưu thay đổi
                await _context.SaveChangesAsync();

                return Json(new
                {
                    success = true,
                    message = "Cập nhật thông tin khách hàng và trạng thái đơn hàng thành công!"
                });
            }
            catch (DbUpdateException)
            {
                return Json(new { success = false, message = "Lỗi xung đột dữ liệu Database. Vui lòng kiểm tra lại!" });
            }
            catch (Exception ex)
            {
                // Log ex ở đây
                return Json(new { success = false, message = "Đã xảy ra lỗi: " + ex.Message });
            }
        }
        #endregion

        #region 1.5 HỦY ĐƠN HÀNG (CANCEL)
        /// <summary>
        /// API Hủy đơn hàng (Quick Action)
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelOrder(int id)
        {
            var order = await _context.HoaDons
                .Include(h => h.ChiTietHoaDons)
                .ThenInclude(ct => ct.VeKhachHang)
                .ThenInclude(vkh => vkh.Ve)
                .FirstOrDefaultAsync(h => h.MaHoaDon == id);

            if (order == null)
            {
                return Json(new { success = false, message = "Không tìm thấy đơn hàng!" });
            }

            if (order.TrangThai == "Đã hủy")
            {
                return Json(new { success = false, message = "Đơn hàng này đã được hủy trước đó!" });
            }

            try
            {
                // 1. Cập nhật trạng thái Hóa đơn
                order.TrangThai = "Đã hủy";

                // 2. Trả lại ghế trong kho (Cập nhật trạng thái vé về Trống - Available)
                foreach (var detail in order.ChiTietHoaDons)
                {
                    if (detail.VeKhachHang?.Ve != null)
                    {
                        detail.VeKhachHang.Ve.TrangThai = 0; // 0 = Còn trống
                    }
                }

                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Hủy đơn hàng thành công!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Đã xảy ra lỗi khi hủy đơn hàng: " + ex.Message });
            }
        }
        #endregion

        #region 2. XÓA ĐƠN HÀNG (DELETE)

        /// <summary>
        /// Xóa hoàn toàn đơn hàng khỏi Database (Hard Delete)
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteOrder(int id)
        {
            var order = await _context.HoaDons
                .Include(h => h.ChiTietHoaDons)
                .FirstOrDefaultAsync(h => h.MaHoaDon == id);

            if (order == null)
            {
                return Json(new { success = false, message = "Không tìm thấy đơn hàng!" });
            }

            try
            {
                _context.ChiTietHoaDons.RemoveRange(order.ChiTietHoaDons);
                _context.HoaDons.Remove(order);
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Xóa đơn hàng thành công!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi không thể xóa (Có thể do ràng buộc dữ liệu): " + ex.Message });
            }
        }
        #endregion

        #region 3. IN VÉ (PRINT TICKET)

        /// <summary>
        /// Trả về trang HTML in vé
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> PrintTicket(int id)
        {
            var order = await _context.HoaDons
                .Include(h => h.KhachHang)
                .Include(h => h.ChiTietHoaDons).ThenInclude(ct => ct.VeKhachHang).ThenInclude(vkh => vkh.Ve).ThenInclude(v => v.KhoVe).ThenInclude(kv => kv.ChuyenBay).ThenInclude(cb => cb.HangHangKhong)
                .Include(h => h.ChiTietHoaDons).ThenInclude(ct => ct.VeKhachHang).ThenInclude(vkh => vkh.Ve).ThenInclude(v => v.KhoVe).ThenInclude(kv => kv.ChuyenBay).ThenInclude(cb => cb.SanBayDi)
                .Include(h => h.ChiTietHoaDons).ThenInclude(ct => ct.VeKhachHang).ThenInclude(vkh => vkh.Ve).ThenInclude(v => v.KhoVe).ThenInclude(kv => kv.ChuyenBay).ThenInclude(cb => cb.SanBayDen)
                .AsNoTracking()
                .FirstOrDefaultAsync(h => h.MaHoaDon == id);

            if (order == null || (order.TrangThai != "Đã thanh toán" && order.TrangThai != "Hoàn tất"))
            {
                return Content("Chỉ được in vé khi đơn hàng đã thanh toán thành công!");
            }

            return View("~/Views/Staff/Sales/OrderManagement/PrintTicket.cshtml", order);
        }
        #endregion

        #region 4. XUẤT EXCEL (EXPORT TẤT CẢ ĐƠN HÀNG)

        /// <summary>
        /// Xuất danh sách đơn hàng ra file Excel
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> ExportExcel([FromQuery] OrderSearchRequest request)
        {
            var query = _context.HoaDons
                .Include(h => h.KhachHang)
                .Include(h => h.ChiTietHoaDons).ThenInclude(ct => ct.VeKhachHang).ThenInclude(vkh => vkh.Ve).ThenInclude(v => v.KhoVe).ThenInclude(kv => kv.ChuyenBay).ThenInclude(cb => cb.HangHangKhong)
                .Include(h => h.ChiTietHoaDons).ThenInclude(ct => ct.VeKhachHang).ThenInclude(vkh => vkh.Ve).ThenInclude(v => v.KhoVe).ThenInclude(kv => kv.ChuyenBay).ThenInclude(cb => cb.SanBayDi)
                .Include(h => h.ChiTietHoaDons).ThenInclude(ct => ct.VeKhachHang).ThenInclude(vkh => vkh.Ve).ThenInclude(v => v.KhoVe).ThenInclude(kv => kv.ChuyenBay).ThenInclude(cb => cb.SanBayDen)
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(request.Keyword))
            {
                var kw = request.Keyword.ToLower().Trim();
                bool isNum = int.TryParse(kw.Replace("ord", ""), out int sid);
                query = query.Where(h => (isNum && h.MaHoaDon == sid) || h.KhachHang.SDT.Contains(kw));
            }
            if (!string.IsNullOrWhiteSpace(request.Status)) query = query.Where(h => h.TrangThai == request.Status);
            if (request.FromDate.HasValue) query = query.Where(h => h.NgayLapHoaDon >= request.FromDate.Value.Date);
            if (request.ToDate.HasValue) query = query.Where(h => h.NgayLapHoaDon < request.ToDate.Value.Date.AddDays(1));

            var exportData = await query.OrderByDescending(h => h.NgayLapHoaDon).ToListAsync();

            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("DanhSachDonHang");
                var currentRow = 1;

                worksheet.Cell(currentRow, 1).Value = "Mã Đơn";
                worksheet.Cell(currentRow, 2).Value = "Ngày Lập";
                worksheet.Cell(currentRow, 3).Value = "Tên Khách Hàng";
                worksheet.Cell(currentRow, 4).Value = "SĐT";
                worksheet.Cell(currentRow, 5).Value = "Hành Trình";
                worksheet.Cell(currentRow, 6).Value = "Hãng Bay";
                worksheet.Cell(currentRow, 7).Value = "Tổng Tiền";
                worksheet.Cell(currentRow, 8).Value = "Trạng Thái";

                worksheet.Range("A1:H1").Style.Font.Bold = true;
                worksheet.Range("A1:H1").Style.Fill.BackgroundColor = XLColor.LightGray;

                foreach (var order in exportData)
                {
                    currentRow++;
                    var firstTicket = order.ChiTietHoaDons.FirstOrDefault()?.VeKhachHang?.Ve?.KhoVe?.ChuyenBay;

                    worksheet.Cell(currentRow, 1).Value = $"ORD{order.MaHoaDon:D6}";
                    worksheet.Cell(currentRow, 2).Value = order.NgayLapHoaDon.ToString("dd/MM/yyyy HH:mm");
                    worksheet.Cell(currentRow, 3).Value = order.KhachHang != null ? $"{order.KhachHang.Ho} {order.KhachHang.Ten}" : "Khách vãng lai";
                    worksheet.Cell(currentRow, 4).Value = order.KhachHang?.SDT;
                    worksheet.Cell(currentRow, 5).Value = firstTicket != null ? $"{firstTicket.SanBayDi.MaIATA} - {firstTicket.SanBayDen.MaIATA}" : "N/A";
                    worksheet.Cell(currentRow, 6).Value = firstTicket != null ? firstTicket.HangHangKhong.Ten : "N/A";
                    worksheet.Cell(currentRow, 7).Value = order.ThanhTien;
                    worksheet.Cell(currentRow, 8).Value = order.TrangThai;
                }

                worksheet.Columns().AdjustToContents();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    var content = stream.ToArray();
                    string fileName = $"DanhSachDonHang_{DateTime.Now:yyyyMMddHHmmss}.xlsx";
                    return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
                }
            }
        }
        #endregion
    }
}