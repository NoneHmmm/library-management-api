using Library.Api;
using System.ComponentModel.DataAnnotations;

namespace Library.Tests;

public class LoanTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-12-01T00:00:00Z");
    private static readonly BookInput Input = new("Clean Code", "Robert C. Martin", "9780132350884", 1);

    [Theory]
    [InlineData("9780132350884", true)]
    [InlineData("0132350882", true)]
    [InlineData("12345678901", false)]
    public void ValidatesIsbnFormat(string isbn, bool valid)
    {
        var parameter = typeof(BookInput).GetConstructors().Single().GetParameters()
            .Single(p => p.Name == nameof(BookInput.Isbn));
        var rule = Assert.Single(parameter.GetCustomAttributes(typeof(RegularExpressionAttribute), false));
        Assert.Equal(valid, ((RegularExpressionAttribute)rule).IsValid(isbn));
    }

    private static Book CreateBook(int copies = 1)
    {
        var book = new Book();
        book.Update(Input with { TotalCopies = copies });
        return book;
    }

    [Fact]
    public void BorrowReservesOneCopyForFourteenDays()
    {
        var book = CreateBook(2);
        var loan = book.Borrow(7, Now);
        Assert.Equal(1, book.AvailableCopies);
        Assert.Equal(7, loan.ReaderId);
        Assert.Equal(Now.AddDays(14), loan.DueAt);
        Assert.Null(loan.ReturnedAt);
    }

    [Fact]
    public void BorrowRejectsEmptyStock()
    {
        var book = CreateBook();
        book.Borrow(1, Now);
        Assert.Throws<Conflict>(() => book.Borrow(2, Now));
        Assert.Equal(0, book.AvailableCopies);
    }

    [Fact]
    public void ReturnMakesCopyAvailableForAnotherLoan()
    {
        var book = CreateBook();
        var loan = book.Borrow(1, Now);
        book.Return(loan, Now.AddDays(2));
        Assert.Equal(Now.AddDays(2), loan.ReturnedAt);
        Assert.Equal(1, book.AvailableCopies);
        Assert.Null(book.Borrow(2, Now.AddDays(3)).ReturnedAt);
    }

    [Fact]
    public void SecondReturnDoesNotIncreaseStock()
    {
        var book = CreateBook();
        var loan = book.Borrow(1, Now);
        book.Return(loan, Now.AddDays(1));
        Assert.Throws<Conflict>(() => book.Return(loan, Now.AddDays(2)));
        Assert.Equal(1, book.AvailableCopies);
        Assert.Equal(Now.AddDays(1), loan.ReturnedAt);
    }

    [Fact]
    public void StockCannotDropBelowOutstandingLoans()
    {
        var book = CreateBook(2);
        book.Borrow(1, Now);
        book.Borrow(2, Now);
        Assert.Throws<Conflict>(() => book.Update(Input));
        Assert.Equal(2, book.TotalCopies);
    }

    [Fact]
    public void AddingCopiesPreservesOutstandingLoans()
    {
        var book = CreateBook();
        book.Borrow(1, Now);
        book.Update(Input with { TotalCopies = 4 });
        Assert.Equal(3, book.AvailableCopies);
    }
}
