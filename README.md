# Đồ án Cửa hàng cầu lông online

Ứng dụng web bán sản phẩm cầu lông, xây dựng bằng ASP.NET MVC 5, Entity Framework 6 và SQL Server.

## Yêu cầu

- Windows và Visual Studio có workload **ASP.NET and web development**.
- .NET Framework 4.7.2 Developer Pack/Targeting Pack.
- SQL Server 2016 SP1 trở lên (Express được hỗ trợ) và quyền tạo database.
- SQL Server Management Studio (SSMS) để khởi tạo database.

## Cài đặt và chạy

1. Clone repository, mở `DoAn_CauLong/DoAn_CauLong.sln` bằng Visual Studio.
2. **Chỉ trên database mới hoặc khi chấp nhận làm mới toàn bộ dữ liệu**, mở SSMS và chạy một lần file `QLDN_CauLong.sql`. File này tạo database `QLDN_CAULONG`, các bảng, stored procedure, dữ liệu mẫu, dữ liệu phụ kiện, địa chỉ giao hàng, chat, đánh giá theo đơn và trạng thái tài khoản/sản phẩm.
3. Mở `DoAn_CauLong/DoAn_CauLong/Web.config`, sửa connection string `QLDN_CAULONGEntities` để `data source` trỏ tới SQL Server trên máy của bạn. Giữ `initial catalog=QLDN_CAULONG`; nếu dùng SQL Authentication, cập nhật phần xác thực tương ứng.
4. Trong Visual Studio, khôi phục NuGet packages nếu được yêu cầu, chọn **IIS Express**, rồi nhấn **F5**.

### Cảnh báo về dữ liệu

`QLDN_CauLong.sql` có lệnh xóa và tạo lại database `QLDN_CAULONG`. Chạy script sẽ mất dữ liệu hiện có trong database đó. Hãy sao lưu trước nếu cần giữ dữ liệu. Không chạy file này trên database đang sử dụng nếu chưa chấp nhận việc làm mới dữ liệu.

Các script trong thư mục `Database/` là migration riêng cho database đã tồn tại. Với cài đặt mới, chỉ cần chạy `QLDN_CauLong.sql`; không chạy lại các migration sau đó.

## Chatbot (tùy chọn)

Chatbot cần API key Groq. Thêm key vào app setting `Groq:ApiKey` trong `Web.config`. Không commit API key thật lên Git.

## Tài khoản mẫu

Các tài khoản demo được tạo trong phần dữ liệu mẫu của `QLDN_CauLong.sql` (tìm các lệnh `INSERT INTO TaiKhoan`). Đổi mật khẩu mẫu trước khi đưa ứng dụng ra môi trường dùng chung.

## Cấu trúc chính

- `DoAn_CauLong/DoAn_CauLong/Controllers`: xử lý nghiệp vụ và các trang.
- `DoAn_CauLong/DoAn_CauLong/Views`: giao diện Razor.
- `DoAn_CauLong/DoAn_CauLong/Models`: Entity Framework model/database context.
- `DoAn_CauLong/DoAn_CauLong/Content/images`: ảnh sản phẩm và banner.
- `QLDN_CauLong.sql`: script khởi tạo database và dữ liệu mẫu.
