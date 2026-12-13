CREATE OR ALTER TRIGGER dbo.KiemTraEmailTrung
ON TaiKhoan
FOR INSERT, UPDATE
AS
BEGIN
    IF EXISTS (
        SELECT Email
        FROM TaiKhoan
        WHERE TrangThai = 0 AND Email IN (SELECT Email FROM inserted WHERE TrangThai = 0)
        GROUP BY Email
        HAVING COUNT(*) > 1
    )
    BEGIN
        RAISERROR (N'Email này đã tồn tại! Không thể thêm hoặc cập nhật.', 16, 1);
        ROLLBACK TRANSACTION;
    END
END

