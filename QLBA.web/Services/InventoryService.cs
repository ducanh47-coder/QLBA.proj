using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using QLBA.web.Data;
using QLBA.web.Models;

namespace QLBA.web.Services;

public sealed record NhapKhoLineRequest(
    int NguyenLieuId,
    decimal SoLuong,
    DateOnly? HanSuDung);

public sealed record NhapKhoRequest(
    DateOnly NgayNhap,
    int NhaCungCapId,
    string? NguoiGiao,
    string? NguoiNhan,
    IReadOnlyCollection<NhapKhoLineRequest> Lines);

public sealed record XuatKhoLineRequest(
    int NguyenLieuId,
    decimal SoLuong);

public sealed record XuatKhoRequest(
    DateOnly NgayXuat,
    string? NguoiNhan,
    string? MucDich,
    IReadOnlyCollection<XuatKhoLineRequest> Lines);

public sealed class InventoryService
{
    private readonly ApplicationDbContext _context;
    private readonly PriceResolutionService _priceService;

    public InventoryService(
        ApplicationDbContext context,
        PriceResolutionService priceService)
    {
        _context = context;
        _priceService = priceService;
    }

    public async Task<PhieuNhapKho> CreateImportAsync(
        NhapKhoRequest request,
        string createdByUserId = "system",
        CancellationToken cancellationToken = default)
    {
        ValidateImport(request);
        var warehouse = await GetWarehouseAsync(cancellationToken);
        var supplierExists = await _context.NhaCungCaps
            .AnyAsync(
                x => x.Id == request.NhaCungCapId && x.IsActive,
                cancellationToken);

        if (!supplierExists)
        {
            throw new InvalidOperationException("Nhà cung cấp không hợp lệ.");
        }

        var groupedLines = request.Lines
            .GroupBy(x => x.NguyenLieuId)
            .Select(group => new NhapKhoLineRequest(
                group.Key,
                group.Sum(x => x.SoLuong),
                group.Min(x => x.HanSuDung)))
            .ToList();
        var ingredientIds = groupedLines.Select(x => x.NguyenLieuId).ToArray();
        var ingredients = await _context.NguyenLieus
            .Where(x => ingredientIds.Contains(x.Id) && x.IsActive)
            .ToDictionaryAsync(x => x.Id, cancellationToken);

        if (ingredients.Count != ingredientIds.Length)
        {
            throw new InvalidOperationException(
                "Có nguyên liệu không tồn tại hoặc đã ngừng sử dụng.");
        }

        var prices = await _priceService.GetPricesAsync(
            ingredientIds,
            request.NgayNhap,
            cancellationToken);
        var missingPriceIds = ingredientIds.Except(prices.Keys).ToArray();
        if (missingPriceIds.Length > 0)
        {
            var codes = ingredients
                .Where(x => missingPriceIds.Contains(x.Key))
                .Select(x => x.Value.MaNguyenLieu);
            throw new InvalidOperationException(
                $"Chưa có giá hội đồng còn hiệu lực cho: {string.Join(", ", codes)}.");
        }

        IDbContextTransaction? transaction = null;
        if (_context.Database.IsRelational())
        {
            transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        }

        try
        {
            var document = new PhieuNhapKho
            {
                SoPhieu = await BuildDocumentNumberAsync("PN", request.NgayNhap, cancellationToken),
                NgayNhap = request.NgayNhap,
                NhaCungCapId = request.NhaCungCapId,
                KhoId = warehouse.Id,
                NguoiGiao = Normalize(request.NguoiGiao),
                NguoiNhan = Normalize(request.NguoiNhan),
                TrangThai = TrangThaiChungTu.DaKhoa,
                LockedAt = DateTime.UtcNow,
                CreatedByUserId = createdByUserId,
                CreatedAt = DateTime.UtcNow
            };

            foreach (var line in groupedLines)
            {
                var ingredient = ingredients[line.NguyenLieuId];
                var unitPrice = prices[line.NguyenLieuId];
                var oldQuantity = ingredient.SoLuongTon;
                var oldValue = oldQuantity * ingredient.GiaBinhQuan;
                var newQuantity = oldQuantity + line.SoLuong;

                ingredient.SoLuongTon = newQuantity;
                ingredient.GiaBinhQuan = newQuantity == 0m
                    ? 0m
                    : (oldValue + line.SoLuong * unitPrice) / newQuantity;

                document.ChiTiets.Add(new ChiTietNhapKho
                {
                    NguyenLieuId = ingredient.Id,
                    SoLuong = line.SoLuong,
                    DonGia = unitPrice,
                    HanSuDung = line.HanSuDung
                });
            }

            _context.PhieuNhapKhos.Add(document);
            await _context.SaveChangesAsync(cancellationToken);

            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }

            return document;
        }
        finally
        {
            if (transaction is not null)
            {
                await transaction.DisposeAsync();
            }
        }
    }

    public async Task<PhieuXuatKho> CreateIssueAsync(
        XuatKhoRequest request,
        string createdByUserId = "system",
        CancellationToken cancellationToken = default)
    {
        ValidateIssue(request);
        var warehouse = await GetWarehouseAsync(cancellationToken);
        var groupedLines = request.Lines
            .GroupBy(x => x.NguyenLieuId)
            .Select(group => new XuatKhoLineRequest(
                group.Key,
                group.Sum(x => x.SoLuong)))
            .ToList();
        var ingredientIds = groupedLines.Select(x => x.NguyenLieuId).ToArray();
        var ingredients = await _context.NguyenLieus
            .Where(x => ingredientIds.Contains(x.Id) && x.IsActive)
            .ToDictionaryAsync(x => x.Id, cancellationToken);

        if (ingredients.Count != ingredientIds.Length)
        {
            throw new InvalidOperationException(
                "Có nguyên liệu không tồn tại hoặc đã ngừng sử dụng.");
        }

        foreach (var line in groupedLines)
        {
            var ingredient = ingredients[line.NguyenLieuId];
            if (line.SoLuong > ingredient.SoLuongTon)
            {
                throw new InvalidOperationException(
                    $"Không đủ tồn kho cho {ingredient.TenNguyenLieu}. "
                    + $"Hiện còn {ingredient.SoLuongTon:N3}.");
            }
        }

        IDbContextTransaction? transaction = null;
        if (_context.Database.IsRelational())
        {
            transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        }

        try
        {
            var document = new PhieuXuatKho
            {
                SoPhieu = await BuildDocumentNumberAsync("PX", request.NgayXuat, cancellationToken),
                NgayXuat = request.NgayXuat,
                KhoId = warehouse.Id,
                NguoiNhan = Normalize(request.NguoiNhan),
                MucDich = Normalize(request.MucDich),
                TrangThai = TrangThaiChungTu.DaKhoa,
                LockedAt = DateTime.UtcNow,
                CreatedByUserId = createdByUserId,
                CreatedAt = DateTime.UtcNow
            };

            foreach (var line in groupedLines)
            {
                var ingredient = ingredients[line.NguyenLieuId];
                ingredient.SoLuongTon -= line.SoLuong;

                document.ChiTiets.Add(new ChiTietXuatKho
                {
                    NguyenLieuId = ingredient.Id,
                    SoLuong = line.SoLuong,
                    DonGiaVon = ingredient.GiaBinhQuan
                });
            }

            _context.PhieuXuatKhos.Add(document);
            await _context.SaveChangesAsync(cancellationToken);

            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }

            return document;
        }
        finally
        {
            if (transaction is not null)
            {
                await transaction.DisposeAsync();
            }
        }
    }

    public async Task<PhieuNhapKho> CreateImportDraftAsync(
        NhapKhoRequest request,
        string createdByUserId = "system",
        CancellationToken cancellationToken = default)
    {
        ValidateImport(request);
        var warehouse = await GetWarehouseAsync(cancellationToken);
        if (!await _context.NhaCungCaps.AnyAsync(
            x => x.Id == request.NhaCungCapId && x.IsActive,
            cancellationToken))
        {
            throw new InvalidOperationException("Nhà cung cấp không hợp lệ.");
        }

        var lines = request.Lines
            .GroupBy(x => x.NguyenLieuId)
            .Select(group => new NhapKhoLineRequest(
                group.Key,
                group.Sum(x => x.SoLuong),
                group.Min(x => x.HanSuDung)))
            .ToList();
        var ingredientIds = lines.Select(x => x.NguyenLieuId).ToArray();
        var ingredients = await _context.NguyenLieus
            .Where(x => ingredientIds.Contains(x.Id) && x.IsActive)
            .ToDictionaryAsync(x => x.Id, cancellationToken);
        if (ingredients.Count != ingredientIds.Length)
        {
            throw new InvalidOperationException(
                "Có nguyên liệu không tồn tại hoặc đã ngừng sử dụng.");
        }

        var prices = await _priceService.GetPricesAsync(
            ingredientIds,
            request.NgayNhap,
            cancellationToken);
        var missing = ingredientIds.Except(prices.Keys).ToArray();
        if (missing.Length > 0)
        {
            var codes = ingredients
                .Where(x => missing.Contains(x.Key))
                .Select(x => x.Value.MaNguyenLieu);
            throw new InvalidOperationException(
                $"Chưa có giá hội đồng còn hiệu lực cho: {string.Join(", ", codes)}.");
        }

        var document = new PhieuNhapKho
        {
            SoPhieu = await BuildDocumentNumberAsync("PN", request.NgayNhap, cancellationToken),
            NgayNhap = request.NgayNhap,
            NhaCungCapId = request.NhaCungCapId,
            KhoId = warehouse.Id,
            NguoiGiao = Normalize(request.NguoiGiao),
            NguoiNhan = Normalize(request.NguoiNhan),
            TrangThai = TrangThaiChungTu.Nhap,
            CreatedByUserId = createdByUserId,
            CreatedAt = DateTime.UtcNow
        };
        foreach (var line in lines)
        {
            document.ChiTiets.Add(new ChiTietNhapKho
            {
                NguyenLieuId = line.NguyenLieuId,
                SoLuong = line.SoLuong,
                DonGia = prices[line.NguyenLieuId],
                HanSuDung = line.HanSuDung
            });
        }

        _context.PhieuNhapKhos.Add(document);
        await _context.SaveChangesAsync(cancellationToken);
        return document;
    }

    public async Task<PhieuNhapKho> ConfirmImportAsync(
        int documentId,
        CancellationToken cancellationToken = default)
    {
        var document = await _context.PhieuNhapKhos
            .Include(x => x.ChiTiets)
            .SingleOrDefaultAsync(x => x.Id == documentId, cancellationToken)
            ?? throw new InvalidOperationException("Không tìm thấy phiếu nhập kho.");
        if (document.TrangThai == TrangThaiChungTu.DaKhoa)
        {
            throw new InvalidOperationException("Phiếu nhập kho đã được xác nhận.");
        }

        foreach (var line in document.ChiTiets)
        {
            var ingredient = await _context.NguyenLieus
                .SingleOrDefaultAsync(x => x.Id == line.NguyenLieuId, cancellationToken)
                ?? throw new InvalidOperationException("Không tìm thấy nguyên liệu.");
            var oldQuantity = ingredient.SoLuongTon;
            var oldValue = oldQuantity * ingredient.GiaBinhQuan;
            var newQuantity = oldQuantity + line.SoLuong;
            ingredient.SoLuongTon = newQuantity;
            ingredient.GiaBinhQuan = newQuantity == 0m
                ? 0m
                : (oldValue + line.SoLuong * line.DonGia) / newQuantity;
        }

        document.TrangThai = TrangThaiChungTu.DaKhoa;
        document.LockedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);
        return document;
    }

    public async Task<PhieuXuatKho> CreateIssueDraftAsync(
        XuatKhoRequest request,
        string createdByUserId = "system",
        CancellationToken cancellationToken = default)
    {
        ValidateIssue(request);
        var warehouse = await GetWarehouseAsync(cancellationToken);
        var lines = request.Lines
            .GroupBy(x => x.NguyenLieuId)
            .Select(group => new XuatKhoLineRequest(group.Key, group.Sum(x => x.SoLuong)))
            .ToList();
        var ingredientIds = lines.Select(x => x.NguyenLieuId).ToArray();
        var ingredients = await _context.NguyenLieus
            .Where(x => ingredientIds.Contains(x.Id) && x.IsActive)
            .ToDictionaryAsync(x => x.Id, cancellationToken);
        if (ingredients.Count != ingredientIds.Length)
        {
            throw new InvalidOperationException(
                "Có nguyên liệu không tồn tại hoặc đã ngừng sử dụng.");
        }

        foreach (var line in lines)
        {
            if (line.SoLuong > ingredients[line.NguyenLieuId].SoLuongTon)
            {
                throw new InvalidOperationException(
                    $"Không đủ tồn kho cho {ingredients[line.NguyenLieuId].TenNguyenLieu}.");
            }
        }

        var document = new PhieuXuatKho
        {
            SoPhieu = await BuildDocumentNumberAsync("PX", request.NgayXuat, cancellationToken),
            NgayXuat = request.NgayXuat,
            KhoId = warehouse.Id,
            NguoiNhan = Normalize(request.NguoiNhan),
            MucDich = Normalize(request.MucDich),
            TrangThai = TrangThaiChungTu.Nhap,
            CreatedByUserId = createdByUserId,
            CreatedAt = DateTime.UtcNow
        };
        foreach (var line in lines)
        {
            var ingredient = ingredients[line.NguyenLieuId];
            document.ChiTiets.Add(new ChiTietXuatKho
            {
                NguyenLieuId = ingredient.Id,
                SoLuong = line.SoLuong,
                DonGiaVon = ingredient.GiaBinhQuan
            });
        }

        _context.PhieuXuatKhos.Add(document);
        await _context.SaveChangesAsync(cancellationToken);
        return document;
    }

    public async Task<PhieuXuatKho> ConfirmIssueAsync(
        int documentId,
        CancellationToken cancellationToken = default)
    {
        var document = await _context.PhieuXuatKhos
            .Include(x => x.ChiTiets)
            .SingleOrDefaultAsync(x => x.Id == documentId, cancellationToken)
            ?? throw new InvalidOperationException("Không tìm thấy phiếu xuất kho.");
        if (document.TrangThai == TrangThaiChungTu.DaKhoa)
        {
            throw new InvalidOperationException("Phiếu xuất kho đã được xác nhận.");
        }

        var ingredientIds = document.ChiTiets.Select(x => x.NguyenLieuId).ToArray();
        var ingredients = await _context.NguyenLieus
            .Where(x => ingredientIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, cancellationToken);

        // Validate the whole document before changing tracked stock quantities.
        foreach (var group in document.ChiTiets.GroupBy(x => x.NguyenLieuId))
        {
            if (!ingredients.TryGetValue(group.Key, out var ingredient))
            {
                throw new InvalidOperationException("Không tìm thấy nguyên liệu.");
            }

            if (group.Sum(x => x.SoLuong) > ingredient.SoLuongTon)
            {
                throw new InvalidOperationException(
                    $"Không đủ tồn kho cho {ingredient.TenNguyenLieu}.");
            }

        }

        foreach (var line in document.ChiTiets)
        {
            var ingredient = ingredients[line.NguyenLieuId];
            line.DonGiaVon = ingredient.GiaBinhQuan;
            ingredient.SoLuongTon -= line.SoLuong;
        }

        document.TrangThai = TrangThaiChungTu.DaKhoa;
        document.LockedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);
        return document;
    }

    public async Task LockImportAsync(
        int documentId,
        CancellationToken cancellationToken = default)
    {
        var document = await _context.PhieuNhapKhos
            .SingleOrDefaultAsync(x => x.Id == documentId, cancellationToken)
            ?? throw new InvalidOperationException("Không tìm thấy phiếu nhập kho.");

        if (document.TrangThai == TrangThaiChungTu.DaKhoa)
        {
            return;
        }

        await ConfirmImportAsync(documentId, cancellationToken);
    }

    public async Task LockIssueAsync(
        int documentId,
        CancellationToken cancellationToken = default)
    {
        var document = await _context.PhieuXuatKhos
            .SingleOrDefaultAsync(x => x.Id == documentId, cancellationToken)
            ?? throw new InvalidOperationException("Không tìm thấy phiếu xuất kho.");

        if (document.TrangThai == TrangThaiChungTu.DaKhoa)
        {
            return;
        }

        await ConfirmIssueAsync(documentId, cancellationToken);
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
        string prefix,
        DateOnly date,
        CancellationToken cancellationToken)
    {
        var count = prefix == "PN"
            ? await _context.PhieuNhapKhos.CountAsync(
                x => x.NgayNhap == date,
                cancellationToken)
            : await _context.PhieuXuatKhos.CountAsync(
                x => x.NgayXuat == date,
                cancellationToken);

        return $"{prefix}-{date:yyyyMMdd}-{count + 1:000}";
    }

    private static void ValidateImport(NhapKhoRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Lines.Count == 0)
        {
            throw new ArgumentException("Phiếu nhập phải có ít nhất một nguyên liệu.");
        }

        if (request.Lines.Any(x => x.SoLuong <= 0m))
        {
            throw new ArgumentException("Số lượng nhập phải lớn hơn 0.");
        }
    }

    private static void ValidateIssue(XuatKhoRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Lines.Count == 0)
        {
            throw new ArgumentException("Phiếu xuất phải có ít nhất một nguyên liệu.");
        }

        if (request.Lines.Any(x => x.SoLuong <= 0m))
        {
            throw new ArgumentException("Số lượng xuất phải lớn hơn 0.");
        }
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
