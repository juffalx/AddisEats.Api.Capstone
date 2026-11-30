using AddisEats.Api.DTOs;
using AddisEats.Api.Models;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public class AuthController : ControllerBase
{
    private readonly PasswordService _passwordService;

    public AuthController(PasswordService passwordService)
    {
        _passwordService = passwordService;
    }

    [HttpPost("register")]
    public ActionResult Register(RegisterRequest request)
    {
        var user = new User
        {
            PhoneNumber = request.PhoneNumber,
            Role = UserRole.Customer
        };

        user.PasswordHash = _passwordService.HashPassword(
            user,
            request.Password
        );

        return StatusCode(201, new
        {
            user.PhoneNumber,
            user.Role
        });
    }
}