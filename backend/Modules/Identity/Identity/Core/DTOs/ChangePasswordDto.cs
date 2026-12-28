namespace Identity.Core.DTOs;

public sealed record ChangePasswordDto(string CurrentPassword, string NewPassword);
