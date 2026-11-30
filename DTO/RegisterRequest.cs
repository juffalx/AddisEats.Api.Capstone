namespace AddisEats.Api.DTOs;

public record RegisterRequest(
    string PhoneNumber,
    string Password
);