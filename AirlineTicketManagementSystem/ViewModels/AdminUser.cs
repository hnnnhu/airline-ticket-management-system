using System;
using System.Collections.Generic;
using AirlineTicketManagementSystem.Models;

namespace AirlineTicketManagementSystem.ViewModels
{
    public class UserItemVM
    {
        public int MaTK { get; set; }

        public string Username { get; set; }
        public string Email { get; set; }

        public int MaVaiTro { get; set; }
        public string VaiTro { get; set; }

        public bool TrangThai { get; set; }
        public string TrangThaiText => TrangThai ? "Hoạt động" : "Bị khóa";

        public DateTime NgayTao { get; set; }
    }

    public class AdminUser
    {
        public List<UserItemVM> Users { get; set; } = new();

        public string Search { get; set; }
        public int? RoleFilter { get; set; }
        public bool? StatusFilter { get; set; }

        public int CurrentPage { get; set; }
        public int TotalPages { get; set; }

        // 🔥 DÙNG TRỰC TIẾP ENTITY VaiTro
        public List<VaiTro> Roles { get; set; } = new();
    }
}