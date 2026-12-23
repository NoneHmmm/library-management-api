using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Library.Api;

[ApiController, Route("api/readers")]
public class ReadersController(LibraryDb db) : ControllerBase
{
    [HttpGet]
    public Task<PageResult<Reader>> List([FromQuery] ListQuery query, CancellationToken ct)
    {
        var readers = db.Readers.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var text = query.Search.Trim().ToLowerInvariant();
            readers = readers.Where(r => r.Name.ToLower().Contains(text) || r.Email.Contains(text));
        }
        return query.Read(readers.OrderBy(r => r.Id), ct);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Reader>> Get(int id, CancellationToken ct)
    {
        var reader = await db.Readers.FindAsync([id], ct);
        return reader is null ? NotFound() : reader;
    }

    [HttpPost]
    public async Task<ActionResult<Reader>> Create(ReaderInput input, CancellationToken ct)
    {
        var reader = new Reader();
        reader.Update(input);
        db.Readers.Add(reader);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Get), new { reader.Id }, reader);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<Reader>> Update(int id, ReaderInput input, CancellationToken ct)
    {
        var reader = await db.Readers.FindAsync([id], ct);
        if (reader is null) return NotFound();
        reader.Update(input);
        await db.SaveChangesAsync(ct);
        return reader;
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var reader = await db.Readers.FindAsync([id], ct);
        if (reader is null) return NotFound();
        db.Readers.Remove(reader);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }
}
