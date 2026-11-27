using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLBA.web.Data;
using QLBA.web.Models;

namespace QLBA.web.Controllers;

[Authorize(Policy = AppPolicies.CanManageData)]
public class SystemController : Controller
{
    private readonly ApplicationDbContext _context;

    public SystemController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var model = new SystemInfoViewModel
        {
            UserCount = await _context.Users.CountAsync(),
            Units = await _context.DonVis
                .AsNoTracking()
                .OrderBy(x => x.ThuTu)
                .ToListAsync(),
            Roles = await _context.Roles
                .AsNoTracking()
                .OrderBy(x => x.Name)
                .Select(x => x.Name ?? string.Empty)
                .ToListAsync()
        };

        return View(model);
    }
}
