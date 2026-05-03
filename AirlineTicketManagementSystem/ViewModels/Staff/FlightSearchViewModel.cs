using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace AirlineTicketManagementSystem.ViewModels.Staff
{
    public class FlightSearchViewModel
    {
        public SearchRequestVM Request { get; set; } = new SearchRequestVM();
        public SearchFilterVM Filters { get; set; } = new SearchFilterVM();
        public List<FlightResultItemVM> Results { get; set; } = new List<FlightResultItemVM>();

        // Dữ liệu dùng để đổ vào các Dropdown trên View
        public List<SelectListItem> ListSanBay { get; set; } = new List<SelectListItem>();
        public List<SelectListItem> ListHangDichVu { get; set; } = new List<SelectListItem>();
        public List<SelectListItem> ListHangHangKhong { get; set; } = new List<SelectListItem>();

        public SortOption SortBy { get; set; } = SortOption.PriceAsc;
    }

    #region --- 1. SEARCH REQUEST ---
    public class SearchRequestVM
    {
        [Required(ErrorMessage = "Vui lòng chọn Điểm đi")]
        public int MaSanBayDi { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn Điểm đến")]
        public int MaSanBayDen { get; set; }

        public bool IsRoundTrip { get; set; } = false;

        [Required]
        [DataType(DataType.Date)]
        public DateTime NgayDi { get; set; } = DateTime.Today;

        [DataType(DataType.Date)]
        public DateTime? NgayVe { get; set; }

        // 🔥 Chỉ có 1 loại Hành khách duy nhất
        [Range(1, 9, ErrorMessage = "Số lượng hành khách tối thiểu là 1")]
        public int TongSoHanhKhach { get; set; } = 1;

        public int MaHangDichVu { get; set; } // 0 là Tất cả các hạng
    }
    #endregion

    #region --- 2. FILTER SIDEBAR ---
    public class SearchFilterVM
    {
        public List<int> SelectedAirlines { get; set; } = new List<int>();

        // Khung giờ cất cánh (Sáng, Chiều, Tối...)
        public TimeSpan? DepTimeMin { get; set; }
        public TimeSpan? DepTimeMax { get; set; }

        // Khoảng giá
        public decimal? PriceMin { get; set; }
        public decimal? PriceMax { get; set; }
    }
    #endregion

    #region --- 3. RESULT ITEM ---
    public class FlightResultItemVM
    {
        public int MaChuyenBay { get; set; }
        public int MaKhoVe { get; set; }

        public string TenHangHangKhong { get; set; }
        public string TenChuyenBay { get; set; }

        public TimeSpan GioCatCanh { get; set; }
        public TimeSpan GioHaCanh { get; set; }

        public string IataDi { get; set; }
        public string IataDen { get; set; }

        public string ThoiGianBayText { get; set; }
        public int DurationMinutes { get; set; }

        public decimal GiaVe { get; set; } // Lấy từ TienThue trong bảng Ve
        public int SoVeConLai { get; set; }
    }
    #endregion

    #region --- 4. ENUMS SẮP XẾP ---
    public enum SortOption
    {
        PriceAsc = 1,     // Giá thấp nhất (tăng dần)
        TimeDepAsc = 2,   // Cất cánh sớm nhất
        TimeDepDesc = 3,  // Cất cánh muộn nhất
        DurationAsc = 4   // Bay nhanh nhất
    }
    #endregion
}