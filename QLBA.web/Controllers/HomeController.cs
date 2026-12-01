using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLBA.web.Data;
using QLBA.web.Models;
using QLBA.web.Services;
using System.Diagnostics;

namespace QLBA.web.Controllers
{
    [Authorize(Policy = AppPermissions.DashboardView)]
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly DashboardReportService _dashboardReportService;
        private readonly TimeProvider _timeProvider;

        public HomeController(
            ApplicationDbContext context,
            DashboardReportService dashboardReportService,
            TimeProvider timeProvider)
        {
            _context = context;
            _dashboardReportService = dashboardReportService;
            _timeProvider = timeProvider;
        }

        public async Task<IActionResult> Index()
        {
            var today = DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);
            var donViId = User.CanViewAllData() ? null : User.GetDonViId();
            var model = new DashboardViewModel
            {
                UserCount = await _context.Users.CountAsync(),
                ActiveUserCount = await _context.Users.CountAsync(x => x.IsActive),
                UnitCount = await _context.DonVis.CountAsync(x => x.IsActive),
                RoleCount = await _context.Roles.CountAsync(),
                PersonnelCount = await _context.QuanNhans.CountAsync(x => x.IsActive),
                PayerCount = await _context.QuanNhans.CountAsync(x => x.IsActive && x.DangDongTien),
                AttendanceMonthCount = await _context.KyChamComs.CountAsync(),
                SevenDayTrend = await _dashboardReportService.GetSevenDayTrendAsync(
                    today,
                    donViId)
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
