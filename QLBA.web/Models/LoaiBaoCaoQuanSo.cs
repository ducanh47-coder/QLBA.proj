using System.ComponentModel.DataAnnotations;

namespace QLBA.web.Models;

public enum LoaiBaoCaoQuanSo
{
    [Display(Name = "Thường xuyên")]
    ThuongXuyen = 1,

    [Display(Name = "Đột xuất")]
    DotXuat = 2
}
