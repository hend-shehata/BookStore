using BookStore.Api.DTOs;
using BookStore.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace BookStore.Api.Controllers;

[Route("api/profile")]
[Authorize]
[Tags("Profile")]
public class ProfileController(UserManager<ApplicationUser> users, IWebHostEnvironment env) : ApiControllerBase
{
    public static ProfileDto ToDto(ApplicationUser u, IList<string> roles) =>
        new(u.Id, u.FirstName, u.LastName, u.Email ?? "", u.PhoneNumber, u.Address, u.ImageUrl, roles);

    /// <summary>Current user's profile (header dropdown + Profile page).</summary>
    [HttpGet]
    public async Task<ActionResult<ProfileDto>> Get()
    {
        var user = await users.FindByIdAsync(UserId);
        if (user is null) return Unauthorized();
        return ToDto(user, await users.GetRolesAsync(user));
    }

    /// <summary>Update general information.</summary>
    [HttpPut]
    public async Task<ActionResult<ProfileDto>> Update(UpdateProfileRequest req)
    {
        var user = await users.FindByIdAsync(UserId);
        if (user is null) return Unauthorized();

        user.FirstName = req.FirstName.Trim();
        user.LastName = req.LastName.Trim();
        user.PhoneNumber = req.PhoneNumber;
        user.Address = req.Address;

        if (!string.IsNullOrWhiteSpace(req.Email) && !string.Equals(req.Email, user.Email, StringComparison.OrdinalIgnoreCase))
        {
            var e1 = await users.SetEmailAsync(user, req.Email);
            var e2 = await users.SetUserNameAsync(user, req.Email);
            if (!e1.Succeeded || !e2.Succeeded)
                return BadRequest(new ProblemDetails
                {
                    Title = "Could not update email.",
                    Detail = string.Join(" | ", e1.Errors.Concat(e2.Errors).Select(e => e.Description))
                });
        }

        var result = await users.UpdateAsync(user);
        if (!result.Succeeded)
            return BadRequest(new ProblemDetails { Title = "Update failed.", Detail = string.Join(" | ", result.Errors.Select(e => e.Description)) });

        return ToDto(user, await users.GetRolesAsync(user));
    }

    /// <summary>Change password.</summary>
    [HttpPut("password")]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest req)
    {
        var user = await users.FindByIdAsync(UserId);
        if (user is null) return Unauthorized();

        var result = await users.ChangePasswordAsync(user, req.CurrentPassword, req.NewPassword);
        if (!result.Succeeded)
            return BadRequest(new ProblemDetails { Title = "Password change failed.", Detail = string.Join(" | ", result.Errors.Select(e => e.Description)) });

        return NoContent();
    }

    /// <summary>Upload profile picture (jpg/png/webp, max 2 MB).</summary>
    [HttpPost("image")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<ProfileDto>> UploadImage(IFormFile file)
    {
        var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp" };
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (file.Length == 0 || file.Length > 2 * 1024 * 1024 || !allowed.Contains(ext))
            return BadRequest(new ProblemDetails { Title = "Invalid image. Use jpg/png/webp up to 2 MB." });

        var user = await users.FindByIdAsync(UserId);
        if (user is null) return Unauthorized();

        var folder = Path.Combine(env.WebRootPath ?? Path.Combine(env.ContentRootPath, "wwwroot"), "uploads");
        Directory.CreateDirectory(folder);
        var name = $"{Guid.NewGuid():N}{ext}";
        await using (var fs = System.IO.File.Create(Path.Combine(folder, name)))
            await file.CopyToAsync(fs);

        user.ImageUrl = $"/uploads/{name}";
        await users.UpdateAsync(user);
        return ToDto(user, await users.GetRolesAsync(user));
    }
}
