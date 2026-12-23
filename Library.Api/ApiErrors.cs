using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Library.Api;

public sealed class ApiErrors : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception error, CancellationToken ct)
    {
        var (status, message) = error switch
        {
            Conflict conflict => (409, conflict.Message),
            DbUpdateConcurrencyException => (409, "Dữ liệu vừa thay đổi. Hãy tải lại và thử lại."),
            DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } }
                => (409, "ISBN, email hoặc phiếu mượn đang hoạt động đã tồn tại."),
            DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation } }
                => (409, "Dữ liệu liên quan không tồn tại hoặc đã có lịch sử mượn."),
            _ => (500, "Lỗi máy chủ.")
        };
        if (status == 500)
            context.RequestServices.GetRequiredService<ILogger<ApiErrors>>().LogError(error, "Unhandled API error");
        await Results.Problem(statusCode: status, detail: message).ExecuteAsync(context);
        return true;
    }
}
