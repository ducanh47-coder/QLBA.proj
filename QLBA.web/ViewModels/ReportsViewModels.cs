using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using QLBA.web.Models;

namespace QLBA.web.ViewModels;

public class PersonnelReportViewModel
{
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    public int? DonViId { get; set; }
    public IReadOnlyList<SelectListItem> UnitOptions { get; set; } = [];
    public IReadOnlyList<PersonnelReportRowViewModel> Rows { get; set; } = [];
    public int TotalPersonnel { get; set; }
    public int TotalBreakfast { get; set; }
    public int TotalLunch { get; set; }
    public int TotalDinner { get; set; }
}

public class PersonnelReportRowViewModel
{
    public string TenDonVi { get; set; } = string.Empty;
    public int TongQuanSo { get; set; }
    public int HaSiQuan { get; set; }
    public int HocVienSiQuan { get; set; }
    public int SiQuan { get; set; }
    public int QuanNhanChuyenNghiep { get; set; }
    public int Khac { get; set; }
    public int SuatSang { get; set; }
    public int SuatTrua { get; set; }
    public int SuatChieu { get; set; }
    public DateTime CapNhatLuc { get; set; }
}

public class SubmitPersonnelReportViewModel
{
    [Display(Name = "Ngày báo cáo")]
    public DateOnly Date { get; set; }

    [Display(Name = "Loại báo cáo")]
    public LoaiBaoCaoQuanSo ReportType { get; set; } = LoaiBaoCaoQuanSo.ThuongXuyen;

    [Range(1, int.MaxValue, ErrorMessage = "Chọn đơn vị.")]
    [Display(Name = "Đơn vị")]
    public int DonViId { get; set; }

    [Range(0, 10_000)]
    [Display(Name = "Tổng quân số")]
    public int TongQuanSo { get; set; }

    [Range(0, 10_000)]
    [Display(Name = "Số hạ sĩ quan")]
    public int SoHaSiQuan { get; set; }

    [Range(0, 10_000)]
    [Display(Name = "Số học viên sĩ quan")]
    public int SoHocVienSiQuan { get; set; }

    [Range(0, 10_000)]
    [Display(Name = "Số sĩ quan")]
    public int SoSiQuan { get; set; }

    [Range(0, 10_000)]
    [Display(Name = "Số quân nhân chuyên nghiệp")]
    public int SoQuanNhanChuyenNghiep { get; set; }

    [Range(0, 10_000)]
    [Display(Name = "Số khác")]
    public int SoKhac { get; set; }

    [Range(0, 10_000)]
    [Display(Name = "Số suất sáng")]
    public int SoSuatSang { get; set; }

    [Range(0, 10_000)]
    [Display(Name = "Số suất trưa")]
    public int SoSuatTrua { get; set; }

    [Range(0, 10_000)]
    [Display(Name = "Số suất chiều")]
    public int SoSuatChieu { get; set; }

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
    [Display(Name = "Đơn vị người báo cáo")]
    public string ReporterDonVi { get; set; } = string.Empty;

    [StringLength(300)]
    [Display(Name = "Ghi chú")]
    public string? Note { get; set; }

    public IReadOnlyList<SelectListItem> UnitOptions { get; set; } = [];
}

public class FinanceReportViewModel
{
    public int Year { get; set; }
    public int Month { get; set; }
    public decimal PaidRevenue { get; set; }
    public decimal RefundTotal { get; set; }
    public decimal PendingExpenseTotal { get; set; }
    public decimal Difference { get; set; }
    public bool IsWithinTolerance => Math.Abs(Difference) <= 1_000m;
}
