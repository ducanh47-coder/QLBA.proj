using QLBA.web.Models;

namespace QLBA.web.Data;

public sealed record OperationalIngredient(
    string Code,
    string Name,
    string Group,
    string UnitCode,
    decimal MarketPrice,
    decimal MinimumStock,
    decimal? MonthlyQuota = null);

public sealed record OperationalRecipeLine(string IngredientCode, decimal QuantityPerServing);

public sealed record OperationalDish(
    string Code,
    string Name,
    string CategoryCode,
    IReadOnlyList<OperationalRecipeLine> Recipe);

public sealed record OperationalMenuMeal(BuoiAn Meal, IReadOnlyList<string> DishCodes);

public sealed record OperationalMenuDay(DayOfWeek Day, IReadOnlyList<OperationalMenuMeal> Meals);

public sealed record OperationalMealStandard(
    string Code,
    string Name,
    decimal DailyAmount,
    int Calories,
    string LegalBasis);

public static class OperationalMealCatalog
{
    public const string RiceDishCode = "COM-TE";
    public const string MarketPriceDocumentNumber = "GIA-TT48-2026";
    public static readonly DateOnly EffectiveDate = new(2026, 11, 30);

    public static IReadOnlyList<OperationalMealStandard> MealStandards =>
    [
        new(
            "TC-BAY-SIEU-AM",
            "Lái máy bay dưới siêu âm - TT48/2026",
            CalculateTt48DailyCost(supersonic: false),
            4_630,
            "Thông tư 48/2026/TT-BQP, Phụ lục I; tiền ăn ước tính theo giá thị trường tham khảo"),
        new(
            "TC-BAY-PHAN-LUC",
            "Lái máy bay siêu âm - TT48/2026",
            CalculateTt48DailyCost(supersonic: true),
            4_860,
            "Thông tư 48/2026/TT-BQP, Phụ lục I; tiền ăn ước tính theo giá thị trường tham khảo")
    ];

    public static decimal CalculateTt48DailyCost(bool supersonic)
    {
        var prices = Ingredients.ToDictionary(x => x.Code, x => x.MarketPrice);
        var lines = new (string Code, decimal Quantity)[]
        {
            ("NL-GAO-TAM", .6m),
            ("NL-GAO", .075m),
            ("NL-THIT", .13m),
            ("NL-BO", supersonic ? .17m : .12m),
            ("NL-GA", supersonic ? .17m : .12m),
            ("NL-CA-NUOC", .12m),
            ("NL-CA-THU", .17m),
            ("NL-TRUNG", .5m),
            ("NL-TRUNG-VIT-LON", .5m),
            ("NL-SUON", .05m),
            ("NL-DAU-AN", .04m),
            ("NL-DAU-HAT", .02m),
            ("NL-LAC", .02m),
            ("NL-RAU-MUONG", .6m),
            ("NL-TRAI-CAY", supersonic ? .5m : .35m),
            ("NL-NUOC-MAM", .04m),
            ("NL-MUOI", .03m),
            ("NL-MI-CHINH", .001m),
            ("NL-SUA-TUOI", .36m),
            ("NL-CA-PHE", .01m),
            ("NL-DUONG", .06m),
            ("NL-KEO-SOCOLA", supersonic ? .015m : 0m),
            ("NL-NUOC-KHOANG", .5m)
        };

        return Math.Round(
            lines.Sum(line => line.Quantity * prices[line.Code]),
            0,
            MidpointRounding.AwayFromZero);
    }

