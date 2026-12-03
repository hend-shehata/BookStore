using BookStore.Api.Data;
using BookStore.Api.DTOs;
using BookStore.Api.Models;
using Microsoft.AspNetCore.Mvc;

namespace BookStore.Api.Controllers;

[Route("api/contact")]
[Tags("Contact")]
public class ContactController(AppDbContext db) : ApiControllerBase
{
    /// <summary>Contact us form.</summary>
    [HttpPost]
    public async Task<IActionResult> Send(ContactRequest req)
    {
        db.ContactMessages.Add(new ContactMessage
        {
            Name = req.Name, Email = req.Email, Subject = req.Subject, Message = req.Message
        });
        await db.SaveChangesAsync();
        return Accepted(new { message = "Thanks! We received your message." });
    }
}
