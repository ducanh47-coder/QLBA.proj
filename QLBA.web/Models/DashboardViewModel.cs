namespace QLBA.web.Models;

public class DashboardViewModel
{
    public int UserCount { get; set; }
    public int ActiveUserCount { get; set; }
    public int UnitCount { get; set; }
    public int RoleCount { get; set; }
    public int PersonnelCount { get; set; }
    public int PayerCount { get; set; }
    public int AttendanceMonthCount { get; set; }
    public IReadOnlyList<DashboardDayViewModel> SevenDayTrend { get; set; } = [];
}

public sealed record DashboardDayViewModel(
    DateOnly Date,
    int PersonnelCount,
    int BreakfastServings,
    int LunchServings,
    int DinnerServings,
    int ChangeFromPreviousDay);
