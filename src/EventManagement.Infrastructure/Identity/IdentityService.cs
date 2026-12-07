using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using EventManagement.Application.Common;
using EventManagement.Application.Interfaces;
using EventManagement.Infrastructure.Persistence;
using EventManagement.Shared;
using EventManagement.Shared.Dtos;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace EventManagement.Infrastructure.Identity;

public class IdentityService(
    UserManager<ApplicationUser> userManager,
    AppDbContext db,
    IOptions<JwtSettings> jwtOptions,
    IEmailService email,
    IConfiguration configuration) : IIdentityService
{
    private readonly JwtSettings _jwt = jwtOptions.Value;

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        var emailAddress = request.Email.Trim();
        if (await userManager.FindByEmailAsync(emailAddress) is not null)
            throw new ConflictException("An account with this email already exists.");

        var user = new ApplicationUser
        {
            UserName = emailAddress,
            Email = emailAddress,
            FullName = request.FullName.Trim(),
            PhoneNumber = request.PhoneNumber?.Trim()
        };

        ThrowIfFailed(await userManager.CreateAsync(user, request.Password));
        // Self-registration always creates a Participant. Admins promote users to Organiser/Admin.
        ThrowIfFailed(await userManager.AddToRoleAsync(user, Roles.Participant));

        var roles = await userManager.GetRolesAsync(user);
        return CreateToken(user, roles.ToList());
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null || !user.IsActive) throw new AuthenticationFailedException();

        if (await userManager.IsLockedOutAsync(user))
            throw new AuthenticationFailedException("Account temporarily locked after repeated failed sign-ins. Try again later.");

        if (!await userManager.CheckPasswordAsync(user, request.Password))
        {
            await userManager.AccessFailedAsync(user);
            throw new AuthenticationFailedException();
        }

        await userManager.ResetAccessFailedCountAsync(user);
        var roles = await userManager.GetRolesAsync(user);
        return CreateToken(user, roles.ToList());
    }

    public async Task<string?> ForgotPasswordAsync(string emailAddress, CancellationToken ct = default)
    {
        var user = await userManager.FindByEmailAsync(emailAddress.Trim());
        if (user is null || !user.IsActive) return null;

        var token = await userManager.GeneratePasswordResetTokenAsync(user);
        var baseUrl = (configuration["App:PublicUrl"] ?? string.Empty).TrimEnd('/');
        var link = $"{baseUrl}/reset-password?email={Uri.EscapeDataString(user.Email!)}&token={Uri.EscapeDataString(token)}";

        await email.SendAsync(user.Email!, "XYZ Events - Reset your password",
            $"Hello {user.FullName}, use this link to reset your password: {link}", ct);
        return token;
    }

    public async Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken ct = default)
    {
        var user = await userManager.FindByEmailAsync(request.Email.Trim())
                   ?? throw new BusinessRuleException("Invalid or expired reset request.");
        ThrowIfFailed(await userManager.ResetPasswordAsync(user, request.Token, request.NewPassword));
    }

    public async Task<UserDto> GetUserAsync(Guid id, CancellationToken ct = default)
    {
        var users = await LoadUsersAsync(db.Users.Where(u => u.Id == id), ct);
        return users.FirstOrDefault() ?? throw new NotFoundException("User not found.");
    }

    public async Task<UserDto> UpdateProfileAsync(Guid id, UpdateProfileRequest request, CancellationToken ct = default)
    {
        var user = await userManager.FindByIdAsync(id.ToString()) ?? throw new NotFoundException("User not found.");
        user.FullName = request.FullName.Trim();
        user.PhoneNumber = request.PhoneNumber?.Trim();
        ThrowIfFailed(await userManager.UpdateAsync(user));
        return await GetUserAsync(id, ct);
    }

    public Task<IReadOnlyList<UserDto>> GetUsersAsync(CancellationToken ct = default) => LoadUsersAsync(db.Users, ct);

    public async Task<IReadOnlyDictionary<Guid, UserDto>> GetUsersByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default)
    {
        if (ids.Count == 0) return new Dictionary<Guid, UserDto>();
        var list = ids.ToList();
        var users = await LoadUsersAsync(db.Users.Where(u => list.Contains(u.Id)), ct);
        return users.ToDictionary(u => u.Id);
    }

    public Task<int> CountUsersAsync(CancellationToken ct = default) => db.Users.CountAsync(ct);

    public async Task SetRoleAsync(Guid userId, string role, Guid actingUserId, CancellationToken ct = default)
    {
        if (!Roles.All.Contains(role)) throw new BusinessRuleException("Unknown role.");
        if (userId == actingUserId) throw new BusinessRuleException("You cannot change your own role.");

        var user = await userManager.FindByIdAsync(userId.ToString()) ?? throw new NotFoundException("User not found.");
        var current = await userManager.GetRolesAsync(user);
        ThrowIfFailed(await userManager.RemoveFromRolesAsync(user, current));
        ThrowIfFailed(await userManager.AddToRoleAsync(user, role));
    }

    public async Task SetActiveAsync(Guid userId, bool isActive, Guid actingUserId, CancellationToken ct = default)
    {
        if (userId == actingUserId) throw new BusinessRuleException("You cannot deactivate your own account.");
        var user = await userManager.FindByIdAsync(userId.ToString()) ?? throw new NotFoundException("User not found.");
        user.IsActive = isActive;
        ThrowIfFailed(await userManager.UpdateAsync(user));
    }

    // ---------- helpers ----------
    private AuthResponse CreateToken(ApplicationUser user, List<string> roles)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
            new("name", user.FullName),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };
        claims.AddRange(roles.Select(r => new Claim("role", r)));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.Key));
        var expires = DateTime.UtcNow.AddMinutes(_jwt.ExpiryMinutes);
        var token = new JwtSecurityToken(
            issuer: _jwt.Issuer,
            audience: _jwt.Audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: expires,
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        return new AuthResponse(new JwtSecurityTokenHandler().WriteToken(token), expires, ToDto(user, roles));
    }

    private async Task<IReadOnlyList<UserDto>> LoadUsersAsync(IQueryable<ApplicationUser> query, CancellationToken ct)
    {
        var users = await query.AsNoTracking().OrderBy(u => u.FullName).ToListAsync(ct);
        var ids = users.Select(u => u.Id).ToList();

        var roleRows = await (from ur in db.UserRoles
                              join r in db.Roles on ur.RoleId equals r.Id
                              where ids.Contains(ur.UserId)
                              select new { ur.UserId, RoleName = r.Name }).ToListAsync(ct);

        var map = roleRows.GroupBy(x => x.UserId)
            .ToDictionary(g => g.Key, g => g.Select(x => x.RoleName ?? string.Empty).ToList());

        return users.Select(u => ToDto(u, map.TryGetValue(u.Id, out var rs) ? rs : [])).ToList();
    }

    private static UserDto ToDto(ApplicationUser u, List<string> roles) =>
        new(u.Id, u.FullName, u.Email ?? string.Empty, u.PhoneNumber, roles, u.IsActive);

    private static void ThrowIfFailed(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new BusinessRuleException(string.Join(" ", result.Errors.Select(e => e.Description)));
    }
}
