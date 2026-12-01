using Microsoft.EntityFrameworkCore;
using QLBA.web.Data;

namespace QLBA.web.Services;

public sealed record CouncilPriceCopyLine(
    int NguyenLieuId,
    string TenNguyenLieu,
    string TenDonViTinh,
    decimal DonGia);

public sealed record CouncilPriceCopyDraft(
    int SourceDocumentId,
    string SoVanBan,
    string CoQuanBanHanh,
    DateOnly NgayBanHanh,
    DateOnly NgayHieuLuc,
    string TieuDe,
    string? GhiChu,
    IReadOnlyList<CouncilPriceCopyLine> Lines);

public sealed class CouncilPriceCopyService
{
    private readonly ApplicationDbContext _context;

    public CouncilPriceCopyService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<CouncilPriceCopyDraft> BuildDraftAsync(
        int sourceDocumentId,
        DateOnly today,
        CancellationToken cancellationToken = default)
    {
        var source = await _context.VanBanGias
            .AsNoTracking()
            .Include(x => x.GiaChiTiets)
                .ThenInclude(x => x.NguyenLieu)
                    .ThenInclude(x => x!.DonViTinh)
            .SingleOrDefaultAsync(x => x.Id == sourceDocumentId, cancellationToken)
            ?? throw new InvalidOperationException(
                "Không tìm thấy văn bản giá cần sao chép.");

        if (source.GiaChiTiets.Count == 0)
        {
            throw new InvalidOperationException(
                "Văn bản nguồn không có dòng giá để sao chép.");
        }

        return new CouncilPriceCopyDraft(
            source.Id,
            $"{source.SoVanBan}-COPY",
            source.CoQuanBanHanh,
            today,
            today,
            $"Sao chép {source.TieuDe}",
            source.GhiChu,
            source.GiaChiTiets
                .OrderBy(x => x.NguyenLieu?.TenNguyenLieu)
                .Select(x => new CouncilPriceCopyLine(
                    x.NguyenLieuId,
                    x.NguyenLieu?.TenNguyenLieu ?? string.Empty,
                    x.NguyenLieu?.DonViTinh?.TenDonViTinh ?? string.Empty,
                    x.DonGia))
                .ToList());
    }
}
