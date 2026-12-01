using Microsoft.EntityFrameworkCore;
using QLBA.web.Data;

namespace QLBA.web.Services;

public sealed class InventoryExpenseService
{
    private readonly ApplicationDbContext _context;
    private readonly InventoryCostService _costService;

    public InventoryExpenseService(
        ApplicationDbContext context,
        InventoryCostService costService)
    {
        _context = context;
        _costService = costService;
    }

    public async Task<InventoryCostResult> GetMonthlyAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default)
    {
        if (month is < 1 or > 12)
        {
            throw new ArgumentOutOfRangeException(nameof(month));
        }

        var firstDate = new DateOnly(year, month, 1);
        var nextMonth = firstDate.AddMonths(1);
        var issueValue = await _context.ChiTietXuatKhos
            .AsNoTracking()
            .Where(x =>
                x.PhieuXuatKho != null
                && x.PhieuXuatKho.TrangThai == Models.TrangThaiChungTu.DaKhoa
                && x.PhieuXuatKho.NgayXuat >= firstDate
                && x.PhieuXuatKho.NgayXuat < nextMonth)
            .SumAsync(
                x => (decimal?)(x.SoLuong * x.DonGiaVon),
                cancellationToken) ?? 0m;
        var config = await _context.CauHinhChiPhiBeps
            .AsNoTracking()
            .FirstOrDefaultAsync(cancellationToken)
            ?? new Models.CauHinhChiPhiBep();

        return _costService.Calculate(issueValue, config);
    }
}
