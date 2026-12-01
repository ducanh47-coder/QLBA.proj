using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using QLBA.web.Data;
using QLBA.web.Models;

namespace QLBA.web.Services;

public sealed record StockCountLineRequest(
    int NguyenLieuId,
    decimal SoLuongThucTe);

public sealed record CreateStockCountRequest(
    DateOnly NgayKiemKe,
    string? NguoiKiem,
    string? GhiChu,
    IReadOnlyCollection<StockCountLineRequest> Lines);

public sealed class StockCountService
{
    private readonly ApplicationDbContext _context;

    public StockCountService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<PhieuKiemKe> CreateDraftAsync(
        CreateStockCountRequest request,
        string createdByUserId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateLines(request.Lines);

        var warehouse = await GetWarehouseAsync(cancellationToken);
        var ingredientIds = request.Lines.Select(x => x.NguyenLieuId).ToArray();
        var ingredients = await _context.NguyenLieus
            .Where(x => ingredientIds.Contains(x.Id) && x.IsActive)
            .ToDictionaryAsync(x => x.Id, cancellationToken);

        if (ingredients.Count != ingredientIds.Length)
        {
            throw new InvalidOperationException(
                "Có nguyên liệu không tồn tại hoặc đã ngừng sử dụng.");
        }

        var document = new PhieuKiemKe
        {
            SoPhieu = await BuildDocumentNumberAsync(
                request.NgayKiemKe,
                cancellationToken),
            NgayKiemKe = request.NgayKiemKe,
            KhoId = warehouse.Id,
            NguoiKiem = Normalize(request.NguoiKiem),
            GhiChu = Normalize(request.GhiChu),
            TrangThai = TrangThaiKiemKe.Nhap,
            CreatedByUserId = createdByUserId,
            CreatedAt = DateTime.UtcNow
        };

        foreach (var line in request.Lines)
        {
            var ingredient = ingredients[line.NguyenLieuId];
            document.ChiTiets.Add(new ChiTietKiemKe
            {
                NguyenLieuId = ingredient.Id,
                NguyenLieu = ingredient,
                SoLuongSoSach = ingredient.SoLuongTon,
                SoLuongThucTe = line.SoLuongThucTe,
                GiaBinhQuanSnapshot = ingredient.GiaBinhQuan
            });
        }

        _context.PhieuKiemKes.Add(document);
        await _context.SaveChangesAsync(cancellationToken);
        return document;
    }

    public async Task UpdateDraftAsync(
        int documentId,
        IReadOnlyCollection<StockCountLineRequest> lines,
        string updatedByUserId,
        CancellationToken cancellationToken = default)
    {
        ValidateLines(lines);
        var document = await _context.PhieuKiemKes
            .Include(x => x.ChiTiets)
            .SingleOrDefaultAsync(x => x.Id == documentId, cancellationToken)
            ?? throw new InvalidOperationException("Không tìm thấy phiếu kiểm kê.");

        if (document.TrangThai == TrangThaiKiemKe.DaXacNhan)
        {
            throw new InvalidOperationException("Phiếu kiểm kê đã được xác nhận.");
        }

        var details = document.ChiTiets.ToDictionary(x => x.NguyenLieuId);
        foreach (var line in lines)
        {
            if (!details.TryGetValue(line.NguyenLieuId, out var detail))
            {
                throw new InvalidOperationException(
                    "Dòng kiểm kê không thuộc phiếu hiện tại.");
            }

            detail.SoLuongThucTe = line.SoLuongThucTe;
        }

        document.UpdatedByUserId = updatedByUserId;
        document.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task ConfirmAsync(
        int documentId,
        string confirmedByUserId,
        CancellationToken cancellationToken = default)
    {
        var document = await _context.PhieuKiemKes
            .Include(x => x.ChiTiets)
                .ThenInclude(x => x.NguyenLieu)
            .SingleOrDefaultAsync(x => x.Id == documentId, cancellationToken)
            ?? throw new InvalidOperationException("Không tìm thấy phiếu kiểm kê.");

        if (document.TrangThai == TrangThaiKiemKe.DaXacNhan)
        {
            throw new InvalidOperationException("Phiếu kiểm kê đã được xác nhận.");
        }

        if (document.ChiTiets.Count == 0)
        {
            throw new InvalidOperationException("Phiếu kiểm kê không có nguyên liệu.");
        }

        foreach (var detail in document.ChiTiets)
        {
            if (detail.SoLuongThucTe < 0m)
            {
                throw new InvalidOperationException(
                    "Số lượng thực tế không được âm.");
            }

            if (detail.NguyenLieu is null)
            {
                throw new InvalidOperationException(
                    "Không tìm thấy nguyên liệu của dòng kiểm kê.");
            }
        }

        IDbContextTransaction? transaction = null;
        if (_context.Database.IsRelational())
        {
            transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        }

        try
        {
            foreach (var detail in document.ChiTiets)
            {
                detail.NguyenLieu!.SoLuongTon = detail.SoLuongThucTe;
            }

            document.TrangThai = TrangThaiKiemKe.DaXacNhan;
            document.ConfirmedByUserId = confirmedByUserId;
            document.ConfirmedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);

            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }
        }
        finally
        {
            if (transaction is not null)
            {
                await transaction.DisposeAsync();
            }
        }
    }

    private async Task<Kho> GetWarehouseAsync(CancellationToken cancellationToken)
    {
        var warehouses = await _context.Khos
            .Where(x => x.IsActive)
            .Take(2)
            .ToListAsync(cancellationToken);

        if (warehouses.Count == 0)
        {
            throw new InvalidOperationException("Chưa có kho đang hoạt động.");
        }

        if (warehouses.Count > 1)
        {
            throw new InvalidOperationException(
                "Hệ thống chỉ cho phép một kho đang hoạt động.");
        }

        return warehouses[0];
    }

    private async Task<string> BuildDocumentNumberAsync(
        DateOnly date,
        CancellationToken cancellationToken)
    {
        var count = await _context.PhieuKiemKes.CountAsync(
            x => x.NgayKiemKe == date,
            cancellationToken);
        return $"KK-{date:yyyyMMdd}-{count + 1:000}";
    }

    private static void ValidateLines(IReadOnlyCollection<StockCountLineRequest> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);
        if (lines.Count == 0)
        {
            throw new ArgumentException(
                "Phiếu kiểm kê phải có ít nhất một nguyên liệu.");
        }

        if (lines.Any(x => x.SoLuongThucTe < 0m))
        {
            throw new ArgumentException("Số lượng thực tế không được âm.");
        }

        if (lines.GroupBy(x => x.NguyenLieuId).Any(x => x.Count() > 1))
        {
            throw new ArgumentException(
                "Mỗi nguyên liệu chỉ được xuất hiện một lần trong phiếu kiểm kê.");
        }
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
