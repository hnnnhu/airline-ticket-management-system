using System;
using System.Collections.Generic;

namespace AirlineTicketManagementSystem.ViewModels.Sales
{
    /// <summary>
    /// File chứa toàn bộ cấu trúc dữ liệu cho Module Quản lý đơn hàng (Order Management).
    /// Thiết kế theo chuẩn Enterprise: Tách biệt List (nhẹ) và Detail (đủ), hỗ trợ State Machine.
    /// </summary>
        #region 1. Phân trang (Pagination & Infinite Scroll)

        /// <summary>
        /// Wrapper chuẩn dùng để bọc dữ liệu trả về cho Grid danh sách đơn hàng
        /// Hỗ trợ cả Pagination truyền thống và Infinite Scroll.
        /// </summary>
        public class PagedResult<T>
        {
            public List<T> Items { get; set; } = new List<T>();
            public int TotalRecords { get; set; }
            public int PageIndex { get; set; }
            public int PageSize { get; set; }

            public int TotalPages => (int)Math.Ceiling(TotalRecords / (double)PageSize);
            public bool HasNextPage => PageIndex < TotalPages;
            public bool HasPreviousPage => PageIndex > 1;
        }

        #endregion

        #region 2. Request ViewModels (Search, Filter & Sort)

        /// <summary>
        /// Dùng để binding dữ liệu từ form Search/Filter đẩy lên Backend
        /// </summary>
        public class OrderSearchRequest
        {
            // 1. Search
            public string Keyword { get; set; } // Tìm kiếm theo: Mã đơn, Tên KH, Số điện thoại, PNR...

            // 2. Filter
            public string Status { get; set; } // Lọc trạng thái: Đã thanh toán, Chờ thanh toán, Đã hủy...
            public string AirlineCode { get; set; } // Lọc theo hãng bay
            public DateTime? FromDate { get; set; } // Ngày bay từ
            public DateTime? ToDate { get; set; }   // Ngày bay đến

            // 3. Sort Dropdown
            // Các giá trị mặc định có thể là: "Newest", "PriceDesc", "PriceAsc", "Status"
            public string SortBy { get; set; } = "Newest";

            // 4. Pagination
            public int PageIndex { get; set; } = 1;
            // Đặt PageSize mặc định là 12 để chia hết cho cả 3 và 4 (Desktop 3-4 cards/row),
            // chia hết cho 2 (Tablet 2 cards/row) và 1 (Mobile).
            public int PageSize { get; set; } = 12;
        }

        #endregion

        #region 3. Grid Item ViewModel (1 Card Đơn Hàng)

        /// <summary>
        /// Model cực kỳ quan trọng, tối ưu cho việc render 1 Card.
        /// Chứa dữ liệu siêu nhẹ để tránh phình payload khi kéo Infinite Scroll.
        /// </summary>
        public class OrderCardViewModel
        {
            // --- VÙNG HEADER ---
            public int OrderId { get; set; }
            public string OrderCode => $"ORD{OrderId:D6}"; // VD: ORD123456
            public string Status { get; set; } // VD: Đã thanh toán, Chờ thanh toán...

            // UI Helpers cho Badge và Highlight viền trái (Variant nâng cao)
            public string StatusColorCode => Status switch
            {
                "Đã thanh toán" => "Green",  // Paid -> Green badge & Left border
                "Chờ thanh toán" => "Yellow", // Pending -> Yellow
                "Đã hủy" => "Red",           // Cancel -> Red
                "Hoàn tất" => "Blue",        // Done -> Blue
                _ => "Gray"
            };

            // Quyền thao tác (Quick Actions / Dropdown)
            public bool CanEdit { get; set; }
            public bool CanCancel { get; set; }

            // --- VÙNG BODY ---
            // Hành trình (Route)
            public string DepartureIATA { get; set; } // VD: SGN
            public string ArrivalIATA { get; set; }   // VD: HAN
            public string Route => $"{DepartureIATA} → {ArrivalIATA}";
            public string AirlineName { get; set; }   // VD: Vietnam Airlines
            public string AirlineLogoUrl { get; set; } // Logo nhỏ 16x16

            // Khách hàng
            public string CustomerName { get; set; }  // VD: Nguyễn Văn A
            public string CustomerEmail { get; set; } // Hiển thị phụ đề nhỏ
            public string CustomerAvatarUrl { get; set; } // Avatar 28-32px

            // Thời gian
            public DateTime FlightDate { get; set; }
            public string FlightDateFormatted => FlightDate.ToString("dd/MM/yyyy");

            // --- VÙNG FOOTER ---
            public decimal TotalAmount { get; set; }
            public string TotalAmountFormatted => TotalAmount.ToString("#,##0") + "₫";

            // Tag bổ sung (Variant nâng cao)
            // VD: ["Khứ hồi", "Có hành lý"]
            public List<string> Tags { get; set; } = new List<string>();
        }

        #endregion

        #region 4. Detail ViewModel (Mở Drawer Chi tiết)

        /// <summary>
        /// Được gọi API riêng biệt bằng OrderId khi user click vào toàn bộ Card.
        /// Render dữ liệu ra Drawer / Modal mà không cần chuyển trang.
        /// </summary>
        public class OrderDetailViewModel
        {
            // Header
            public int OrderId { get; set; }
            public string OrderCode => $"ORD{OrderId:D6}";
            public DateTime CreatedDate { get; set; }
            public string Status { get; set; }
            public string StatusColorCode { get; set; } // Map màu giống Card

            // Khách hàng đặt vé (Người thanh toán)
            public OrderCustomerViewModel Buyer { get; set; }

            // Thông tin thanh toán (Tóm tắt)
            public decimal OriginalPrice { get; set; }
            public decimal DiscountAmount { get; set; }
            public decimal FinalPrice { get; set; }

            // Danh sách chi tiết vé (1 Đơn có thể mua cho nhiều người)
            public List<OrderTicketViewModel> Tickets { get; set; } = new List<OrderTicketViewModel>();
        }

        /// <summary>
        /// Thông tin khách hàng đặt đơn
        /// </summary>
        public class OrderCustomerViewModel
        {
            public int CustomerId { get; set; }
            public string FullName { get; set; }
            public string Phone { get; set; }
            public string Email { get; set; }
            public string IdentityNumber { get; set; } // CCCD / Passport
        }

        /// <summary>
        /// Chi tiết hành trình & ghế ngồi của từng vé trong đơn
        /// </summary>
        public class OrderTicketViewModel
        {
            public int TicketId { get; set; }
            public string PassengerName { get; set; } // Có thể khác người đặt

            // Chuyến bay
            public string Route { get; set; } // SGN → HAN
            public string AirlineName { get; set; }
            public string FlightNumber { get; set; } // VD: VN-A100
            public DateTime FlightDate { get; set; }
            public TimeSpan DepartureTime { get; set; }
            public TimeSpan ArrivalTime { get; set; }

            // Dịch vụ
            public string SeatClass { get; set; } // Phổ thông, Thương gia...
            public string SeatNumber { get; set; }
            public int BaggageAllowance { get; set; } // Tính bằng KG

            // Giá
            public decimal TicketPrice { get; set; }
        }

        #endregion
    }
    