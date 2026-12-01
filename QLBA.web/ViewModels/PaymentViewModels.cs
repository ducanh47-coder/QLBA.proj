using System.ComponentModel.DataAnnotations;
using QLBA.web.Models;
using QLBA.web.Services;

namespace QLBA.web.ViewModels;

public class PaymentIndexViewModel
{
    public int Year { get; set; }
    public int Month { get; set; }
    public bool CanManage { get; set; }
    public IReadOnlyList<PaymentRowViewModel> Rows { get; set; } = [];
}

public class PaymentRowViewModel
{
    public QuanNhan Person { get; set; } = new();
    public int? PaymentId { get; set; }
    public decimal RequiredAmount { get; set; }
    public decimal? PaidAmount { get; set; }
    public decimal RefundAmount { get; set; }
    public bool DaKetSo { get; set; }
    public DateOnly? NgayKetSo { get; set; }
    public bool CanSettle { get; set; }
    public string Status { get; set; } = string.Empty;
}

public class PaymentCreateViewModel
{
    public int PersonId { get; set; }
    public string PersonName { get; set; } = string.Empty;
    public int Year { get; set; }
    public int Month { get; set; }

    [Display(Name = "Số tiền phải đóng")]
    public decimal RequiredAmount { get; set; }

    [Range(0, 100_000_000)]
    [Display(Name = "Số tiền đã đóng")]
    public decimal AmountPaid { get; set; }

    [Display(Name = "Ngày đóng")]
    public DateOnly PaymentDate { get; set; }

    [StringLength(300)]
    [Display(Name = "Ghi chú")]
    public string? Note { get; set; }
}

public class RefundDetailsViewModel
{
    public QuanNhan Person { get; set; } = new();
    public int Year { get; set; }
    public int Month { get; set; }
    public RefundResult Result { get; set; } = new(0m, []);
}