    public static IReadOnlyList<OperationalIngredient> Ingredients { get; } =
    [
        I("NL-GAO", "Gạo tẻ", "Lương thực", "KG", 18_000m, 80m),
        I("NL-GAO-TAM", "Gạo tám thơm", "Lương thực", "KG", 22_000m, 20m),
        I("NL-TRUNG", "Trứng gà", "Thực phẩm tươi", "QUA", 3_500m, 120m),
        I("NL-TRUNG-CUT", "Trứng cút", "Thực phẩm tươi", "QUA", 1_000m, 100m),
        I("NL-TRUNG-VIT-LON", "Trứng vịt lộn", "Thực phẩm tươi", "QUA", 6_000m, 80m),
        I("NL-THIT", "Thịt lợn nạc", "Thực phẩm tươi", "KG", 130_000m, 25m),
        I("NL-BA-CHI", "Thịt lợn ba chỉ", "Thực phẩm tươi", "KG", 125_000m, 20m),
        I("NL-THIT-BAM", "Thịt lợn băm", "Thực phẩm tươi", "KG", 125_000m, 15m),
        I("NL-SUON", "Sườn non", "Thực phẩm tươi", "KG", 165_000m, 12m),
        I("NL-CHAN-GIO", "Thịt chân giò", "Thực phẩm tươi", "KG", 110_000m, 10m),
        I("NL-GA", "Thịt gà ta", "Thực phẩm tươi", "KG", 155_000m, 20m),
        I("NL-VIT", "Thịt vịt", "Thực phẩm tươi", "KG", 120_000m, 10m),
        I("NL-BO", "Thịt bò", "Thực phẩm tươi", "KG", 280_000m, 12m),
        I("NL-CA-THU", "Cá thu", "Thực phẩm tươi", "KG", 220_000m, 10m),
        I("NL-CA-NUOC", "Cá nước ngọt", "Thực phẩm tươi", "KG", 145_000m, 15m),
        I("NL-TOM", "Tôm tươi", "Thực phẩm tươi", "KG", 210_000m, 10m),
        I("NL-CUA", "Cua đồng", "Thực phẩm tươi", "KG", 120_000m, 8m),
        I("NL-CHA-LUA", "Chả lụa", "Thực phẩm chế biến", "KG", 180_000m, 5m),
        I("NL-CHA-CA", "Chả cá", "Thực phẩm chế biến", "KG", 160_000m, 6m),
        I("NL-DAU-PHU", "Đậu phụ", "Thực phẩm chế biến", "KG", 32_000m, 10m),
        I("NL-BAP-CAI", "Bắp cải", "Rau củ", "KG", 20_000m, 15m),
        I("NL-RAU-MUONG", "Rau muống", "Rau củ", "KG", 18_000m, 20m),
        I("NL-CAI-NGOT", "Cải ngọt", "Rau củ", "KG", 22_000m, 15m),
        I("NL-CAI-XANH", "Cải xanh", "Rau củ", "KG", 20_000m, 12m),
        I("NL-CAI-THAO", "Cải thảo", "Rau củ", "KG", 24_000m, 10m),
        I("NL-CAI-CHIP", "Cải chíp", "Rau củ", "KG", 28_000m, 10m),
        I("NL-CAI-BE", "Cải bẹ", "Rau củ", "KG", 20_000m, 10m),
        I("NL-RAU-NGOT", "Rau ngót", "Rau củ", "KG", 30_000m, 10m),
        I("NL-RAU-DEN", "Rau dền", "Rau củ", "KG", 22_000m, 10m),
        I("NL-RAU-LANG", "Rau lang", "Rau củ", "KG", 18_000m, 10m),
        I("NL-MONG-TOI", "Mồng tơi", "Rau củ", "KG", 18_000m, 10m),
        I("NL-MUOP", "Mướp", "Rau củ", "KG", 20_000m, 10m),
        I("NL-BAU", "Bầu", "Rau củ", "KG", 18_000m, 10m),
        I("NL-GIA-DO", "Giá đỗ", "Rau củ", "KG", 25_000m, 8m),
        I("NL-DO-COVE", "Đỗ cove", "Rau củ", "KG", 28_000m, 8m),
        I("NL-BI-XANH", "Bí xanh", "Rau củ", "KG", 18_000m, 12m),
        I("NL-BI-DO", "Bí đỏ", "Rau củ", "KG", 22_000m, 10m),
        I("NL-KHOAI-TAY", "Khoai tây", "Rau củ", "KG", 28_000m, 15m),
        I("NL-KHOAI-SO", "Khoai sọ", "Rau củ", "KG", 35_000m, 10m),
        I("NL-CA-ROT", "Cà rốt", "Rau củ", "KG", 25_000m, 12m),
        I("NL-SU-SU", "Su su", "Rau củ", "KG", 18_000m, 10m),
        I("NL-SU-HAO", "Su hào", "Rau củ", "KG", 18_000m, 10m),
        I("NL-HANH-LA", "Hành lá", "Gia vị tươi", "KG", 45_000m, 5m),
        I("NL-HANH-TAY", "Hành tây", "Rau củ", "KG", 30_000m, 8m),
        I("NL-CAN-TAY", "Cần tỏi", "Gia vị tươi", "KG", 40_000m, 4m),
        I("NL-TOI", "Tỏi", "Gia vị tươi", "KG", 90_000m, 5m),
        I("NL-GUNG", "Gừng", "Gia vị tươi", "KG", 60_000m, 4m),
        I("NL-RIENG", "Riềng", "Gia vị tươi", "KG", 50_000m, 3m),
        I("NL-SAU", "Quả sấu", "Gia vị tươi", "KG", 55_000m, 2m),
        I("NL-CA-CHUA", "Cà chua", "Rau củ", "KG", 22_000m, 10m),
        I("NL-LA-CHANH", "Lá chanh", "Gia vị tươi", "KG", 35_000m, 1m),
        I("NL-LA-LOT", "Lá lốt", "Gia vị tươi", "KG", 40_000m, 1m),
        I("NL-RAU-NGAI", "Rau ngải cứu", "Rau củ", "KG", 35_000m, 2m),
        I("NL-DAU-AN", "Dầu thực vật", "Gia vị khô", "LIT", 55_000m, 10m, 25m),
        I("NL-NUOC-MAM", "Nước mắm", "Gia vị khô", "LIT", 90_000m, 5m, 15m),
        I("NL-MUOI", "Muối ăn", "Gia vị khô", "KG", 12_000m, 3m, 10m),
        I("NL-DUONG", "Đường", "Gia vị khô", "KG", 28_000m, 3m, 12m),
        I("NL-MI-CHINH", "Mì chính", "Gia vị khô", "KG", 75_000m, 2m, 5m),
        I("NL-TIEU", "Hạt tiêu", "Gia vị khô", "KG", 220_000m, 1m, 3m),
        I("NL-GIA-VI", "Gia vị tổng hợp", "Gia vị khô", "KG", 120_000m, 2m, 8m),
        I("NL-MIEN", "Miến", "Lương thực", "KG", 75_000m, 3m),
        I("NL-LAC", "Lạc nhân", "Lương thực", "KG", 70_000m, 5m),
        I("NL-DAU-HAT", "Đậu hạt", "Lương thực", "KG", 35_000m, 5m),
        I("NL-TRAI-CAY", "Trái cây tươi", "Trái cây", "KG", 45_000m, 15m),
        I("NL-SUA-TUOI", "Sữa tươi đóng hộp", "Đồ uống", "LIT", 32_000m, 20m),
        I("NL-CA-PHE", "Cà phê", "Đồ uống", "KG", 180_000m, 2m),
        I("NL-KEO-SOCOLA", "Kẹo sô-cô-la", "Khẩu phần phụ", "KG", 250_000m, 2m),
        I("NL-NUOC-KHOANG", "Nước khoáng không ga", "Đồ uống", "LIT", 8_000m, 20m)
    ];

