-- Chạy một lần trên database QLDN_CAULONG trước khi dùng quản lý địa chỉ/chat.
IF OBJECT_ID(N'dbo.DiaChiGiaoHang', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.DiaChiGiaoHang
    (
        MaDiaChi INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        MaKhachHang INT NOT NULL,
        HoTen NVARCHAR(100) NOT NULL,
        SoDienThoai NVARCHAR(20) NOT NULL,
        DiaChi NVARCHAR(500) NOT NULL,
        MacDinh BIT NOT NULL CONSTRAINT DF_DiaChiGiaoHang_MacDinh DEFAULT (0),
        CONSTRAINT FK_DiaChiGiaoHang_KhachHang FOREIGN KEY (MaKhachHang) REFERENCES dbo.KhachHang(MaKhachHang) ON DELETE CASCADE
    );
END;

IF OBJECT_ID(N'dbo.TinNhan', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TinNhan
    (
        MaTinNhan BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        MaTaiKhoanKhachHang INT NOT NULL,
        MaTaiKhoanGui INT NOT NULL,
        LaNhanVien BIT NOT NULL,
        NoiDung NVARCHAR(2000) NOT NULL,
        NgayGui DATETIME NOT NULL CONSTRAINT DF_TinNhan_NgayGui DEFAULT (GETDATE()),
        CONSTRAINT FK_TinNhan_KhachHang FOREIGN KEY (MaTaiKhoanKhachHang) REFERENCES dbo.TaiKhoan(MaTaiKhoan),
        CONSTRAINT FK_TinNhan_NguoiGui FOREIGN KEY (MaTaiKhoanGui) REFERENCES dbo.TaiKhoan(MaTaiKhoan)
    );
    CREATE INDEX IX_TinNhan_NgayGui ON dbo.TinNhan(NgayGui, MaTinNhan);
END;
