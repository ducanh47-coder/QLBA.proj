using Microsoft.EntityFrameworkCore;
using QLBA.web.Data;
using QLBA.web.Models;

namespace QLBA.web.Services;

public sealed class PermissionService
{
    private readonly ApplicationDbContext _context;

    public PermissionService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlySet<string>> GetPermissionsForRolesAsync(
        IEnumerable<string> roleNames,
        CancellationToken cancellationToken = default)
    {
        var roles = roleNames
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        var stored = await _context.QuyenVaiTros
            .AsNoTracking()
            .Where(x => roles.Contains(x.RoleName))
            .ToListAsync(cancellationToken);

        if (stored.Count == 0)
        {
            return roles
                .SelectMany(role => AppPermissions.DefaultsByRole.GetValueOrDefault(role)
                    ?? new HashSet<string>())
                .ToHashSet(StringComparer.Ordinal);
        }

        return stored
            .Where(x => x.IsEnabled)
            .Select(x => x.PermissionCode)
            .ToHashSet(StringComparer.Ordinal);
    }

    public async Task SetRolePermissionAsync(
        string roleName,
        string permissionCode,
        bool enabled,
        string? updatedByUserId = null,
        CancellationToken cancellationToken = default)
    {
        if (!AppRoles.All.Contains(roleName, StringComparer.Ordinal))
        {
            throw new ArgumentException("Nhóm tài khoản không hợp lệ.", nameof(roleName));
        }

        if (!AppPermissions.Definitions.Any(x => x.Code == permissionCode))
        {
            throw new ArgumentException("Quyền chức năng không hợp lệ.", nameof(permissionCode));
        }

        if (enabled
            && permissionCode == AppPermissions.SystemManage
            && roleName != AppRoles.QuanTri)
        {
            throw new InvalidOperationException(
                "Chỉ nhóm Quản trị hệ thống được sử dụng chức năng quản trị hệ thống.");
        }

        var entry = await _context.QuyenVaiTros.SingleOrDefaultAsync(
            x => x.RoleName == roleName && x.PermissionCode == permissionCode,
            cancellationToken);

        if (entry is null)
        {
            entry = new QuyenVaiTro
            {
                RoleName = roleName,
                PermissionCode = permissionCode
            };
            _context.QuyenVaiTros.Add(entry);
        }

        entry.IsEnabled = enabled;
        entry.UpdatedAt = DateTime.UtcNow;
        entry.UpdatedByUserId = updatedByUserId;
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task EnsureDefaultsAsync(CancellationToken cancellationToken = default)
    {
        var existing = await _context.QuyenVaiTros
            .Select(x => new { x.RoleName, x.PermissionCode })
            .ToListAsync(cancellationToken);
        var existingKeys = existing
            .Select(x => (x.RoleName, x.PermissionCode))
            .ToHashSet();

        foreach (var role in AppRoles.All)
        {
            var defaults = AppPermissions.DefaultsByRole.GetValueOrDefault(role)
                ?? new HashSet<string>();

            foreach (var permission in AppPermissions.Definitions)
            {
                if (existingKeys.Contains((role, permission.Code)))
                {
                    continue;
                }

                _context.QuyenVaiTros.Add(new QuyenVaiTro
                {
                    RoleName = role,
                    PermissionCode = permission.Code,
                    IsEnabled = defaults.Contains(permission.Code)
                });
            }
        }

        await _context.SaveChangesAsync(cancellationToken);
    }
}