    public static IReadOnlyList<OperationalDish> Dishes { get; } =
    [
        D(RiceDishCode, "Cơm tẻ", "MON-CHINH", ("NL-GAO", .15m)),
        D("TRUNG-RAN-HANH", "Trứng rán hành", "MON-MAN", ("NL-TRUNG", 1m), ("NL-HANH-LA", .008m), ("NL-DAU-AN", .008m)),
        D("RAU-MUONG-XAO-TOI", "Rau muống xào tỏi", "RAU", ("NL-RAU-MUONG", .15m), ("NL-TOI", .005m), ("NL-DAU-AN", .008m)),
        D("CANH-BI-XANH", "Canh bí xanh", "CANH", ("NL-BI-XANH", .12m), ("NL-HANH-LA", .005m), ("NL-GIA-VI", .002m)),
        D("THIT-LON-RANG-CHAY-CANH", "Thịt lợn rang cháy cạnh", "MON-MAN", ("NL-BA-CHI", .1m), ("NL-NUOC-MAM", .008m), ("NL-DUONG", .003m)),
        D("CAI-NGOT-XAO", "Cải ngọt xào", "RAU", ("NL-CAI-NGOT", .15m), ("NL-TOI", .005m), ("NL-DAU-AN", .008m)),
        D("CANH-CAI-NAU-THIT", "Canh cải nấu thịt", "CANH", ("NL-CAI-NGOT", .1m), ("NL-THIT-BAM", .025m)),
        D("DAU-PHU-SOT-CA", "Đậu phụ sốt cà chua", "MON-MAN", ("NL-DAU-PHU", .1m), ("NL-CA-CHUA", .05m), ("NL-HANH-LA", .005m)),
        D("BAP-CAI-LUOC", "Bắp cải luộc", "RAU", ("NL-BAP-CAI", .15m)),
        D("CANH-RAU-NGOT", "Canh rau ngót", "CANH", ("NL-RAU-NGOT", .1m), ("NL-THIT-BAM", .02m)),
        D("TRUNG-LUOC-DAM-MAM", "Trứng luộc dầm mắm", "MON-MAN", ("NL-TRUNG", 1.2m), ("NL-NUOC-MAM", .006m)),
        D("DO-COVE-XAO", "Đỗ cove xào", "RAU", ("NL-DO-COVE", .15m), ("NL-TOI", .005m), ("NL-DAU-AN", .008m)),
        D("CANH-MUOP-LAC", "Canh mướp nấu lạc", "CANH", ("NL-MUOP", .12m), ("NL-LAC", .015m)),
        D("THIT-BAM-RANG-HANH", "Thịt băm rang hành", "MON-MAN", ("NL-THIT-BAM", .09m), ("NL-HANH-LA", .008m)),
        D("SU-SU-XAO-TOI", "Su su xào tỏi", "RAU", ("NL-SU-SU", .15m), ("NL-TOI", .005m), ("NL-DAU-AN", .008m)),
        D("CANH-BAU-TOM", "Canh bầu nấu tôm", "CANH", ("NL-BAU", .12m), ("NL-TOM", .02m)),
        D("DAU-RAN-TAM-HANH", "Đậu rán tẩm hành", "MON-MAN", ("NL-DAU-PHU", .12m), ("NL-HANH-LA", .008m), ("NL-DAU-AN", .01m)),
        D("CAI-NGOT-LUOC", "Cải ngọt luộc", "RAU", ("NL-CAI-NGOT", .15m)),
        D("CANH-KHOAI-TAY-HAM", "Canh khoai tây hầm", "CANH", ("NL-KHOAI-TAY", .12m), ("NL-SUON", .03m)),
        D("GA-RANG-GUNG", "Gà rang gừng", "MON-MAN", ("NL-GA", .13m), ("NL-GUNG", .01m)),
        D("THIT-KHO-TAU-TRUNG-CUT", "Thịt kho tàu trứng cút", "MON-MAN", ("NL-BA-CHI", .12m), ("NL-TRUNG-CUT", 2m), ("NL-NUOC-MAM", .01m)),
        D("CANH-XUONG-KHOAI-TAY", "Canh xương khoai tây", "CANH", ("NL-SUON", .05m), ("NL-KHOAI-TAY", .1m)),
        D("SUON-NON-RIM", "Sườn non rim mặn ngọt", "MON-MAN", ("NL-SUON", .16m), ("NL-NUOC-MAM", .01m), ("NL-DUONG", .005m)),
        D("CHA-LUA", "Chả lụa", "MON-MAN", ("NL-CHA-LUA", .08m)),
        D("SU-SU-XAO-CA-ROT", "Su su xào cà rốt", "RAU", ("NL-SU-SU", .12m), ("NL-CA-ROT", .03m)),
        D("CANH-CUA-MONG-TOI", "Canh cua mồng tơi", "CANH", ("NL-CUA", .05m), ("NL-MONG-TOI", .12m)),
        D("BO-XAO-HANH-TAY", "Bò xào hành tây cần tỏi", "MON-MAN", ("NL-BO", .13m), ("NL-HANH-TAY", .05m), ("NL-CAN-TAY", .015m)),
        D("NEM-RAN", "Nem rán", "MON-MAN", ("NL-THIT-BAM", .08m), ("NL-MIEN", .01m), ("NL-TRUNG", .2m)),
        D("RAU-CAI-LUOC", "Rau cải luộc", "RAU", ("NL-CAI-XANH", .15m)),
        D("CANH-CHUA-CA", "Canh chua cá", "CANH", ("NL-CA-NUOC", .1m), ("NL-CA-CHUA", .04m), ("NL-SAU", .01m)),
        D("THIT-LON-QUAY", "Thịt lợn quay", "MON-MAN", ("NL-BA-CHI", .15m)),
        D("DAU-NHOI-THIT-SOT", "Đậu nhồi thịt sốt", "MON-MAN", ("NL-DAU-PHU", .1m), ("NL-THIT-BAM", .04m)),
        D("DO-COVE-XAO-THIT", "Đỗ cove xào thịt", "RAU", ("NL-DO-COVE", .12m), ("NL-THIT-BAM", .03m)),
        D("CANH-KHOAI-TAY-XUONG", "Canh khoai tây xương", "CANH", ("NL-KHOAI-TAY", .1m), ("NL-SUON", .05m)),
        D("TOM-RIM-BA-CHI", "Tôm rim thịt ba chỉ", "MON-MAN", ("NL-TOM", .08m), ("NL-BA-CHI", .06m)),
        D("TRUNG-CHIEN-NGAI-CUU", "Trứng chiên ngải cứu", "MON-MAN", ("NL-TRUNG", 1m), ("NL-RAU-NGAI", .02m)),
        D("RAU-MUONG-LUOC", "Rau muống luộc", "RAU", ("NL-RAU-MUONG", .15m)),
        D("CANH-CA-CHUA-TRUNG", "Canh cà chua trứng", "CANH", ("NL-CA-CHUA", .08m), ("NL-TRUNG", .5m)),
        D("THIT-CHAN-GIO-LUOC", "Thịt chân giò luộc", "MON-MAN", ("NL-CHAN-GIO", .15m)),
        D("CA-KHO-RIENG", "Cá kho riềng", "MON-MAN", ("NL-CA-NUOC", .12m), ("NL-RIENG", .01m)),
        D("BI-XANH-XAO-TOI", "Bí xanh xào tỏi", "RAU", ("NL-BI-XANH", .15m), ("NL-TOI", .005m)),
        D("CANH-MUOP-THIT", "Canh mướp nấu thịt", "CANH", ("NL-MUOP", .1m), ("NL-THIT-BAM", .03m)),
        D("BO-XAO-LUC-LAC", "Bò xào lúc lắc", "MON-MAN", ("NL-BO", .15m), ("NL-HANH-TAY", .04m)),
        D("RAU-LANG-LUOC", "Rau lang luộc", "RAU", ("NL-RAU-LANG", .15m)),
        D("TRAI-CAY-TRANG-MIENG", "Trái cây tráng miệng", "TRANG-MIENG", ("NL-TRAI-CAY", .2m)),
        D("CA-THU-KHO-TO", "Cá thu kho tộ", "MON-MAN", ("NL-CA-THU", .14m), ("NL-NUOC-MAM", .008m)),
        D("THIT-LON-RANG", "Thịt lợn rang", "MON-MAN", ("NL-BA-CHI", .1m)),
        D("CANH-CAI-NGOT", "Canh cải ngọt", "CANH", ("NL-CAI-NGOT", .12m)),
        D("DAU-RAN-GION", "Đậu rán giòn", "MON-MAN", ("NL-DAU-PHU", .1m), ("NL-DAU-AN", .01m)),
        D("GIA-DO-XAO-MUOP", "Giá đỗ xào mướp", "RAU", ("NL-GIA-DO", .1m), ("NL-MUOP", .06m)),
        D("CANH-BI-DO", "Canh bí đỏ", "CANH", ("NL-BI-DO", .12m)),
        D("CA-RAN-SOT-CA", "Cá rán sốt cà chua", "MON-MAN", ("NL-CA-NUOC", .14m), ("NL-CA-CHUA", .05m)),
        D("THIT-BA-CHI-RANG", "Thịt ba chỉ rang", "MON-MAN", ("NL-BA-CHI", .1m)),
        D("BAU-LUOC", "Bầu luộc", "RAU", ("NL-BAU", .15m)),
        D("CANH-RAU-DEN", "Canh rau dền", "CANH", ("NL-RAU-DEN", .12m)),
        D("GA-LUOC-LA-CHANH", "Gà luộc lá chanh", "MON-MAN", ("NL-GA", .15m), ("NL-LA-CHANH", .005m)),
        D("CHA-LA-LOT", "Chả lá lốt", "MON-MAN", ("NL-THIT-BAM", .08m), ("NL-LA-LOT", .01m)),
        D("CAI-THAO-LUOC", "Cải thảo luộc", "RAU", ("NL-CAI-THAO", .15m)),
        D("CANH-MIEN-LONG-GA", "Canh miến lòng gà", "CANH", ("NL-MIEN", .02m), ("NL-GA", .03m)),
        D("VIT-OM-SAU", "Vịt om sấu", "MON-MAN", ("NL-VIT", .15m), ("NL-SAU", .02m)),
        D("CHA-CA-RAN", "Chả cá rán", "MON-MAN", ("NL-CHA-CA", .1m)),
        D("SU-HAO-XAO", "Su hào xào", "RAU", ("NL-SU-HAO", .15m)),
        D("CANH-CAI-BE", "Canh cải bẹ", "CANH", ("NL-CAI-BE", .12m)),
        D("BO-KHO-GUNG", "Bò kho gừng", "MON-MAN", ("NL-BO", .15m), ("NL-GUNG", .01m)),
        D("CAI-CHIP-LUOC", "Cải chíp luộc", "RAU", ("NL-CAI-CHIP", .15m)),
        D("CANH-XUONG-RAU-CU", "Canh xương rau củ", "CANH", ("NL-SUON", .05m), ("NL-CA-ROT", .03m), ("NL-KHOAI-TAY", .03m)),
        D("THIT-LON-XAO-LAN", "Thịt lợn xào lăn", "MON-MAN", ("NL-BA-CHI", .12m), ("NL-HANH-TAY", .03m)),
        D("CHA-QUE", "Chả quế", "MON-MAN", ("NL-CHA-LUA", .08m)),
        D("CANH-KHOAI-SO-XUONG", "Canh khoai sọ xương", "CANH", ("NL-KHOAI-SO", .1m), ("NL-SUON", .05m))
    ];

