using System.ComponentModel.DataAnnotations;

namespace QLBA.web.Models;

public enum LoaiDoiTuongAn
{
    [Display(Name = "Hạ sĩ quan")]
    HaSiQuan = 1,

    [Display(Name = "Học viên sĩ quan")]
    HocVienSiQuan = 2,

    [Display(Name = "Sĩ quan")]
    SiQuan = 3,

    [Display(Name = "Quân nhân chuyên nghiệp")]
    QuanNhanChuyenNghiep = 4,

    [Display(Name = "Khác")]
    Khac = 5
}
