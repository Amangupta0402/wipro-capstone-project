using System.ComponentModel.DataAnnotations;

namespace EventManagement.Shared.Dtos;

public class RegisterRequest
{
    [Required, StringLength(100)] public string FullName { get; set; } = string.Empty;
    [Required, EmailAddress, StringLength(256)] public string Email { get; set; } = string.Empty;
    [Required, StringLength(100, MinimumLength = 8)] public string Password { get; set; } = string.Empty;
    [Phone, StringLength(20)] public string? PhoneNumber { get; set; }
}

public class LoginRequest
{
    [Required, EmailAddress] public string Email { get; set; } = string.Empty;
    [Required] public string Password { get; set; } = string.Empty;
}

public class ForgotPasswordRequest
{
    [Required, EmailAddress] public string Email { get; set; } = string.Empty;
}

public class ResetPasswordRequest
{
    [Required, EmailAddress] public string Email { get; set; } = string.Empty;
    [Required] public string Token { get; set; } = string.Empty;
    [Required, StringLength(100, MinimumLength = 8)] public string NewPassword { get; set; } = string.Empty;
}

public class UpdateProfileRequest
{
    [Required, StringLength(100)] public string FullName { get; set; } = string.Empty;
    [Phone, StringLength(20)] public string? PhoneNumber { get; set; }
}

public class ChangeRoleRequest
{
    [Required] public string Role { get; set; } = string.Empty;
}

public class SetActiveRequest
{
    public bool IsActive { get; set; }
}

public record UserDto(Guid Id, string FullName, string Email, string? PhoneNumber, IReadOnlyList<string> Roles, bool IsActive);

public record AuthResponse(string Token, DateTime ExpiresUtc, UserDto User);

/// <summary>Generic message. DevToken is only populated in the Development environment.</summary>
public record MessageResponse(string Message, string? DevToken = null);