    public static IReadOnlyList<OperationalMenuDay> WeekDays { get; } =
    [
        Day(DayOfWeek.Monday,
            [RiceDishCode, "TRUNG-RAN-HANH", "RAU-MUONG-XAO-TOI", "CANH-BI-XANH"],
            [RiceDishCode, "THIT-KHO-TAU-TRUNG-CUT", "DAU-PHU-SOT-CA", "BAP-CAI-LUOC", "CANH-XUONG-KHOAI-TAY"],
            [RiceDishCode, "CA-THU-KHO-TO", "THIT-LON-RANG", "RAU-MUONG-LUOC", "CANH-CAI-NGOT"]),
        Day(DayOfWeek.Tuesday,
            [RiceDishCode, "THIT-LON-RANG-CHAY-CANH", "CAI-NGOT-XAO", "CANH-CAI-NAU-THIT"],
            [RiceDishCode, "SUON-NON-RIM", "CHA-LUA", "SU-SU-XAO-CA-ROT", "CANH-CUA-MONG-TOI"],
            [RiceDishCode, "GA-RANG-GUNG", "DAU-RAN-GION", "GIA-DO-XAO-MUOP", "CANH-BI-DO"]),
        Day(DayOfWeek.Wednesday,
            [RiceDishCode, "DAU-PHU-SOT-CA", "BAP-CAI-LUOC", "CANH-RAU-NGOT"],
            [RiceDishCode, "BO-XAO-HANH-TAY", "NEM-RAN", "RAU-CAI-LUOC", "CANH-CHUA-CA"],
            [RiceDishCode, "CA-RAN-SOT-CA", "THIT-BA-CHI-RANG", "BAU-LUOC", "CANH-RAU-DEN"]),
        Day(DayOfWeek.Thursday,
            [RiceDishCode, "TRUNG-LUOC-DAM-MAM", "DO-COVE-XAO", "CANH-MUOP-LAC"],
            [RiceDishCode, "THIT-LON-QUAY", "DAU-NHOI-THIT-SOT", "DO-COVE-XAO-THIT", "CANH-KHOAI-TAY-XUONG"],
            [RiceDishCode, "GA-LUOC-LA-CHANH", "CHA-LA-LOT", "CAI-THAO-LUOC", "CANH-MIEN-LONG-GA"]),
        Day(DayOfWeek.Friday,
            [RiceDishCode, "THIT-BAM-RANG-HANH", "SU-SU-XAO-TOI", "CANH-BAU-TOM"],
            [RiceDishCode, "TOM-RIM-BA-CHI", "TRUNG-CHIEN-NGAI-CUU", "RAU-MUONG-LUOC", "CANH-CA-CHUA-TRUNG"],
            [RiceDishCode, "VIT-OM-SAU", "CHA-CA-RAN", "SU-HAO-XAO", "CANH-CAI-BE"]),
        Day(DayOfWeek.Saturday,
            [RiceDishCode, "DAU-RAN-TAM-HANH", "CAI-NGOT-LUOC", "CANH-KHOAI-TAY-HAM"],
            [RiceDishCode, "THIT-CHAN-GIO-LUOC", "CA-KHO-RIENG", "BI-XANH-XAO-TOI", "CANH-MUOP-THIT"],
            [RiceDishCode, "BO-KHO-GUNG", "DAU-PHU-SOT-CA", "CAI-CHIP-LUOC", "CANH-XUONG-RAU-CU"]),
        Day(DayOfWeek.Sunday,
            [RiceDishCode, "GA-RANG-GUNG", "RAU-MUONG-XAO-TOI", "CANH-RAU-NGOT"],
            [RiceDishCode, "BO-XAO-LUC-LAC", "NEM-RAN", "RAU-LANG-LUOC", "CANH-CHUA-CA", "TRAI-CAY-TRANG-MIENG"],
            [RiceDishCode, "THIT-LON-XAO-LAN", "CHA-QUE", "BAP-CAI-LUOC", "CANH-KHOAI-SO-XUONG", "TRAI-CAY-TRANG-MIENG"])
    ];

    private static OperationalIngredient I(
        string code,
        string name,
        string group,
        string unitCode,
        decimal marketPrice,
        decimal minimumStock,
        decimal? monthlyQuota = null) =>
        new(code, name, group, unitCode, marketPrice, minimumStock, monthlyQuota);

    private static OperationalDish D(
        string code,
        string name,
        string categoryCode,
        params (string IngredientCode, decimal Quantity)[] recipe) =>
        new(code, name, categoryCode, recipe
            .Select(x => new OperationalRecipeLine(x.IngredientCode, x.Quantity))
            .ToList());

    private static OperationalMenuDay Day(
        DayOfWeek day,
        string[] breakfast,
        string[] lunch,
        string[] dinner) =>
        new(day,
        [
            new OperationalMenuMeal(BuoiAn.Sang, breakfast),
            new OperationalMenuMeal(BuoiAn.Trua, lunch),
            new OperationalMenuMeal(BuoiAn.Chieu, dinner)
        ]);
}
