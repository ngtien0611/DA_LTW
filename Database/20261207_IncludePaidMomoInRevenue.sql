-- Dashboard revenue includes completed orders and orders with confirmed MoMo payment.
CREATE OR ALTER PROCEDURE dbo.ThongKeDoanhThuThang_Nam @Thang INT, @Nam INT
AS
BEGIN
    SELECT MONTH(dh.NgayDat) AS Thang,
           YEAR(dh.NgayDat) AS Nam,
           SUM(dh.TongTienSauGiam) AS TongDoanhThu,
           COUNT(dh.MaDonHang) AS SoLuongDon
    FROM dbo.DonHang dh
    WHERE MONTH(dh.NgayDat) = @Thang
      AND YEAR(dh.NgayDat) = @Nam
      AND dh.TrangThai IN (N'Đã hoàn thành', N'Đã thanh toán bằng MoMo', N'Đã thanh toán MoMo', N'Đã thanh toán MoMo (mô phỏng)')
    GROUP BY MONTH(dh.NgayDat), YEAR(dh.NgayDat);
END;
GO

CREATE OR ALTER PROCEDURE dbo.ThongKeDoanhThu_Quy @Nam INT
AS
BEGIN
    SELECT DATEPART(QUARTER, dh.NgayDat) AS Quy,
           YEAR(dh.NgayDat) AS Nam,
           SUM(dh.TongTienSauGiam) AS TongDoanhThu,
           COUNT(dh.MaDonHang) AS SoLuongDon
    FROM dbo.DonHang dh
    WHERE YEAR(dh.NgayDat) = @Nam
      AND dh.TrangThai IN (N'Đã hoàn thành', N'Đã thanh toán bằng MoMo', N'Đã thanh toán MoMo', N'Đã thanh toán MoMo (mô phỏng)')
    GROUP BY DATEPART(QUARTER, dh.NgayDat), YEAR(dh.NgayDat)
    ORDER BY Quy;
END;
GO

CREATE OR ALTER PROCEDURE dbo.ThongKeDoanhThuNam @Nam INT
AS
BEGIN
    SELECT YEAR(dh.NgayDat) AS Nam,
           SUM(dh.TongTienSauGiam) AS TongDoanhThu,
           COUNT(dh.MaDonHang) AS SoLuongDon
    FROM dbo.DonHang dh
    WHERE YEAR(dh.NgayDat) = @Nam
      AND dh.TrangThai IN (N'Đã hoàn thành', N'Đã thanh toán bằng MoMo', N'Đã thanh toán MoMo', N'Đã thanh toán MoMo (mô phỏng)')
    GROUP BY YEAR(dh.NgayDat);
END;
GO

CREATE OR ALTER PROCEDURE dbo.ThongKeDoanhThuTheoThang @Nam INT
AS
BEGIN
    SELECT MONTH(dh.NgayDat) AS Thang,
           SUM(dh.TongTienSauGiam) AS TongDoanhThu
    FROM dbo.DonHang dh
    WHERE YEAR(dh.NgayDat) = @Nam
      AND dh.TrangThai IN (N'Đã hoàn thành', N'Đã thanh toán bằng MoMo', N'Đã thanh toán MoMo', N'Đã thanh toán MoMo (mô phỏng)')
    GROUP BY MONTH(dh.NgayDat)
    ORDER BY Thang;
END;
GO
