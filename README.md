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

