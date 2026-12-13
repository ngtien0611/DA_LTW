# Đồ án Cửa hàng cầu lông online

Ứng dụng web bán sản phẩm cầu lông, xây dựng bằng ASP.NET MVC 5, Entity Framework 6 và SQL Server.

## Yêu cầu

- Windows và Visual Studio có workload **ASP.NET and web development**.
- .NET Framework 4.7.2 Developer Pack/Targeting Pack.
- SQL Server 2016 SP1 trở lên (Express được hỗ trợ) và quyền tạo database.
- SQL Server Management Studio (SSMS) để khởi tạo database.

## Cài đặt và chạy

1. Clone repository, mở `DoAn_CauLong/DoAn_CauLong.sln` bằng Visual Studio.
2. **Chỉ trên database mới hoặc khi chấp nhận làm mới toàn bộ dữ liệu**, mở SSMS và chạy một lần file `QLDN_CauLong.sql`. Đây là script SQL duy nhất để khởi tạo đồ án. Script tạo database `QLDN_CAULONG`, bảng, stored procedure, trigger, dữ liệu mẫu, phụ kiện, địa chỉ giao hàng, chat, đánh giá theo đơn, trạng thái tài khoản/sản phẩm và các cột phục vụ ẩn lịch sử chat.
3. Mở `DoAn_CauLong/DoAn_CauLong/Web.config`, sửa connection string `QLDN_CAULONGEntities` để `data source` trỏ tới SQL Server trên máy của bạn. Giữ `initial catalog=QLDN_CAULONG`; nếu dùng SQL Authentication, cập nhật phần xác thực tương ứng.
4. Trong Visual Studio, khôi phục NuGet packages nếu được yêu cầu, chọn **IIS Express**, rồi nhấn **F5**.

### Cảnh báo về dữ liệu

`QLDN_CauLong.sql` có lệnh xóa và tạo lại database `QLDN_CAULONG`. Chạy script sẽ mất dữ liệu hiện có trong database đó. Hãy sao lưu trước nếu cần giữ dữ liệu. Không chạy file này trên database đang sử dụng nếu chưa chấp nhận việc làm mới dữ liệu.

Script sẽ làm mới database `QLDN_CAULONG` nếu database đã tồn tại. Hãy sao lưu trước khi chạy trên máy có dữ liệu cần giữ. Những file SQL trong `Transaction/` và `Backup_Restore/` chỉ là bài thực hành transaction và sao lưu, không cần chạy để cài ứng dụng.

## Chatbot (tùy chọn)

Chatbot cần API key Groq. Thêm key vào app setting `Groq:ApiKey` trong `Web.config`. Không commit API key thật lên Git.

## Xác nhận đăng ký và đặt lại mật khẩu qua email

Khách tự đăng ký cần cấu hình SMTP bên dưới để nhận mã xác nhận. Sau khi gửi thông tin đăng ký, khách nhập mã 6 chữ số trên cùng trình duyệt. Mã có hiệu lực 5 phút, cho phép nhập sai tối đa 5 lần và gửi lại sau 60 giây. Khi gửi lại thành công, mã cũ hết hiệu lực. Nếu phiên hết hạn, hãy đăng ký lại.

Hệ thống chỉ tạo tài khoản và hồ sơ khách hàng sau khi xác nhận đúng mã, sau đó tự động đăng nhập. Các tài khoản cũ và tài khoản do quản trị viên tạo được miễn bước này. Cột `TaiKhoan.EmailDaXacNhan` mặc định bằng 1 cho những tài khoản được tạo theo các luồng trên. Trạng thái khóa vẫn dùng cột `TrangThai`.

Nếu nâng cấp database đã băm mật khẩu nhưng chưa có cột xác nhận, chỉ chạy đoạn sau trong database hiện tại.

```sql
USE QLDN_CAULONG;
IF COL_LENGTH('dbo.TaiKhoan','EmailDaXacNhan') IS NULL
    ALTER TABLE dbo.TaiKhoan ADD EmailDaXacNhan BIT NOT NULL
        CONSTRAINT DF_TaiKhoan_EmailDaXacNhan DEFAULT (1) WITH VALUES;
```

### Cấu hình gửi thư

1. Trong `DoAn_CauLong/DoAn_CauLong/App_Data`, sao chép `Mail.example.config` thành `Mail.local.config` nếu chưa có. Git bỏ qua file cấu hình cục bộ.
2. Điền máy chủ SMTP hỗ trợ STARTTLS vào `CAULONG_SMTP_HOST`, cổng vào `CAULONG_SMTP_PORT`, địa chỉ gửi vào `CAULONG_SMTP_FROM`, tên đăng nhập vào `CAULONG_SMTP_USER` và mật khẩu ứng dụng vào `CAULONG_SMTP_PASSWORD`. Có thể dùng biến môi trường cùng tên, chúng được ưu tiên hơn file. Không đưa mật khẩu thật lên Git.
3. Đặt `CAULONG_PUBLIC_URL` theo địa chỉ gốc của website. Địa chỉ mặc định chỉ dùng khi mở liên kết trên máy chạy IIS Express. Để mở từ điện thoại hoặc máy khác, dùng tên miền HTTPS truy cập được từ thiết bị đó. Khởi động lại IIS Express sau khi sửa cấu hình.
4. Chọn **Quên mật khẩu** trên màn đăng nhập, nhập email tài khoản hoặc số điện thoại duy nhất trong hồ sơ khách hàng. Hệ thống chỉ gửi đến email đăng ký của tài khoản đang hoạt động. Liên kết có hạn 15 phút và hết hiệu lực sau khi đổi mật khẩu. Kiểm tra thư rác nếu chưa nhận được thư.

Trong **Quản lý tài khoản**, admin có thể chọn **Đặt lại mật khẩu** cho nhân viên hoặc khách hàng. Mật khẩu mới dài 8–128 ký tự. Phiên cũ của người được đổi mật khẩu sẽ hết hiệu lực khi truy cập tiếp.

## Tài khoản mẫu

File `QLDN_CauLong.sql` chứa 5 tài khoản mẫu với mật khẩu đã băm bằng PBKDF2-SHA256. Mật khẩu mẫu cũ vẫn dùng được. Bản cài mới không bao gồm tài khoản NT tạo riêng trên máy. Khi nâng cấp database cũ, cần chuyển đổi mật khẩu trước khi dùng phiên bản này. Hãy đổi các mật khẩu mẫu trước khi triển khai vì phiên bản SQL cũ từng lưu chúng dưới dạng rõ.

## Cấu trúc chính

- `DoAn_CauLong/DoAn_CauLong/Controllers`: xử lý nghiệp vụ và các trang.
- `DoAn_CauLong/DoAn_CauLong/Views`: giao diện Razor.
- `DoAn_CauLong/DoAn_CauLong/Models`: Entity Framework model/database context.
- `DoAn_CauLong/DoAn_CauLong/Content/images`: ảnh sản phẩm và banner.
- `QLDN_CauLong.sql`: script khởi tạo database và dữ liệu mẫu.
