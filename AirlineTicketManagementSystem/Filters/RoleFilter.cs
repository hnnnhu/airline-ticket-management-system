using AirlineTicketManagementSystem.Data;
using AirlineTicketManagementSystem.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

namespace AirlineTicketManagementSystem.Filters
{
    public class RoleFilter : ActionFilterAttribute
    {
        private readonly string _requiredRole;

        public RoleFilter(string requiredRole)
        {
            _requiredRole = requiredRole;
        }

        public override async Task OnActionExecutionAsync(
    ActionExecutingContext context,
    ActionExecutionDelegate next)
        {
            var db = context.HttpContext.RequestServices
                .GetRequiredService<AppDbContext>();

            var maTK = context.HttpContext.Session.GetInt32("MaTK");

            if (maTK == null)
            {
                context.Result = new RedirectToActionResult("DangNhap", "Account", null);
                return;
            }

            var user = await db.TaiKhoans
                .AsNoTracking()
                .Where(x => x.MaTK == maTK)
                .Select(x => new
                {
                    x.TrangThai,
                    VaiTro = x.VaiTro.TenVaiTro
                })
                .FirstOrDefaultAsync();

            if (user == null || !user.TrangThai)
            {
                context.HttpContext.Session.Clear();
                context.Result = new RedirectToActionResult("DangNhap", "Account", null);
                return;
            }

            if (user.VaiTro != _requiredRole)
            {
                context.Result = new RedirectToActionResult("AccessDenied", "Account", null);
                return;
            }

            await next();
        }
    }
    
}