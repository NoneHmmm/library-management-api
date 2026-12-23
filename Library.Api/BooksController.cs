using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Library.Api;

[ApiController, Route("api/books")]
public class BooksController(LibraryDb db) : ControllerBase
{
    [HttpGet]
    public Task<PageResult<Book>> List([FromQuery] ListQuery query, CancellationToken ct)
    {
        var books = db.Books.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var text = query.Search.Trim().ToLowerInvariant();
            books = books.Where(b => b.Title.ToLower().Contains(text) ||
                b.Author.ToLower().Contains(text) || b.Isbn.ToLower().Contains(text));
        }
        return query.Read(books.OrderBy(b => b.Id), ct);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Book>> Get(int id, CancellationToken ct)
    {
        var book = await db.Books.FindAsync([id], ct);
        return book is null ? NotFound() : book;
    }

    [HttpPost]
    public async Task<ActionResult<Book>> Create(BookInput input, CancellationToken ct)
    {
        var book = new Book();
        book.Update(input);
        db.Books.Add(book);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Get), new { book.Id }, book);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<Book>> Update(int id, BookInput input, CancellationToken ct)
    {
        var book = await db.Books.FindAsync([id], ct);
        if (book is null) return NotFound();
        book.Update(input);
        await db.SaveChangesAsync(ct);
        return book;
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var book = await db.Books.FindAsync([id], ct);
        if (book is null) return NotFound();
        db.Books.Remove(book);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }
}
