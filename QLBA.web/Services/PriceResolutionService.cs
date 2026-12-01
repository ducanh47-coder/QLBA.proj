using Microsoft.EntityFrameworkCore;
using QLBA.web.Data;

namespace QLBA.web.Services;

public sealed class PriceResolutionService
{
    private readonly ApplicationDbContext _context;

    public PriceResolutionService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<decimal> GetPriceAsync(
        int ingredientId,
        DateOnly date,
        CancellationToken cancellationToken = default)
    {
        var price = await _context.GiaHoiDongs
            .AsNoTracking()
            .Where(x =>
                x.NguyenLieuId == ingredientId
                && x.VanBanGia != null
                && x.VanBanGia.IsActive
                && x.VanBanGia.NgayHieuLuc <= date)
            .OrderByDescending(x => x.VanBanGia!.NgayHieuLuc)
            .ThenByDescending(x => x.VanBanGiaId)
            .Select(x => (decimal?)x.DonGia)
            .FirstOrDefaultAsync(cancellationToken);

        return price
            ?? throw new InvalidOperationException(
                $"Nguyên liệu chưa có giá hội đồng có hiệu lực tại ngày {date:dd/MM/yyyy}.");
    }

    public async Task<IReadOnlyDictionary<int, decimal>> GetPricesAsync(
        IEnumerable<int> ingredientIds,
        DateOnly date,
        CancellationToken cancellationToken = default)
    {
        var ids = ingredientIds.Distinct().ToArray();
        if (ids.Length == 0)
        {
            return new Dictionary<int, decimal>();
        }

        var rows = await _context.GiaHoiDongs
            .AsNoTracking()
            .Where(x =>
                ids.Contains(x.NguyenLieuId)
                && x.VanBanGia != null
                && x.VanBanGia.IsActive
                && x.VanBanGia.NgayHieuLuc <= date)
            .Select(x => new
            {
                x.NguyenLieuId,
                x.DonGia,
                x.VanBanGia!.NgayHieuLuc,
                x.VanBanGiaId
            })
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(x => x.NguyenLieuId)
            .ToDictionary(
                group => group.Key,
                group => group
                    .OrderByDescending(x => x.NgayHieuLuc)
                    .ThenByDescending(x => x.VanBanGiaId)
                    .First()
                    .DonGia);
    }
}
