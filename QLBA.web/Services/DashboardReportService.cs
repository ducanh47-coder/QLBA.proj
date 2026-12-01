using Microsoft.EntityFrameworkCore;
using QLBA.web.Data;
using QLBA.web.Models;

namespace QLBA.web.Services;

public sealed class DashboardReportService
{
    private readonly ApplicationDbContext _context;

    public DashboardReportService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<DashboardDayViewModel>> GetSevenDayTrendAsync(
        DateOnly endDate,
        int? donViId,
        CancellationToken cancellationToken = default)
    {
        var startDate = endDate.AddDays(-6);
        var query = _context.BaoCaoQuanSos
            .AsNoTracking()
            .Where(x =>
                x.LoaiBaoCao == LoaiBaoCaoQuanSo.ThuongXuyen
                && x.Ngay >= startDate
                && x.Ngay <= endDate);

        if (donViId.HasValue)
        {
            query = query.Where(x => x.DonViId == donViId.Value);
        }

        var rows = await query
            .GroupBy(x => x.Ngay)
            .Select(group => new
            {
                Date = group.Key,
                PersonnelCount = group.Sum(x => x.TongQuanSo),
                Breakfast = group.Sum(x => x.SoSuatSang),
                Lunch = group.Sum(x => x.SoSuatTrua),
                Dinner = group.Sum(x => x.SoSuatChieu)
            })
            .ToListAsync(cancellationToken);
        var byDate = rows.ToDictionary(x => x.Date);
        var result = new List<DashboardDayViewModel>(7);

        for (var offset = 0; offset < 7; offset++)
        {
            var date = startDate.AddDays(offset);
            byDate.TryGetValue(date, out var row);
            var personnel = row?.PersonnelCount ?? 0;
            var previousPersonnel = result.Count == 0
                ? personnel
                : result[^1].PersonnelCount;

            result.Add(new DashboardDayViewModel(
                date,
                personnel,
                row?.Breakfast ?? 0,
                row?.Lunch ?? 0,
                row?.Dinner ?? 0,
                personnel - previousPersonnel));
        }

        return result;
    }
}
