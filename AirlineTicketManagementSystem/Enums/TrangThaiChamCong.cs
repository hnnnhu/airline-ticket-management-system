using System.ComponentModel;

namespace AirlineTicketManagementSystem.Enums
{
    public enum TrangThaiChamCong
    {
        [Description("Trực tuyến (Đúng giờ)")]
        TrucTuyen = 1, // Thay cho "CoMat"

        [Description("Vắng mặt (Không Check-in)")]
        VangMatKhongPhep = 2,

        [Description("Nghỉ có phép (Có lương)")]
        NghiPhepCoLuong = 3,

        [Description("Nghỉ có phép (Không lương)")]
        NghiPhepKhongLuong = 4,

        [Description("Check-in trễ / Check-out sớm")]
        TreoVeSom = 5,

        [Description("Nghỉ Lễ / Tết")]
        NghiLe = 6,

        [Description("OT Ngày thường")]
        OTNgayThuong = 7,

        [Description("OT Ngày nghỉ")]
        OTNgayNghi = 8
    }
}