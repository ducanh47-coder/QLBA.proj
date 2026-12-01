using Microsoft.EntityFrameworkCore;
using QLBA.web.Data;
using QLBA.web.Models;

namespace QLBA.web.Services;

public sealed class PurchasePlanService
{
    private readonly ApplicationDbContext _context;
    private readonly PurchasePlanCalculator _calculator;
    private readonly PriceResolutionService _priceService;

    public PurchasePlanService(
        ApplicationDbContext context,
        PurchasePlanCalculator calculator,
        PriceResolutionService priceService)
    {
        _context = context;
        _calculator = calculator;
        _priceService = priceService;
    }

    public async Task<DuChiMuaHang> GenerateAsync(
        int weeklyMenuId,
        string createdByUserId,
        CancellationToken cancellationToken = default)
    {
        var week = await _context.ThucDonTuans
            .AsNoTracking()
            .Include(x => x.Ngays)
                .ThenInclude(x => x.Buois)
                    .ThenInclude(x => x.MonAns)
                        .ThenInclude(x => x.MonAn)
                            .ThenInclude(x => x!.NguyenLieuMonAns)
            .SingleOrDefaultAsync(x => x.Id == weeklyMenuId, cancellationToken)
            ?? throw new InvalidOperationException("Không tìm thấy thực đơn tuần.");

        var plan = await _context.DuChiMuaHangs
            .Include(x => x.ChiTiets)
            .SingleOrDefaultAsync(
                x => x.ThucDonTuanId == weeklyMenuId,
                cancellationToken);

        if (plan?.TrangThai == TrangThaiDuChi.DaKhoa)
        {
            throw new InvalidOperationException("Bảng kê mua hàng đã khóa.");
        }

        var firstDate = week.Ngays.Min(x => x.Ngay);
        var lastDate = week.Ngays.Max(x => x.Ngay);
        var eatenServings = await _context.ChamComs
            .AsNoTracking()
            .Where(x => x.Ngay >= firstDate
                && x.Ngay <= lastDate
                && x.CoAn)
            .GroupBy(x => new { x.Ngay, x.Buoi })
            .Select(x => new
            {
                x.Key.Ngay,
                x.Key.Buoi,
                Count = x.Count()
            })
            .ToDictionaryAsync(
                x => (x.Ngay, x.Buoi),
                x => (decimal)x.Count,
                cancellationToken);
        var mealInputs = week.Ngays
            .SelectMany(day => day.Buois.Select(meal => new MenuMealInput(
                eatenServings.GetValueOrDefault((day.Ngay, meal.Buoi)) > 0m
                    ? eatenServings[(day.Ngay, meal.Buoi)]
                    : meal.SoSuatDuKien,
                meal.MonAns
                    .Where(x => x.MonAn is not null)
                    .SelectMany(x => x.MonAn!.NguyenLieuMonAns)
                    .Select(x => new RecipeLineInput(
                        x.NguyenLieuId,
                        x.DinhLuongMotSuat))
                    .ToList())))
            .ToList();
        var requirements = _calculator.Calculate(mealInputs);
        var prices = await _priceService.GetPricesAsync(
            requirements.Select(x => x.IngredientId),
            week.TuNgay,
            cancellationToken);

        if (plan is null)
        {
            plan = new DuChiMuaHang
            {
                ThucDonTuanId = weeklyMenuId,
                TrangThai = TrangThaiDuChi.Nhap,
                NguoiLapId = createdByUserId,
                CreatedAt = DateTime.UtcNow
            };
            _context.DuChiMuaHangs.Add(plan);
        }
        else
        {
            _context.ChiTietDuChis.RemoveRange(plan.ChiTiets);
            plan.ChiTiets.Clear();
            plan.NguoiLapId = createdByUserId;
            plan.CreatedAt = DateTime.UtcNow;
        }

        foreach (var requirement in requirements)
        {
            var hasPrice = prices.TryGetValue(requirement.IngredientId, out var price);
            plan.ChiTiets.Add(new ChiTietDuChi
            {
                NguyenLieuId = requirement.IngredientId,
                SoLuongCanMua = requirement.Quantity,
                DonGiaDuKien = hasPrice ? price : 0m,
                ThieuGia = !hasPrice
            });
        }

        await _context.SaveChangesAsync(cancellationToken);
        return plan;
    }

    public async Task LockAsync(
        int planId,
        string updatedByUserId,
        CancellationToken cancellationToken = default)
    {
        var plan = await _context.DuChiMuaHangs
            .SingleOrDefaultAsync(x => x.Id == planId, cancellationToken)
            ?? throw new InvalidOperationException("Không tìm thấy bảng kê mua hàng.");

        if (plan.TrangThai == TrangThaiDuChi.DaKhoa)
        {
            return;
        }

        plan.TrangThai = TrangThaiDuChi.DaKhoa;
        plan.NguoiLapId = updatedByUserId;
        plan.LockedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);
    }
}
