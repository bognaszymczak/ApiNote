using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NotesApi.Data;
using NotesApi.Dtos;
using NotesApi.Models;

namespace NotesApi.Controllers;

[ApiController]
[Route("notes")]
[Authorize]
public class NotesController : ControllerBase
{
    private readonly AppDbContext _db;

    public NotesController(AppDbContext db)
    {
        _db = db;
    }

    private int GetUserId()
    {
        var idStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(idStr, out var id) ? id : 0;
    }

    
    [HttpGet]
    public async Task<ActionResult<List<NoteResponse>>> GetMyNotes()
    {
        var userId = GetUserId();

        var notes = await _db.Notes
            .Where(n => n.UserId == userId)
            .OrderBy(n => n.Id)
            .Select(n => new NoteResponse(n.Id, n.Content))
            .ToListAsync();

        return Ok(notes);
    }

    
    [HttpPost]
    public async Task<ActionResult<NoteResponse>> Create([FromBody] CreateNoteRequest req)
    {
        var userId = GetUserId();
        if (string.IsNullOrWhiteSpace(req.Content))
            return BadRequest();

        var note = new Note
        {
            Content = req.Content,
            UserId = userId
        };

        _db.Notes.Add(note);
        await _db.SaveChangesAsync();

        var response = new NoteResponse(note.Id, note.Content);
        return Created($"/notes/{note.Id}", response);
    }

    
    
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateNoteRequest req)
    {
        var userId = GetUserId();
        if (id != req.Id)
            return BadRequest();

        var note = await _db.Notes.FirstOrDefaultAsync(n => n.Id == id);
        if (note is null)
            return NotFound();

        if (note.UserId != userId)
            return Forbid(); 

        note.Content = req.Content;
        await _db.SaveChangesAsync();

        return NoContent(); 
    }

    
    
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var userId = GetUserId();

        var note = await _db.Notes.FirstOrDefaultAsync(n => n.Id == id);
        if (note is null)
            return NotFound();

        if (note.UserId != userId)
            return Forbid();

        _db.Notes.Remove(note);
        await _db.SaveChangesAsync();

        return NoContent(); 
    }
}
