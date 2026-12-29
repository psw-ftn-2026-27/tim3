namespace Identity.Core.SessionManagement;

// Never returned from a controller as it is: the refresh token leaves the server only in a cookie.
public sealed record SessionTokens(string AccessToken, string RefreshToken, DateTime RefreshTokenExpiresAt);
