namespace QLBA.web.Models;

public class SystemInfoViewModel
{
    public int UserCount { get; set; }
    public IReadOnlyList<DonVi> Units { get; set; } = [];
    public IReadOnlyList<string> Roles { get; set; } = [];
}
