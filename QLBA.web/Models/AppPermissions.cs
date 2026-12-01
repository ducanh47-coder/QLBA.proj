namespace QLBA.web.Models;

public sealed record PermissionDefinition(
    string Code,
    string Name,
    string Group,
    int Order);

public static class AppPermissions
{
    public const string SystemManage = "system.manage";
    public const string DashboardView = "dashboard.view";
    public const string AttendanceView = "attendance.view";
    public const string AttendanceEdit = "attendance.edit";
    public const string AttendanceInitialize = "attendance.initialize";
    public const string PaymentView = "payment.view";
    public const string PaymentManage = "payment.manage";
    public const string WeeklyMenuManage = "menu.manage";
    public const string InventoryView = "inventory.view";
    public const string InventoryManage = "inventory.manage";
    public const string StockImportManage = "stock-import.manage";
    public const string StockIssueManage = "stock-issue.manage";
    public const string StockCountManage = "stock-count.manage";
    public const string PurchasePlanManage = "purchase-plan.manage";
    public const string ReportsView = "reports.view";
    public const string ReportsSubmit = "reports.submit";
    public const string PersonnelView = "personnel.view";
    public const string PersonnelManage = "personnel.manage";
    public const string MealStandardView = "meal-standard.view";
    public const string MealStandardManage = "meal-standard.manage";
    public const string IngredientView = "ingredient.view";
    public const string IngredientManage = "ingredient.manage";
    public const string SupplierView = "supplier.view";
    public const string SupplierManage = "supplier.manage";
    public const string CouncilPriceView = "council-price.view";
    public const string CouncilPriceManage = "council-price.manage";
    public const string DishView = "dish.view";
    public const string DishManage = "dish.manage";
    public const string ExpenseSettingsView = "expense-settings.view";
    public const string ExpenseSettingsManage = "expense-settings.manage";

    public static IReadOnlyList<PermissionDefinition> Definitions { get; } =
    [
        new(SystemManage, "Quản trị hệ thống", "Hệ thống", 1),
        new(DashboardView, "Xem bảng điều khiển", "Tổng quan", 10),
        new(AttendanceView, "Xem chấm cơm", "Nghiệp vụ", 20),
        new(AttendanceEdit, "Chấm và cập nhật cơm", "Nghiệp vụ", 21),
        new(AttendanceInitialize, "Tạo tháng chấm cơm", "Nghiệp vụ", 22),
        new(PaymentView, "Xem thanh toán không ăn", "Nghiệp vụ", 30),
        new(PaymentManage, "Kết sổ và ghi nhận thanh toán", "Nghiệp vụ", 31),
        new(WeeklyMenuManage, "Quản lý thực đơn tuần", "Nghiệp vụ", 40),
        new(InventoryView, "Xem kho lương thực", "Nghiệp vụ", 50),
        new(InventoryManage, "Quản lý danh mục kho", "Nghiệp vụ", 51),
        new(StockImportManage, "Lập và xác nhận phiếu nhập", "Nghiệp vụ", 52),
        new(StockIssueManage, "Lập và xác nhận phiếu xuất", "Nghiệp vụ", 53),
        new(StockCountManage, "Kiểm kê kho", "Nghiệp vụ", 54),
        new(PurchasePlanManage, "Bảng kê mua hàng", "Nghiệp vụ", 55),
        new(ReportsView, "Xem báo cáo", "Báo cáo", 60),
        new(ReportsSubmit, "Gửi báo cáo quân số", "Báo cáo", 61),
        new(PersonnelView, "Xem quân nhân", "Danh mục", 70),
        new(PersonnelManage, "Quản lý quân nhân", "Danh mục", 71),
        new(MealStandardView, "Xem tiêu chuẩn ăn", "Danh mục", 72),
        new(MealStandardManage, "Quản lý tiêu chuẩn ăn", "Danh mục", 73),
        new(IngredientView, "Xem nguyên liệu", "Danh mục", 74),
        new(IngredientManage, "Quản lý nguyên liệu", "Danh mục", 75),
        new(SupplierView, "Xem nhà cung cấp", "Danh mục", 76),
        new(SupplierManage, "Quản lý nhà cung cấp", "Danh mục", 77),
        new(CouncilPriceView, "Xem giá hội đồng", "Danh mục", 78),
        new(CouncilPriceManage, "Quản lý giá hội đồng", "Danh mục", 79),
        new(DishView, "Xem món ăn", "Danh mục", 80),
        new(DishManage, "Quản lý món ăn", "Danh mục", 81),
        new(ExpenseSettingsView, "Xem tỷ lệ chi phí", "Danh mục", 82),
        new(ExpenseSettingsManage, "Quản lý tỷ lệ chi phí", "Danh mục", 83)
    ];

    public static IReadOnlyDictionary<string, IReadOnlySet<string>> DefaultsByRole { get; } =
        new Dictionary<string, IReadOnlySet<string>>
        {
            [AppRoles.QuanTri] = Set(SystemManage),
            [AppRoles.QuanLyBep] = Definitions
                .Where(x => x.Code != SystemManage)
                .Select(x => x.Code)
                .ToHashSet(StringComparer.Ordinal),
            [AppRoles.TrucBanDonVi] = Set(
                DashboardView,
                AttendanceView,
                AttendanceEdit,
                ReportsView,
                ReportsSubmit,
                PersonnelView,
                MealStandardView),
            [AppRoles.ChiHuy] = Set(
                DashboardView,
                ReportsView)
        };

    private static IReadOnlySet<string> Set(params string[] permissions) =>
        permissions.ToHashSet(StringComparer.Ordinal);
}
