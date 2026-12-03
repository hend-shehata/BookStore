using BookStore.Api.Data;
using BookStore.Api.DTOs;
using BookStore.Api.Models;
using BookStore.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace BookStore.Api.Controllers;

[Route("api/auth")]
[Tags("Auth")]
public class AuthController(UserManager<ApplicationUser> users, TokenService tokens) : ApiControllerBase
{
    /// <summary>Create a new customer account (Sign Up page).</summary>
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest req)
    {
        if (!req.AgreeTerms)
            return BadRequest(new ProblemDetails { Title = "You must agree to the Terms & Conditions." });

        var user = new ApplicationUser
        {
            UserName = req.Email, Email = req.Email,
            FirstName = req.FirstName.Trim(), LastName = req.LastName.Trim()
        };

        var result = await users.CreateAsync(user, req.Password);
        if (!result.Succeeded)
            return BadRequest(new ProblemDetails
            {
                Title = "Registration failed.",
                Detail = string.Join(" | ", result.Errors.Select(e => e.Description))
            });

        await users.AddToRoleAsync(user, DbSeeder.UserRole);
        return Ok(await BuildResponse(user));
    }

    /// <summary>Log in and receive a JWT (Login page).</summary>
    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest req)
    {
        var user = await users.FindByEmailAsync(req.Email);
        if (user is null || !await users.CheckPasswordAsync(user, req.Password))
            return Unauthorized(new ProblemDetails { Title = "Invalid email or password." });

        return Ok(await BuildResponse(user));
    }

    private async Task<AuthResponse> BuildResponse(ApplicationUser user)
    {
        var (token, expires) = await tokens.CreateAsync(user);
        var roles = await users.GetRolesAsync(user);
        return new AuthResponse(token, expires, ProfileController.ToDto(user, roles));
    }
}
