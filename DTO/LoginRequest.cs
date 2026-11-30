namespace AddisEats.Api.DTOs;

public record LoginRequest(
    string PhoneNumber,
    string Password
);