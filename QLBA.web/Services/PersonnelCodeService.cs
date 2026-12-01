using Microsoft.EntityFrameworkCore;
using QLBA.web.Data;

namespace QLBA.web.Services;

public sealed class PersonnelCodeService
{
    private readonly ApplicationDbContext _context;

    public PersonnelCodeService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<string> GenerateAsync(
        int donViId,
        CancellationToken cancellationToken = default)
    {
        var unit = await _context.DonVis
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == donViId, cancellationToken)
            ?? throw new InvalidOperationException("Không tìm thấy đơn vị.");
        var prefix = unit.CapDonVi.Contains("Tiểu đoàn", StringComparison.OrdinalIgnoreCase)
            ? "TĐ"
            : NormalizePrefix(unit.MaDonVi);
        var codes = await _context.QuanNhans
            .AsNoTracking()
            .Where(x => x.MaQuanNhan.StartsWith(prefix + "-"))
            .Select(x => x.MaQuanNhan)
            .ToListAsync(cancellationToken);
        var maxSequence = codes
            .Select(code => int.TryParse(code[(code.LastIndexOf('-') + 1)..], out var number)
                ? number
                : 0)
            .DefaultIfEmpty(0)
            .Max();

        return $"{prefix}-{maxSequence + 1:000}";
    }

    private static string NormalizePrefix(string value)
    {
        var normalized = new string(value
            .Where(char.IsLetterOrDigit)
            .ToArray())
            .ToUpperInvariant();
        return string.IsNullOrWhiteSpace(normalized) ? "QN" : normalized;
    }
}
