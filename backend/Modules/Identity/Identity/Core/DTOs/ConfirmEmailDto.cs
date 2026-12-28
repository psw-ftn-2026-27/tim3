namespace Identity.Core.DTOs;

public sealed record ConfirmEmailDto(Guid UserId, string Token);
