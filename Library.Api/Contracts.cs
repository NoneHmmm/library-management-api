using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace Library.Api;

public record BookInput(
    [Required, MaxLength(250)] string Title,
    [Required, MaxLength(150)] string Author,
    [Required, RegularExpression(@"^(?:[0-9]{9}[0-9Xx]|[0-9]{13})$")] string Isbn,
    [Range(1, 1000000)] int TotalCopies);
public record ReaderInput([Required, MaxLength(150)] string Name,
    [Required, EmailAddress, MaxLength(254)] string Email);
public record BorrowInput([Range(1, int.MaxValue)] int BookId, [Range(1, int.MaxValue)] int ReaderId);
public record LoginInput([Required, MaxLength(100)] string Username, [Required, MaxLength(256)] string Password);
public record TokenResponse(string AccessToken, DateTime ExpiresAt);
public record PageResult<T>(List<T> Items, int Page, int PageSize, int Total);
public record LoanSummary
{
    public int Id { get; init; }
    public int BookId { get; init; }
    public int ReaderId { get; init; }
    public required string Title { get; init; }
    public required string ReaderName { get; init; }
    public DateTimeOffset BorrowedAt { get; init; }
    public DateTimeOffset DueAt { get; init; }
    public DateTimeOffset? ReturnedAt { get; init; }
}

public sealed class ListQuery
{
    [Range(1, 1000000)] public int Page { get; set; } = 1;
    [Range(1, 100)] public int PageSize { get; set; } = 20;
    [MaxLength(150)] public string? Search { get; set; }

    public async Task<PageResult<T>> Read<T>(IOrderedQueryable<T> query, CancellationToken ct)
    {
        var total = await query.CountAsync(ct);
        var items = await query.Skip((Page - 1) * PageSize).Take(PageSize).ToListAsync(ct);
        return new(items, Page, PageSize, total);
    }
}
