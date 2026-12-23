# Library Management API

REST API quản lý thư viện dùng ASP.NET Core 10, EF Core 10, Npgsql và PostgreSQL. Mở `Library.slnx` bằng Visual Studio hoặc chạy các lệnh sau từ thư mục gốc.

## Chạy trên máy đã cấu hình

PostgreSQL 18 tại `localhost:5432`, database `library_management`, role `library_api`. Migration đầu tiên đã được áp dụng. Khóa JWT, chuỗi kết nối và mật khẩu thủ thư nằm trong .NET User Secrets của tài khoản Windows hiện tại.

```powershell
dotnet run --project Library.Api --launch-profile http
```

Mở [Lá Sách](http://localhost:5211/) và đăng nhập bằng tài khoản `librarian`. Trong cửa sổ PowerShell khác ở thư mục dự án, sao chép mật khẩu bằng lệnh:

```powershell
((dotnet user-secrets list --project Library.Api | Select-String '^Librarian:Password = ').Line -split ' = ', 2)[1] | Set-Clipboard
```

Dán vào ô mật khẩu và xóa mật khẩu khỏi clipboard sau khi dùng. Web tự quản lý JWT trong `sessionStorage` của tab hiện tại. Hết hạn sau 60 phút, bạn cần đăng nhập lại. Giao diện HTML/CSS/JavaScript ở `Library.Api/wwwroot`, không cần cài Node.js.

![Màn hình đăng nhập](docs/login.png)

Thêm sách trong **Kho sách**, thêm người mượn trong **Độc giả**, rồi vào **Mượn trả → Tạo phiếu mượn**. Gõ để lọc nếu có trên 50 kết quả. Dùng **Trả sách** tại dòng phiếu tương ứng.

## Dùng Swagger trực tiếp

Mở [Swagger UI](http://localhost:5211/swagger). Trong cửa sổ PowerShell khác, chạy `.\Get-Token.ps1` để đăng nhập và sao chép JWT vào clipboard. Chọn **Authorize**, dán token, chọn **Authorize** rồi **Close**. Không thêm tiền tố `Bearer`. Token có hạn 60 phút. Xóa token khỏi clipboard sau khi dán.

Để đăng nhập thủ công, lấy riêng mật khẩu bằng lệnh bên dưới. Dùng `POST /api/auth/login` với `username` là `librarian` và `password` là phần sau dấu ` = `. Sao chép `accessToken` trong kết quả. Giới hạn đăng nhập: 20 yêu cầu/phút cho toàn ứng dụng.

```powershell
dotnet user-secrets list --project Library.Api | Select-String '^Librarian:Password = '
```

## Thử một lượt mượn và trả

Trong Swagger, chọn **Try it out** rồi **Execute**. Dùng đúng `id` trả về từ từng bước; ID tự tăng có thể không bắt đầu từ 1.

1. `POST /api/books` — `{"title":"Clean Code","author":"Robert C. Martin","isbn":"9780132350884","totalCopies":1}`
2. `POST /api/readers` — `{"name":"Nguyễn An","email":"an@example.com"}`
3. `POST /api/loans` — `{"bookId":1,"readerId":1}` (thay hai ID bằng kết quả thực tế).
4. `GET /api/loans?active=true` — xem sách đang mượn. Có thể lọc thêm theo `readerId`, `bookId`.
5. `POST /api/loans/{id}/return` — dùng ID phiếu mượn, không cần body.
6. `GET /api/books?search=clean&page=1&pageSize=10` — kiểm tra `availableCopies`.

`books` và `readers` hỗ trợ `GET`, `POST` trên danh sách và `GET`, `PUT`, `DELETE` theo ID. `PUT` cần đủ các trường như khi tạo. `loans` hỗ trợ xem danh sách, xem theo ID, mượn và trả. Cả ba danh sách đều nhận `search`, `page` (mặc định 1), `pageSize` (mặc định 20, tối đa 100), trả về `items`, `page`, `pageSize`, `total`.

### Quy tắc

- Hạn mượn 14 ngày, thời gian lưu theo UTC. Mỗi độc giả chỉ có một phiếu đang mở cho mỗi đầu sách.
- ISBN duy nhất, nhập 10 hoặc 13 ký tự không có dấu gạch nối; chỉ kiểm tra định dạng. Email độc giả duy nhất.
- Không giảm số bản xuống dưới số đang mượn. Sách và độc giả có lịch sử mượn được giữ lại.
- EF Core ghi tồn kho và phiếu mượn trong cùng giao dịch. PostgreSQL `xmin` phát hiện cập nhật đồng thời. Khi gặp `409`, tải lại dữ liệu trước khi thử lại.
- `400`: dữ liệu không hợp lệ; `401`: thiếu hoặc sai thông tin xác thực; `404`: không tìm thấy; `409`: xung đột nghiệp vụ; `429`: vượt giới hạn đăng nhập.

## Cài trên máy khác

Cần SDK .NET 10 trở lên, runtime ASP.NET Core 10 và PostgreSQL. Tạo database riêng, cấp quyền sở hữu cho role ứng dụng. Cấu hình các giá trị sau ở máy mới, thay phần trong `<...>` trước khi chạy:

```powershell
dotnet restore
dotnet tool restore
dotnet user-secrets set "ConnectionStrings:Library" "Host=localhost;Database=library_management;Username=library_api;Password=<db-password>" --project Library.Api
dotnet user-secrets set "Jwt:Key" "<khóa ngẫu nhiên riêng ít nhất 32 byte>" --project Library.Api
dotnet user-secrets set "Librarian:Password" "<mật khẩu riêng 12-256 ký tự>" --project Library.Api
dotnet ef database update --project Library.Api -- --environment Development
dotnet run --project Library.Api --launch-profile http
```

User Secrets chỉ dành cho phát triển và không mã hóa trên ổ đĩa. Bản này dùng một tài khoản thủ thư cấu hình sẵn. Khi triển khai, dùng HTTPS, kho bí mật an toàn và cấu hình `ConnectionStrings__Library`, `Jwt__Key`, `Librarian__Password`. Swagger chỉ bật trong Development.

## Kiểm thử và thay đổi schema

```powershell
dotnet test
dotnet ef migrations add TenThayDoi --project Library.Api -- --environment Development
dotnet ef database update --project Library.Api -- --environment Development
```

Chỉ chạy hai lệnh EF khi thay đổi model. Unit test chạy độc lập với PostgreSQL.
