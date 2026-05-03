using AirlineTicketManagementSystem.Models;
using Microsoft.EntityFrameworkCore.ChangeTracking;

public class AuditEntry
{
    public EntityEntry Entry { get; }

    public string TenBang { get; set; }
    public string NguoiThucHien { get; set; }
    public string HanhDong { get; set; }
    public string KhoaChinh { get; set; }

    public Dictionary<string, object> GiaTriCu { get; set; } = new();
    public Dictionary<string, object> GiaTriMoi { get; set; } = new();

    // 🔥 FIX Ở ĐÂY
    public AuditEntry(EntityEntry entry)
    {
        Entry = entry;
    }

    public NhatKyHeThong ToAudit()
    {
        return new NhatKyHeThong
        {
            TenBang = TenBang,
            HanhDong = HanhDong,
            NguoiThucHien = NguoiThucHien,
            ThoiGian = DateTime.Now,
            KhoaChinh = KhoaChinh,
            GiaTriCu = GiaTriCu.Count > 0 ? System.Text.Json.JsonSerializer.Serialize(GiaTriCu) : null,
            GiaTriMoi = GiaTriMoi.Count > 0 ? System.Text.Json.JsonSerializer.Serialize(GiaTriMoi) : null
        };
    }
}