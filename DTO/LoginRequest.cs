using AddisEats.Api.Validations;

namespace AddisEats.Api.DTOs;

public record LoginRequest(
    [EthiopianMobile]
    string PhoneNumber,
    string Password
);