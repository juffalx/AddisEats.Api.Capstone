using AddisEats.Data;
using AddisEats.Api.DTOs;
using AddisEats.Api.Models;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;


namespace AddisEats.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public class AuthController : ControllerBase
{
    private readonly PasswordService _passwordService;

    private readonly JwtService _jwtService;

    public AuthController(
        PasswordService passwordService,
        JwtService jwtService)
    {
        _passwordService = passwordService;
        _jwtService = jwtService;
    }
    [AllowAnonymous]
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
        var existing = Seed.allUsers.FirstOrDefault(u => u.PhoneNumber == request.PhoneNumber);
        if (existing != null)
        {
            existing.PasswordHash = user.PasswordHash;
            user = existing;
        }
        else
        {
            Seed.allUsers.Add(user);
        }
        return StatusCode(201, new
        {
            user.PhoneNumber,
            user.Role
        });
    }
    [AllowAnonymous]
    [HttpPost("login")]
    public ActionResult Login(LoginRequest request)
    {
        var user = Seed.allUsers.FirstOrDefault(
            u => u.PhoneNumber == request.PhoneNumber
        );

        if (user == null)
            return Unauthorized("Invalid phone number or password");

        var isValid = _passwordService.VerifyPassword(
            user,
            request.Password
        );

        if (!isValid)
            return Unauthorized("Invalid phone number or password");

        var accessToken = _jwtService.GenerateAccessToken(user);

        return Ok(new
        {
            accessToken,
            tokenType = "Bearer",
            expiresIn = 900
        });
    }
}