using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using QLBA.web.Models;

namespace QLBA.web.Services;

public sealed class ApplicationUserClaimsPrincipalFactory
    : UserClaimsPrincipalFactory<ApplicationUser, IdentityRole>
{
    public ApplicationUserClaimsPrincipalFactory(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        IOptions<IdentityOptions> optionsAccessor)
        : base(userManager, roleManager, optionsAccessor)
    {
    }

    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(ApplicationUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);

        identity.AddClaim(new Claim(ClaimTypes.GivenName, user.HoTen));

        if (user.DonViId.HasValue)
        {
            identity.AddClaim(new Claim(
                AppClaimTypes.DonViId,
                user.DonViId.Value.ToString(CultureInfo.InvariantCulture)));
        }

        if (!string.IsNullOrWhiteSpace(user.CapBac))
        {
            identity.AddClaim(new Claim(AppClaimTypes.CapBac, user.CapBac));
        }

        if (!string.IsNullOrWhiteSpace(user.ChucVu))
        {
            identity.AddClaim(new Claim(AppClaimTypes.ChucVu, user.ChucVu));
        }

        return identity;
    }
}
