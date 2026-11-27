using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLBA.web.Data;
using QLBA.web.Models;
using System.Diagnostics;

namespace QLBA.web.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var model = new DashboardViewModel
            {
                UserCount = await _context.Users.CountAsync(),
                ActiveUserCount = await _context.Users.CountAsync(x => x.IsActive),
                UnitCount = await _context.DonVis.CountAsync(x => x.IsActive),
                RoleCount = await _context.Roles.CountAsync(),
                PersonnelCount = await _context.QuanNhans.CountAsync(x => x.IsActive),
                PayerCount = await _context.QuanNhans.CountAsync(x => x.IsActive && x.DangDongTien),
                AttendanceMonthCount = await _context.KyChamComs.CountAsync()
            };

            return View(model);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [AllowAnonymous]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
