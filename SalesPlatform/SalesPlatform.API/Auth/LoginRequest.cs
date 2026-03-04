namespace SalesPlatform.API.Auth;

public record LoginRequest(
    string Email,
    string Password
);