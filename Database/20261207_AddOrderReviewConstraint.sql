-- Chạy một lần trên database QLDN_CAULONG.
-- Mỗi khách chỉ được tạo một đánh giá cho một đơn hàng.
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
GO

IF COL_LENGTH(N'dbo.PhanHoi', N'MaDonHang') IS NULL
BEGIN
    ALTER TABLE dbo.PhanHoi ADD MaDonHang INT NULL;
END;
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.foreign_keys
    WHERE name = N'FK_PhanHoi_DonHang'
      AND parent_object_id = OBJECT_ID(N'dbo.PhanHoi')
)
BEGIN
    ALTER TABLE dbo.PhanHoi
    ADD CONSTRAINT FK_PhanHoi_DonHang
        FOREIGN KEY (MaDonHang) REFERENCES dbo.DonHang(MaDonHang);
END;
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE name = N'UX_PhanHoi_MaDonHang_MaKhachHang'
      AND object_id = OBJECT_ID(N'dbo.PhanHoi')
)
BEGIN
    CREATE UNIQUE INDEX UX_PhanHoi_MaDonHang_MaKhachHang
        ON dbo.PhanHoi(MaDonHang, MaKhachHang)
        WHERE MaDonHang IS NOT NULL;
END;
