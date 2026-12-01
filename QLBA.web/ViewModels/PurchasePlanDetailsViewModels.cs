using QLBA.web.Models;
using QLBA.web.Services;

namespace QLBA.web.ViewModels;

public sealed class PurchasePlanDetailsViewModel
{
    public DuChiMuaHang Plan { get; set; } = new();
    public IReadOnlyList<PurchasePlanRecommendationRowViewModel> Lines { get; set; } = [];
    public decimal TotalRecommendedValue => Lines.Sum(x => x.RecommendedAmount);
}

public sealed class PurchasePlanRecommendationRowViewModel
{
    public ChiTietDuChi Detail { get; set; } = new();
    public StockPurchaseRecommendation Recommendation { get; set; } = new(0, 0m, 0m, 0m);
    public decimal RecommendedAmount =>
        Recommendation.RecommendedQuantity * Detail.DonGiaDuKien;
}
