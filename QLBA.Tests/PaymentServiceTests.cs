using Microsoft.EntityFrameworkCore;
using QLBA.web.Data;
using QLBA.web.Models;
using QLBA.web.Services;

namespace QLBA.Tests;

public class PaymentServiceTests
{
    [Fact]
    public async Task CreateMonthlyPayment_Calculates_Required_Amount_From_Days_In_Month()
    {
        await using var context = CreateContext();
        var person = await SeedPersonAsync(context, pays: true, dailyAmount: 72_000m);
        var service = new PaymentService(context);

        var payment = await service.CreateMonthlyPaymentAsync(
            person.Id,
            2026,
            9,
            new DateOnly(2026, 9, 1),
            amountPaid: 2_160_000m,
            note: "Đóng đầu tháng");

        Assert.Equal(30, payment.SoNgayTinhPhi);
        Assert.Equal(72_000m, payment.MucDongNgay);
        Assert.Equal(2_160_000m, payment.SoTienPhaiDong);
        Assert.Equal(2_160_000m, payment.SoTienDaDong);
    }

    [Fact]
    public async Task CreateMonthlyPayment_Rejects_Person_Who_Does_Not_Pay()
    {
        await using var context = CreateContext();
        var person = await SeedPersonAsync(context, pays: false, dailyAmount: 72_000m);
        var service = new PaymentService(context);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.CreateMonthlyPaymentAsync(
                person.Id,
                2026,
                9,
                new DateOnly(2026, 9, 1),
                amountPaid: 2_160_000m,
                note: null));
    }

    [Fact]
    public async Task CalculateRefund_Returns_Entitled_Amount_For_Five_Day_Cut()
    {
        await using var context = CreateContext();
        var person = await SeedPersonAsync(context, pays: true, dailyAmount: 101_000m);
        await CutMealsAsync(context, person.Id, new DateOnly(2026, 9, 1), 5);
        var service = new PaymentService(context);

        var result = await service.CalculateRefundAsync(person.Id, 2026, 9);

        Assert.Equal(505_000m, result.TotalAmount);
    }

    [Fact]
    public async Task CalculateRefund_Returns_Base_Amount_For_Nine_Day_Cut()
    {
        await using var context = CreateContext();
        var person = await SeedPersonAsync(context, pays: true, dailyAmount: 101_000m);
        await CutMealsAsync(context, person.Id, new DateOnly(2026, 9, 1), 9);
        var service = new PaymentService(context);

        var result = await service.CalculateRefundAsync(person.Id, 2026, 9);

        Assert.Equal(648_000m, result.TotalAmount);
    }

    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"QLBA-{Guid.NewGuid():N}")
            .Options;

        return new ApplicationDbContext(options);
    }

    private static async Task<QuanNhan> SeedPersonAsync(
        ApplicationDbContext context,
        bool pays,
        decimal dailyAmount)
    {
        var unit = new DonVi
        {
            MaDonVi = $"DV-{Guid.NewGuid():N}",
            TenDonVi = "Đơn vị thử nghiệm",
            CapDonVi = "Đơn vị"
        };
        var standard = new TieuChuanAn
        {
            MaTieuChuan = $"TC-{Guid.NewGuid():N}",
            TenTieuChuan = "Tiêu chuẩn thử nghiệm",
            MucTienNgay = dailyAmount,
            MucDongCoBanNgay = 72_000m,
            HieuLucTu = new DateOnly(2026, 1, 1)
        };
        var person = new QuanNhan
        {
            MaQuanNhan = $"QN-{Guid.NewGuid():N}",
            HoTen = "Quân nhân thử nghiệm",
            DonVi = unit,
            LoaiDoiTuong = pays
                ? LoaiDoiTuongAn.HocVienSiQuan
                : LoaiDoiTuongAn.HaSiQuan,
            TieuChuanAn = standard,
            DangDongTien = pays,
            IsActive = true,
            NgayVaoDonVi = new DateOnly(2026, 1, 1)
        };

        context.QuanNhans.Add(person);
        await context.SaveChangesAsync();
        return person;
    }

    private static async Task CutMealsAsync(
        ApplicationDbContext context,
        int personId,
        DateOnly startDate,
        int numberOfDays)
    {
        var timeProvider = new FixedTimeProvider(
            new DateTimeOffset(2026, 11, 27, 12, 0, 0, TimeSpan.Zero));
        var attendanceService = new MealAttendanceService(context, timeProvider);
        var month = await attendanceService.InitializeMonthAsync(2026, 9, "admin");

        await attendanceService.QuickMarkAsync(
            new QuickMarkMealRequest(
                month.Id,
                personId,
                startDate,
                startDate.AddDays(numberOfDays - 1),
                Breakfast: true,
                Lunch: true,
                Dinner: true,
                CoAn: false,
                Reason: "Cắt cơm thử nghiệm",
                Reporter: new ReporterSnapshot(
                    "Quản lý bếp",
                    "Đại úy",
                    "Quản lý bếp",
                    "Trung tâm")),
            scopedDonViId: null);
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
