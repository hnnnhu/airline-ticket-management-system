using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace AirlineTicketManagementSystem.Filters
{
    public class AuthFilter : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext context)
        {
            var route = context.RouteData;

            var controller = route.Values["controller"]?.ToString();

            // Cho phép vào Account (login, register)
            if (controller == "Account")
            {
                return;
            }

            var userId = context.HttpContext.Session.GetInt32("MaTK");

            if (userId == null)
            {
                context.Result = new RedirectToActionResult("DangNhap", "Account", null);
            }
        }
    }
}