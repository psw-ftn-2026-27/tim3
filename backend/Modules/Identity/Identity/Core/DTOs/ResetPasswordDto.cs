namespace Identity.Core.DTOs;

public sealed record ResetPasswordDto(Guid UserId, string Token, string NewPassword);
