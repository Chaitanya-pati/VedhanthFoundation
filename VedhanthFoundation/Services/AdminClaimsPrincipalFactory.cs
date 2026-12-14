using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using VedhanthFoundation.Models.Entities;

namespace VedhanthFoundation.Services;

/// <summary>Adds one permission claim per role grant so policies stay declarative.</summary>
public class AdminClaimsPrincipalFactory : UserClaimsPrincipalFactory<ApplicationUser, IdentityRole<Guid>>
{
    public AdminClaimsPrincipalFactory(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole<Guid>> roleManager,
        IOptions<IdentityOptions> options)
        : base(userManager, roleManager, options)
    {
    }

    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(ApplicationUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        var roles = await UserManager.GetRolesAsync(user);
        foreach (var role in roles)
        {
            if (AdminRoles.Permissions.TryGetValue(role, out var permissions))
            {
                foreach (var permission in permissions)
                {
                    identity.AddClaim(new Claim("permission", permission));
                }
            }
        }
        identity.AddClaim(new Claim("role", string.Join(", ", roles)));
        return identity;
    }
}
