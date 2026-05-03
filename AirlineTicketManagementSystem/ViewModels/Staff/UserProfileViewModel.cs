using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace AirlineTicketManagementSystem.ViewModels.Staff
{
    public class UserProfileViewModel
    {
        public PermissionConfig Permissions { get; set; } = new PermissionConfig();
        public ProfileHeaderViewModel Header { get; set; } = new ProfileHeaderViewModel();
        public LeftPanelViewModel LeftPanel { get; set; } = new LeftPanelViewModel();
        public OverviewTabViewModel OverviewTab { get; set; } = new OverviewTabViewModel();
        public PersonalInfoFormViewModel PersonalInfoTab { get; set; } = new PersonalInfoFormViewModel();
        public WorkInfoTabViewModel WorkInfoTab { get; set; } = new WorkInfoTabViewModel();
        public AttendanceTabViewModel AttendanceTab { get; set; } = new AttendanceTabViewModel();
        public DocumentTabViewModel DocumentTab { get; set; } = new DocumentTabViewModel();
        public ActivityLogTabViewModel ActivityLogTab { get; set; } = new ActivityLogTabViewModel();

        public ChangePasswordViewModel ChangePasswordTab { get; set; } = new ChangePasswordViewModel();
        public List<JobHistoryViewModel> JobHistories { get; set; } = new List<JobHistoryViewModel>();
    }

    #region 1. Permission
    public class PermissionConfig
    {
        public bool CanEditPersonalInfo { get; set; }
        public bool CanViewSalary { get; set; }
        public bool CanDeactivateAccount { get; set; }
        public bool IsCurrentUser { get; set; }
    }
    #endregion

    #region 2. Layout Tổng Thể
    public class ProfileHeaderViewModel
    {
        public string AvatarUrl { get; set; } = "/images/default-avatar.png";
        public string FullName { get; set; }
        public string JobTitle { get; set; }
        // Đã xóa Department
        public string DirectManagerName { get; set; }
        public int StatusCode { get; set; }
        public string StatusName => StatusCode == 0 ? "Đang làm" : StatusCode == 1 ? "Nghỉ việc" : "Tạm nghỉ";
        public string StatusColorClass => StatusCode == 0 ? "badge-success" : StatusCode == 1 ? "badge-danger" : "badge-warning";
    }

    public class LeftPanelViewModel
    {
        public string EmployeeCode { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string Gender { get; set; }
        public DateTime? JoinDate { get; set; }
        public string ContractType { get; set; }
        public string DirectManagerName { get; set; }
        public string WorkShift { get; set; }
        public int WorkingDaysThisMonth { get; set; }
        public double OTHoursThisMonth { get; set; }
        public decimal RemainingLeaveDays { get; set; }
    }
    #endregion

    #region 3. Chi tiết từng Tab
    public class OverviewTabViewModel
    {
        public TimeSpan? TodayCheckIn { get; set; }
        public TimeSpan? TodayCheckOut { get; set; }
        public string TodayAttendanceStatus { get; set; }
        public List<AlertViewModel> Alerts { get; set; } = new List<AlertViewModel>();
        public List<TimelineItemViewModel> RecentTimelines { get; set; } = new List<TimelineItemViewModel>();
    }

    public class AlertViewModel
    {
        public string Message { get; set; }
        public string Type { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class TimelineItemViewModel
    {
        public DateTime Time { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string Icon { get; set; }
    }

    public class PersonalInfoFormViewModel
    {
        [Required]
        public int MaNV { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập Họ")]
        [StringLength(50)]
        public string Ho { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập Tên")]
        [StringLength(50)]
        public string Ten { get; set; }

        [DataType(DataType.Date)]
        public DateTime? NgaySinh { get; set; }

        public string GioiTinh { get; set; }

        [Required(ErrorMessage = "Số CCCD/Passport là bắt buộc")]
        [RegularExpression(@"^[0-9A-Z]{9,12}$", ErrorMessage = "CCCD/Passport không hợp lệ")]
        public string CCCD { get; set; }

        public string DiaChi { get; set; }

        [Required(ErrorMessage = "Email là bắt buộc")]
        [EmailAddress(ErrorMessage = "Email sai định dạng")]
        public string Email { get; set; }

        [Required(ErrorMessage = "Số điện thoại là bắt buộc")]
        [Phone(ErrorMessage = "Số điện thoại sai định dạng")]
        public string SDT { get; set; }
    }

    public class ChangePasswordViewModel
    {
        [Required]
        public int MaNV { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu cũ")]
        [DataType(DataType.Password)]
        public string OldPassword { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu mới")]
        [StringLength(100, ErrorMessage = "Mật khẩu phải từ {2} ký tự trở lên.", MinimumLength = 6)]
        [DataType(DataType.Password)]
        public string NewPassword { get; set; }

        [Required(ErrorMessage = "Vui lòng xác nhận mật khẩu mới")]
        [Compare("NewPassword", ErrorMessage = "Mật khẩu xác nhận không khớp.")]
        [DataType(DataType.Password)]
        public string ConfirmPassword { get; set; }
    }

    public class JobHistoryViewModel
    {
        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public string RoleName { get; set; }
        // Đã xóa Department
        public string Note { get; set; }
    }

    public class WorkInfoTabViewModel
    {
        public string EmployeeCode { get; set; }
        // Đã xóa DepartmentName
        public string RoleName { get; set; }
        public DateTime? JoinDate { get; set; }
        public string ContractType { get; set; }
        public decimal? BaseSalary { get; set; }
        public string WorkStatus { get; set; }
        public string DirectManagerCode { get; set; }
        public string DirectManagerName { get; set; }
    }

    public class AttendanceTabViewModel
    {
        public int SelectedMonth { get; set; } = DateTime.Now.Month;
        public int SelectedYear { get; set; } = DateTime.Now.Year;
        public int TotalPresentDays { get; set; }
        public int TotalLateDays { get; set; }
        public int TotalLeaveDays { get; set; }
        public List<AttendanceRecordViewModel> Records { get; set; } = new List<AttendanceRecordViewModel>();
    }

    public class AttendanceRecordViewModel
    {
        public DateTime Date { get; set; }
        public TimeSpan? CheckIn { get; set; }
        public TimeSpan? CheckOut { get; set; }
        public double OTHours { get; set; }
        public string Status { get; set; }
        public string StatusColor => Status == "Late" ? "text-danger" : Status == "Leave" ? "text-warning" : "text-success";
        public string Note { get; set; }
    }

    public class DocumentTabViewModel
    {
        public List<DocumentItemViewModel> Documents { get; set; } = new List<DocumentItemViewModel>();
    }

    public class DocumentItemViewModel
    {
        public int DocumentId { get; set; }
        public string FileName { get; set; }
        public string DocumentType { get; set; }
        public string FileUrl { get; set; }
        public DateTime UploadDate { get; set; }
        public string FileSize { get; set; }
    }

    public class ActivityLogTabViewModel
    {
        public List<ActivityItemViewModel> Logs { get; set; } = new List<ActivityItemViewModel>();
    }

    public class ActivityItemViewModel
    {
        public DateTime Timestamp { get; set; }
        public string ActionType { get; set; }
        public string ModuleName { get; set; }
        public string Description { get; set; }
    }
    #endregion
}