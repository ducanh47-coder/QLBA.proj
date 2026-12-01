using Microsoft.EntityFrameworkCore;
using QLBA.web.Data;
using QLBA.web.Models;

namespace QLBA.web.Services;

public sealed record StockSuggestion(
    int IngredientId,
    string Code,
    string Name,
    decimal Quantity,
    string UnitName,
    decimal CurrentStock,
    decimal UnitPrice,
    string Reason);

public sealed class StockSuggestionService
{
    private readonly ApplicationDbContext _context;
    private readonly PurchasePlanCalculator _calculator;

    public StockSuggestionService(
        ApplicationDbContext context,
        PurchasePlanCalculator? calculator = null)
    {
        _context = context;
        _calculator = calculator ?? new PurchasePlanCalculator();
    }

    public async Task<IReadOnlyList<StockSuggestion>> GetImportSuggestionsAsync(
        DateOnly date,
        CancellationToken cancellationToken = default)
    {
        var ingredients = await _context.NguyenLieus
            .AsNoTracking()
            .Include(x => x.DonViTinh)
            .Where(x => x.IsActive)
            .OrderBy(x => x.TenNguyenLieu)
            .ToListAsync(cancellationToken);

        return ingredients
            .Select(ingredient =>
            {
                var isSpice = ingredient.NhomNguyenLieu?.Contains(
                    "gia vị",
                    StringComparison.OrdinalIgnoreCase) == true;
                var target = isSpice
                    ? ingredient.DinhMucThang ?? ingredient.MucTonToiThieu
                    : ingredient.MucTonToiThieu;
                var quantity = Math.Max(0m, target - ingredient.SoLuongTon);
                return new StockSuggestion(
                    ingredient.Id,
                    ingredient.MaNguyenLieu,
                    ingredient.TenNguyenLieu,
                    quantity,
                    ingredient.DonViTinh?.TenDonViTinh ?? string.Empty,
                    ingredient.SoLuongTon,
                    ingredient.GiaBinhQuan,
                    isSpice && date.Day <= 5
                        ? "Bổ sung đủ gia vị cho cả tháng"
                        : "Bổ sung đến mức tồn tối thiểu");
            })
            .Where(x => x.Quantity > 0m)
            .ToList();
    }

    public async Task<IReadOnlyList<StockSuggestion>> GetIssueSuggestionsAsync(
        DateOnly date,
        CancellationToken cancellationToken = default)
    {
        var day = await _context.ThucDonNgays
            .AsNoTracking()
            .Include(x => x.Buois)
                .ThenInclude(x => x.MonAns)
                    .ThenInclude(x => x.MonAn)
                        .ThenInclude(x => x!.NguyenLieuMonAns)
            .OrderByDescending(x => x.ThucDonTuanId)
            .FirstOrDefaultAsync(x => x.Ngay == date, cancellationToken);
        if (day is null)
        {
            return [];
        }

        var mealInputs = new List<MenuMealInput>();
        foreach (var meal in day.Buois)
        {
            var eaten = await _context.ChamComs
                .AsNoTracking()
                .CountAsync(x => x.Ngay == date && x.Buoi == meal.Buoi && x.CoAn,
                    cancellationToken);
            mealInputs.Add(new MenuMealInput(
                eaten,
                meal.MonAns
                    .Where(x => x.MonAn is not null)
                    .SelectMany(x => x.MonAn!.NguyenLieuMonAns)
                    .Select(x => new RecipeLineInput(
                        x.NguyenLieuId,
                        x.DinhLuongMotSuat))
                    .ToList()));
        }

        var requirements = _calculator.Calculate(mealInputs);
        var ids = requirements.Select(x => x.IngredientId).ToArray();
        var ingredients = await _context.NguyenLieus
            .AsNoTracking()
            .Include(x => x.DonViTinh)
            .Where(x => ids.Contains(x.Id) && x.IsActive)
            .ToDictionaryAsync(x => x.Id, cancellationToken);

        return requirements
            .Where(x => ingredients.ContainsKey(x.IngredientId))
            .Select(requirement =>
            {
                var ingredient = ingredients[requirement.IngredientId];
                return new StockSuggestion(
                    ingredient.Id,
                    ingredient.MaNguyenLieu,
                    ingredient.TenNguyenLieu,
                    Math.Min(requirement.Quantity, ingredient.SoLuongTon),
                    ingredient.DonViTinh?.TenDonViTinh ?? string.Empty,
                    ingredient.SoLuongTon,
                    ingredient.GiaBinhQuan,
                    requirement.Quantity > ingredient.SoLuongTon
                        ? "Xuất theo tồn hiện có; thiếu so với nhu cầu"
                        : "Đủ nguyên liệu theo thực đơn và quân số");
            })
            .Where(x => x.Quantity > 0m)
            .ToList();
    }
}
