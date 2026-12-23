using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Library.Api;

[ApiController, Route("api/loans")]
public class LoansController(LibraryDb db) : ControllerBase
{
    [HttpGet]
    public Task<PageResult<LoanSummary>> List([FromQuery] ListQuery query, bool? active, int? readerId,
        int? bookId, CancellationToken ct)
    {
        var loans = db.Loans.AsNoTracking();
        if (active.HasValue) loans = loans.Where(l => (l.ReturnedAt == null) == active.Value);
        if (readerId.HasValue) loans = loans.Where(l => l.ReaderId == readerId);
        if (bookId.HasValue) loans = loans.Where(l => l.BookId == bookId);
        var text = query.Search?.Trim().ToLowerInvariant() ?? "";
        var rows = from l in loans
                   join b in db.Books on l.BookId equals b.Id
                   join r in db.Readers on l.ReaderId equals r.Id
                   where text == "" || b.Title.ToLower().Contains(text) || r.Name.ToLower().Contains(text)
                   select new LoanSummary
                   {
                       Id = l.Id, BookId = b.Id, ReaderId = r.Id, Title = b.Title, ReaderName = r.Name,
                       BorrowedAt = l.BorrowedAt, DueAt = l.DueAt, ReturnedAt = l.ReturnedAt
                   };
        return query.Read(rows.OrderByDescending(l => l.Id), ct);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Loan>> Get(int id, CancellationToken ct)
    {
        var loan = await db.Loans.FindAsync([id], ct);
        return loan is null ? NotFound() : loan;
    }

    [HttpPost]
    public async Task<ActionResult<Loan>> Borrow(BorrowInput input, CancellationToken ct)
    {
        var book = await db.Books.FindAsync([input.BookId], ct);
        if (book is null || !await db.Readers.AnyAsync(r => r.Id == input.ReaderId, ct))
            return NotFound();
        var loan = book.Borrow(input.ReaderId, DateTimeOffset.UtcNow);
        db.Loans.Add(loan);
        // One transaction: the book's xmin check protects the stock and the loan together.
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Get), new { loan.Id }, loan);
    }

    [HttpPost("{id:int}/return")]
    public async Task<ActionResult<Loan>> Return(int id, CancellationToken ct)
    {
        // Read both rows in the same PostgreSQL snapshot before checking the book version.
        var pair = await (from loan in db.Loans
                          join book in db.Books on loan.BookId equals book.Id
                          where loan.Id == id
                          select new { loan, book }).SingleOrDefaultAsync(ct);
        if (pair is null) return NotFound();
        pair.book.Return(pair.loan, DateTimeOffset.UtcNow);
        await db.SaveChangesAsync(ct);
        return pair.loan;
    }
}
