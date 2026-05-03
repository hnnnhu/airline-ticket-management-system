using System.ComponentModel;

namespace AirlineTicketManagementSystem.Enums
{
    public enum LoaiNghiPhep
    {
        [Description("Nghỉ phép năm")]
        NghiPhepNam = 0,

        [Description("Nghỉ không lương")]
        NghiKhongLuong = 1,

        [Description("Nghỉ ốm")]
        NghiOm = 2,

        [Description("Nghỉ thai sản")]
        ThaiSan = 3
    }

    public enum TrangThaiDonNghiPhep
    {
        [Description("Chờ duyệt")]
        ChoDuyet = 0,

        [Description("Đã duyệt")]
        DaDuyet = 1,

        [Description("Từ chối")]
        TuChoi = 2,

        [Description("Yêu cầu chỉnh sửa")]
        YeuCauChinhSua = 3
    }
}