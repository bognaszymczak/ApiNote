namespace NotesApi.Dtos;


public record CreateNoteRequest(string Content);


public record UpdateNoteRequest(int Id, string Content);


public record NoteResponse(int Id, string Content);
