using System.ComponentModel;

namespace AirlineTicketManagementSystem.Enums
{
    // Dựa theo Section X: States & Permissions
    public enum TrangThaiBangLuong
    {
        [Description("Bản nháp (Đang chỉnh sửa)")]
        Draft = 0,

        [Description("Chờ duyệt")]
        PendingApproval = 1,

        [Description("Đã duyệt")]
        Approved = 2,

        [Description("Đã chốt (Khóa)")]
        Locked = 3
    }

    // Dựa theo Section II (Validation)
    public enum MucDoCanhBao
    {
        [Description("Lỗi nghiêm trọng (Không cho chốt)")]
        Error = 0,

        [Description("Cảnh báo (Có thể bỏ qua)")]
        Warning = 1,

        [Description("Thông tin gợi ý")]
        Info = 2
    }
}