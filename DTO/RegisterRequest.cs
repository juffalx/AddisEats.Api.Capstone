using AddisEats.Api.Validations;

namespace AddisEats.Api.DTOs;

public record RegisterRequest(
    [EthiopianMobile]
    string PhoneNumber,
    string Password
);