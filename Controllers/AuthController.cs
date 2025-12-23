using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NotesApi.Data;
using NotesApi.Dtos;
using NotesApi.Models;
using NotesApi.Services;

namespace NotesApi.Controllers;

[ApiController]
[Route("")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly JwtService _jwt;
    private readonly PasswordHasher<AppUser> _hasher = new();

    public AuthController(AppDbContext db, JwtService jwt)
    {
        _db = db;
        _jwt = jwt;
    }

    
   [HttpPost("register")]
public async Task<IActionResult> Register([FromBody] RegisterRequest req)
{
    var email = (req.Email ?? "").Trim().ToLowerInvariant();
    if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(req.Password))
        return BadRequest();

    var existing = await _db.Users
        .Include(u => u.Notes)
        .FirstOrDefaultAsync(u => u.Email == email);

    if (existing != null)
    {
        
        _db.Notes.RemoveRange(existing.Notes);

        
        existing.PasswordHash = _hasher.HashPassword(existing, req.Password);

        await _db.SaveChangesAsync();

        
        return Ok("ok");
    }

    var user = new AppUser { Email = email };
    user.PasswordHash = _hasher.HashPassword(user, req.Password);

    _db.Users.Add(user);
    await _db.SaveChangesAsync();

    return Ok("ok");
}


    
    
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest req)
    {
        var email = (req.Email ?? "").Trim().ToLowerInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email);
        if (user is null)
            return Unauthorized();

        var vr = _hasher.VerifyHashedPassword(user, user.PasswordHash, req.Password ?? "");
        if (vr == PasswordVerificationResult.Failed)
            return Unauthorized();

        var token = _jwt.CreateToken(user);

        
        return new JsonResult(token);
    }
}
