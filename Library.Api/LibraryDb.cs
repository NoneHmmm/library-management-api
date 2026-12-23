using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace Library.Api;

public sealed class LibraryDb(DbContextOptions<LibraryDb> options) : DbContext(options)
{
    public DbSet<Book> Books => Set<Book>();
    public DbSet<Reader> Readers => Set<Reader>();
    public DbSet<Loan> Loans => Set<Loan>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Book>().HasIndex(b => b.Isbn).IsUnique();
        model.Entity<Reader>().HasIndex(r => r.Email).IsUnique();
        model.Entity<Book>().ToTable(t => t.HasCheckConstraint("valid_stock",
            "\"TotalCopies\" > 0 AND \"AvailableCopies\" BETWEEN 0 AND \"TotalCopies\""));
        var loan = model.Entity<Loan>();
        loan.HasOne<Book>().WithMany().HasForeignKey(l => l.BookId).OnDelete(DeleteBehavior.Restrict);
        loan.HasOne<Reader>().WithMany().HasForeignKey(l => l.ReaderId).OnDelete(DeleteBehavior.Restrict);
        loan.HasIndex(l => new { l.BookId, l.ReaderId }).IsUnique().HasFilter("\"ReturnedAt\" IS NULL");
    }
}

public sealed class Book
{
    public int Id { get; private set; }
    public string Title { get; private set; } = "";
    public string Author { get; private set; } = "";
    public string Isbn { get; private set; } = "";
    public int TotalCopies { get; private set; }
    public int AvailableCopies { get; private set; }
    [Timestamp, System.Text.Json.Serialization.JsonIgnore]
    public uint Version { get; private set; }

    public void Update(BookInput input)
    {
        var borrowed = TotalCopies - AvailableCopies;
        if (input.TotalCopies < borrowed)
            throw new Conflict("Số bản sách không thể ít hơn số bản đang cho mượn.");
        Title = input.Title.Trim();
        Author = input.Author.Trim();
        Isbn = input.Isbn.ToUpperInvariant();
        TotalCopies = input.TotalCopies;
        AvailableCopies = TotalCopies - borrowed;
    }

    public Loan Borrow(int readerId, DateTimeOffset now)
    {
        if (AvailableCopies == 0) throw new Conflict("Sách đã được mượn hết.");
        AvailableCopies--;
        return new Loan(Id, readerId, now);
    }

    public void Return(Loan loan, DateTimeOffset now)
    {
        if (loan.BookId != Id) throw new Conflict("Phiếu mượn không khớp với sách.");
        loan.MarkReturned(now);
        AvailableCopies++;
    }
}

public sealed class Reader
{
    public int Id { get; private set; }
    public string Name { get; private set; } = "";
    public string Email { get; private set; } = "";
    [Timestamp, System.Text.Json.Serialization.JsonIgnore]
    public uint Version { get; private set; }

    public void Update(ReaderInput input)
    {
        Name = input.Name.Trim();
        Email = input.Email.Trim().ToLowerInvariant();
    }
}

public sealed class Loan
{
    public int Id { get; private set; }
    public int BookId { get; private set; }
    public int ReaderId { get; private set; }
    public DateTimeOffset BorrowedAt { get; private set; }
    public DateTimeOffset DueAt { get; private set; }
    public DateTimeOffset? ReturnedAt { get; private set; }

    internal Loan(int bookId, int readerId, DateTimeOffset borrowedAt)
    {
        BookId = bookId;
        ReaderId = readerId;
        BorrowedAt = borrowedAt;
        DueAt = borrowedAt.AddDays(14);
    }

    internal void MarkReturned(DateTimeOffset now)
    {
        if (ReturnedAt != null) throw new Conflict("Sách đã được trả.");
        ReturnedAt = now;
    }
}

public sealed class Conflict(string message) : Exception(message);
