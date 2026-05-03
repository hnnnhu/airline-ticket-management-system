using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AirlineTicketManagementSystem.Data;
using AirlineTicketManagementSystem.Models;
using AirlineTicketManagementSystem.ViewModels.HR;

namespace AirlineTicketManagementSystem.Controllers.Manager.HR
{

    [Area("Manager")]
    [Route("hr/auditLog")] // Đổi lộ trình cho rõ ràng
    public class AuditLogController : Controller
    {
        private readonly AppDbContext _context;

        public AuditLogController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet("")]
        public async Task<IActionResult> Index()
        {

            return View("~/Views/Manager/HR/AuditLog/Index.cshtml");
        }

    }
}