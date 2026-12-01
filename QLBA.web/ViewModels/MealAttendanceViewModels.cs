using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using QLBA.web.Models;

namespace QLBA.web.ViewModels;

public class MealAttendanceIndexViewModel
{
    public int Year { get; set; }
    public int Month { get; set; }
    public KyChamCom? AttendanceMonth { get; set; }
    public bool CanInitialize { get; set; }
    public IReadOnlyList<AttendanceUnitSummaryViewModel> Units { get; set; } = [];
    public MealMonthGridViewModel? Grid { get; set; }
}

public class MealMonthGridViewModel
{
    public KyChamCom Month { get; set; } = new();
    public DateTime LocalNow { get; set; }
    public IReadOnlyList<MealDayColumnViewModel> Days { get; set; } = [];
    public IReadOnlyList<MealPersonRowViewModel> Persons { get; set; } = [];
}

public class MealDayColumnViewModel
{
    public DateOnly Date { get; set; }
    public string DayName { get; set; } = string.Empty;
    public IReadOnlyList<MealDayTotalViewModel> Meals { get; set; } = [];
    public int TotalServings => Meals.Sum(x => x.TotalServings);
}

public class MealDayTotalViewModel
{
    public BuoiAn Meal { get; set; }
    public int TotalServings { get; set; }
}

public class MealPersonRowViewModel
{
    public int QuanNhanId { get; set; }
    public string MaQuanNhan { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    public string TenDonVi { get; set; } = string.Empty;
    public int BreakfastTotal { get; set; }
    public int LunchTotal { get; set; }
    public int DinnerTotal { get; set; }
    public Dictionary<(DateOnly Date, BuoiAn Meal), MealCellViewModel> Cells { get; set; } = [];
}

public class MealCellViewModel
{
    public long ChamComId { get; set; }
    public bool CoAn { get; set; }
    public bool CanEdit { get; set; }
    public string? Reason { get; set; }
}

public class AttendanceUnitSummaryViewModel
{
    public int DonViId { get; set; }
    public string TenDonVi { get; set; } = string.Empty;
    public int PersonCount { get; set; }
    public int BreakfastCount { get; set; }
    public int LunchCount { get; set; }
    public int DinnerCount { get; set; }
}

public class DayAttendanceViewModel
{
    public KyChamCom Month { get; set; } = new();
    public DateOnly Date { get; set; }
    public IReadOnlyList<DayAttendanceRowViewModel> Rows { get; set; } = [];
}

public class DayAttendanceRowViewModel
{
    public string MaQuanNhan { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    public string TenDonVi { get; set; } = string.Empty;
    public bool Breakfast { get; set; }
    public bool Lunch { get; set; }
    public bool Dinner { get; set; }
    public string? Reason { get; set; }
    public string? Reporter { get; set; }
}

public class QuickMarkViewModel
{
    public int KyChamComId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Chọn quân nhân.")]
    [Display(Name = "Quân nhân")]
    public int QuanNhanId { get; set; }

    [Display(Name = "Từ ngày")]
    public DateOnly FromDate { get; set; }

    [Display(Name = "Đến ngày")]
    public DateOnly ToDate { get; set; }

    [Display(Name = "Bữa sáng")]
    public bool Breakfast { get; set; }

    [Display(Name = "Bữa trưa")]
    public bool Lunch { get; set; } = true;

    [Display(Name = "Bữa chiều")]
    public bool Dinner { get; set; } = true;

    [Display(Name = "Cho ăn lại")]
    public bool CoAn { get; set; }

    [StringLength(300)]
    [Display(Name = "Lý do")]
    public string? Reason { get; set; }

    [Required]
    [StringLength(100)]
    [Display(Name = "Họ tên người báo cáo")]
    public string ReporterHoTen { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    [Display(Name = "Cấp bậc")]
    public string ReporterCapBac { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    [Display(Name = "Chức vụ")]
    public string ReporterChucVu { get; set; } = string.Empty;

    [Required]
    [StringLength(150)]
    [Display(Name = "Đơn vị")]
    public string ReporterDonVi { get; set; } = string.Empty;

    public DateOnly MinDate { get; set; }
    public DateOnly MaxDate { get; set; }
    public IReadOnlyList<SelectListItem> PersonnelOptions { get; set; } = [];
}
