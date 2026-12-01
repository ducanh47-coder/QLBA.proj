using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using QLBA.web.Models;

namespace QLBA.web.ViewModels;

public class WeeklyMenuCreateViewModel
{
    [Required]
    [Display(Name = "Thứ Hai của tuần áp dụng")]
    public DateOnly TuNgay { get; set; } = GetNextMonday();

    private static DateOnly GetNextMonday()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var offset = ((int)DayOfWeek.Monday - (int)today.DayOfWeek + 7) % 7;
        return today.AddDays(offset == 0 ? 0 : offset);
    }
}

public class WeeklyMenuIndexViewModel
{
    public int Year { get; set; }
    public int Month { get; set; }
    public IReadOnlyList<ThucDonTuan> Weeks { get; set; } = [];
}

public class WeeklyMenuEditViewModel
{
    public int Id { get; set; }
    public DateOnly TuNgay { get; set; }
    public DateOnly DenNgay { get; set; }
    public TrangThaiThucDon TrangThai { get; set; }
    public List<WeeklyMenuDayViewModel> Days { get; set; } = [];
    public IReadOnlyList<SelectListItem> DishOptions { get; set; } = [];
}

public class WeeklyMenuDayViewModel
{
    public DateOnly Ngay { get; set; }
    public string Thu { get; set; } = string.Empty;
    public bool LaNgayLe { get; set; }
    public string? TenNgayLe { get; set; }
    public decimal? MucTienNgay { get; set; }
    public List<WeeklyMenuMealViewModel> Meals { get; set; } = [];
}

public class WeeklyMenuMealViewModel
{
    public BuoiAn Buoi { get; set; }
    public string TenBuoi { get; set; } = string.Empty;

    [Range(0, 999_999)]
    public decimal SoSuatDuKien { get; set; }

    public List<int> SelectedDishIds { get; set; } = [];
}

public class PurchasePlanIndexViewModel
{
    public List<PurchasePlanWeekViewModel> Weeks { get; set; } = [];
}

public class PurchasePlanWeekViewModel
{
    public int WeekId { get; set; }
    public DateOnly TuNgay { get; set; }
    public DateOnly DenNgay { get; set; }
    public TrangThaiThucDon MenuStatus { get; set; }
    public int? PlanId { get; set; }
    public TrangThaiDuChi? PlanStatus { get; set; }
    public decimal TotalAmount { get; set; }
    public bool MissingPrice { get; set; }
}
