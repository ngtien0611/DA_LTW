IF EXISTS (SELECT name FROM sys.databases WHERE name = 'QLDN_CAULONG')
BEGIN
    ALTER DATABASE QLDN_CAULONG SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE QLDN_CAULONG;
END
GO
CREATE DATABASE QLDN_CAULONG
GO

USE QLDN_CAULONG
GO

-- Bảng PhanQuyen
CREATE TABLE PhanQuyen (
    MaQuyen INT PRIMARY KEY IDENTITY(1,1),
    TenQuyen NVARCHAR(50) NOT NULL
);

-- Bảng TaiKhoan
CREATE TABLE TaiKhoan (
    MaTaiKhoan INT PRIMARY KEY IDENTITY(1,1),
    TenDangNhap VARCHAR(50) UNIQUE NOT NULL,
    MatKhau VARCHAR(255) NOT NULL,
    EmailDaXacNhan BIT NOT NULL CONSTRAINT DF_TaiKhoan_EmailDaXacNhan DEFAULT (1),
    Email VARCHAR(100),
    MaQuyen INT,
    NgayTao DATETIME DEFAULT GETDATE(),
    TrangThai BIT NOT NULL CONSTRAINT DF_TaiKhoan_TrangThai DEFAULT 0,
    FOREIGN KEY (MaQuyen) REFERENCES PhanQuyen(MaQuyen)
);

-- Bảng LoaiSanPham
CREATE TABLE LoaiSanPham (
    MaLoai INT PRIMARY KEY IDENTITY(1,1),
    TenLoai NVARCHAR(100) NOT NULL,
    MoTa NVARCHAR(255)
);

-- Bảng NhaCungCap
CREATE TABLE NhaCungCap (
    MaNhaCungCap INT PRIMARY KEY IDENTITY(1,1),
    TenNhaCungCap NVARCHAR(100) NOT NULL,
    DiaChi NVARCHAR(255),
    SoDienThoai VARCHAR(15),
    Email VARCHAR(100)
);

--Bảng Hang
CREATE TABLE Hang (
    MaHang INT PRIMARY KEY IDENTITY(1,1),
    TenHang NVARCHAR(100) NOT NULL,
    QuocGia NVARCHAR(50) NULL
);

-- Bảng KhuyenMai 
CREATE TABLE KhuyenMai (
    MaKhuyenMai INT PRIMARY KEY IDENTITY(1,1),
    TenChuongTrinh NVARCHAR(100) NOT NULL,
    MoTa NVARCHAR(255),
    NgayBatDau DATE,
    NgayKetThuc DATE,
    PhanTramGiam DECIMAL(5,2) CHECK (PhanTramGiam >= 0 AND PhanTramGiam <= 100),
    GiamToiDa DECIMAL(15,2) NULL,
    SoLuongSuDung INT NULL
);

-- Bảng MauSac
CREATE TABLE MauSac (
    MaMau INT PRIMARY KEY IDENTITY(1,1),
    TenMau NVARCHAR(50) NOT NULL
);

-- Bảng Size
CREATE TABLE Size (
    MaSize INT PRIMARY KEY IDENTITY(1,1),
    TenSize VARCHAR(20) NOT NULL,
    LoaiSize NVARCHAR(30) NOT NULL CHECK (LoaiSize IN ('AoQuan', 'Giay', 'Vot'))
);

-- Bảng SanPham
CREATE TABLE SanPham (
    MaSanPham INT PRIMARY KEY IDENTITY(1,1),
    TenSanPham NVARCHAR(100) NOT NULL,
    MoTa NVARCHAR(MAX),
    GiaGoc DECIMAL(15,2) CHECK (GiaGoc >= 0),
    HinhAnhDaiDien VARCHAR(255),
    MaLoai INT,
    MaNhaCungCap INT,
	MaHang INT,
    MaKhuyenMai INT NULL,
    CoSize BIT DEFAULT 0,
    CoMau BIT DEFAULT 0,
    NgayTao DATETIME DEFAULT GETDATE(),
    TrangThai BIT NOT NULL CONSTRAINT DF_SanPham_TrangThai DEFAULT 0,
    FOREIGN KEY (MaLoai) REFERENCES LoaiSanPham(MaLoai),
    FOREIGN KEY (MaNhaCungCap) REFERENCES NhaCungCap(MaNhaCungCap),
    FOREIGN KEY (MaKhuyenMai) REFERENCES KhuyenMai(MaKhuyenMai),
	FOREIGN KEY (MaHang) REFERENCES Hang(MaHang)
);

-- Bảng ChiTietSanPham
CREATE TABLE ChiTietSanPham (
    MaChiTiet INT PRIMARY KEY IDENTITY(1,1),
    MaSanPham INT,
    MaMau INT NULL,
    MaSize INT NULL,
    GiaBan DECIMAL(15,2) CHECK (GiaBan >= 0),
    SoLuongTon INT CHECK (SoLuongTon >= 0),
    SKU VARCHAR(50) UNIQUE NOT NULL,
    HinhAnh VARCHAR(255),
    FOREIGN KEY (MaSanPham) REFERENCES SanPham(MaSanPham) ON DELETE CASCADE,
    FOREIGN KEY (MaMau) REFERENCES MauSac(MaMau),
    FOREIGN KEY (MaSize) REFERENCES Size(MaSize)
);

-- Bảng ThongSoVot
CREATE TABLE ThongSoVot (
    MaThongSo INT PRIMARY KEY IDENTITY(1,1),
    MaChiTiet INT,
    DoCanBang NVARCHAR(50),
    TrongLuong VARCHAR(20),
    DoCung NVARCHAR(50),
    ChieuDai NVARCHAR(20),
    SucCang NVARCHAR(20),
    FOREIGN KEY (MaChiTiet) REFERENCES ChiTietSanPham(MaChiTiet)
);

-- Bảng KhachHang
CREATE TABLE KhachHang (
    MaKhachHang INT PRIMARY KEY IDENTITY(1,1),
    HoTen NVARCHAR(100) NOT NULL,
    Email VARCHAR(100),
    SoDienThoai VARCHAR(15),
    DiaChi NVARCHAR(255),
    MaTaiKhoan INT UNIQUE,
    NgayTao DATETIME DEFAULT GETDATE(),
    FOREIGN KEY (MaTaiKhoan) REFERENCES TaiKhoan(MaTaiKhoan)
);

CREATE TABLE DonHang (
    MaDonHang INT PRIMARY KEY IDENTITY(1,1),
    NgayDat DATETIME DEFAULT GETDATE(),
    TrangThai NVARCHAR(50) DEFAULT N'Đang xử lý',
    TongTien DECIMAL(15,2) CHECK (TongTien >= 0),
    TongTienSauGiam DECIMAL(15,2) CHECK (TongTienSauGiam >= 0),
    MaKhachHang INT,
    TienGiam DECIMAL(15,2) DEFAULT 0,
    DiaChiGiaoHang NVARCHAR(255),
    SoDienThoaiNhanHang VARCHAR(15),
    GhiChu NVARCHAR(500),
    FOREIGN KEY (MaKhachHang) REFERENCES KhachHang(MaKhachHang)
);

-- Bảng ChiTietDonHang
CREATE TABLE ChiTietDonHang (
    MaChiTiet INT PRIMARY KEY IDENTITY(1,1),
    MaDonHang INT,
    MaChiTietSanPham INT,
    SoLuong INT CHECK (SoLuong > 0),
    DonGia DECIMAL(15,2) CHECK (DonGia >= 0),
    ThanhTien DECIMAL(15,2) CHECK (ThanhTien >= 0),
    FOREIGN KEY (MaDonHang) REFERENCES DonHang(MaDonHang),
    FOREIGN KEY (MaChiTietSanPham) REFERENCES ChiTietSanPham(MaChiTiet)
);

-- Bảng PhanHoi
CREATE TABLE PhanHoi (
    MaPhanHoi INT PRIMARY KEY IDENTITY(1,1),
    NoiDung NVARCHAR(255),
    NgayPhanHoi DATETIME DEFAULT GETDATE(),
    DanhGia INT CHECK (DanhGia >= 1 AND DanhGia <= 5),
    MaKhachHang INT,
    MaSanPham INT,
    FOREIGN KEY (MaKhachHang) REFERENCES KhachHang(MaKhachHang),
    FOREIGN KEY (MaSanPham) REFERENCES SanPham(MaSanPham)
);

-- Bảng GioHang
CREATE TABLE GioHang (
    MaGioHang INT PRIMARY KEY IDENTITY(1,1),
    MaKhachHang INT,
    MaChiTietSanPham INT,
    SoLuong INT CHECK (SoLuong > 0),
    NgayThem DATETIME DEFAULT GETDATE(),
    FOREIGN KEY (MaKhachHang) REFERENCES KhachHang(MaKhachHang),
    FOREIGN KEY (MaChiTietSanPham) REFERENCES ChiTietSanPham(MaChiTiet)
);
GO

-- =====================================
-- 1 BẢNG PHANQUYEN
-- =====================================
INSERT INTO PhanQuyen (TenQuyen)VALUES 
(N'Quản trị'),
(N'Nhân viên'),
(N'Khách hàng');
GO

-- =====================================
-- 2 BẢNG LOAISANPHAM
-- =====================================
INSERT INTO LoaiSanPham (TenLoai, MoTa)
VALUES (N'Vợt cầu lông', N'Dành cho người chơi chuyên nghiệp và phong trào'),
       (N'Giày cầu lông', N'Giày thi đấu và tập luyện'),
       (N'Áo quần thể thao', N'Trang phục cầu lông'),
       (N'Phụ kiện cầu lông', N'Túi, băng tay, quấn cán...');
GO

-- =====================================
-- 3 BẢNG NHACUNGCAP
-- =====================================
INSERT INTO NhaCungCap (TenNhaCungCap, DiaChi, SoDienThoai, Email)VALUES 
(N'Công ty TNHH Thể thao Đức Phát', N'25 Hoàng Hoa Thám, Q.Tân Bình, TP.HCM', '0905123456', 'sales@ducphat.vn'),
(N'Công ty TNHH Cầu Lông Sunrise Việt Nam', N'22 Nguyễn Văn Trỗi, Q.Phú Nhuận, TP.HCM', '0908789123', 'info@sunrisevn.com'),
(N'Công ty TNHH Thể thao Đại Hưng', N'19 Nguyễn Hữu Cảnh, Q.Bình Thạnh, TP.HCM', '0903332121', 'contact@daihung.vn'),
(N'Công ty TNHH SportPro Việt Nam', N'88 Trần Hưng Đạo, Q.1, TP.HCM', '0918234567', 'support@sportpro.vn'),
(N'Công ty TNHH Thể thao Phúc Gia', N'12 Cầu Giấy, Hà Nội', '0934556677', 'info@phucgiasport.vn');
GO

-- =====================================
-- 4 BẢNG HANG (hãng vợt)
-- =====================================
INSERT INTO Hang (TenHang, QuocGia)
VALUES (N'Yonex', N'Nhật Bản'),
       (N'Lining', N'Trung Quốc'),
       (N'Victor', N'Đài Loan'),
       (N'Mizuno', N'Nhật Bản');
GO

-- =====================================
-- 5 BẢNG KHUYENMAI
-- =====================================
INSERT INTO KhuyenMai (TenChuongTrinh, MoTa, NgayBatDau, NgayKetThuc, PhanTramGiam, GiamToiDa, SoLuongSuDung)VALUES
(N'Đại lễ 30/4 - 1/5', N'Mừng ngày giải phóng miền Nam và Quốc tế lao động', DATEFROMPARTS(YEAR(GETDATE()), 4, 25), DATEFROMPARTS(YEAR(GETDATE()), 5, 5), 10, 150000, 200),
(N'Chào Hè Sôi Động', N'Giảm giá dụng cụ thể thao mùa hè', DATEFROMPARTS(YEAR(GETDATE()), 6, 1), DATEFROMPARTS(YEAR(GETDATE()), 6, 30), 12, 200000, 150),
(N'Back To School', N'Đồng hành cùng học sinh sinh viên', DATEFROMPARTS(YEAR(GETDATE()), 8, 15), DATEFROMPARTS(YEAR(GETDATE()), 9, 10), 10, 100000, 300),
(N'Siêu Sale 9.9', N'Săn sale ngày đôi tháng 9', DATEFROMPARTS(YEAR(GETDATE()), 9, 9), DATEFROMPARTS(YEAR(GETDATE()), 9, 11), 25, 500000, 50),
(N'Black Friday ' + CONVERT(NVARCHAR(4), YEAR(GETDATE())), N'Lễ hội mua sắm lớn nhất năm', DATEFROMPARTS(YEAR(GETDATE()), 11, 28), DATEFROMPARTS(YEAR(GETDATE()), 12, 1), 40, 1000000, 100),
(N'Giáng Sinh An Lành', N'Quà tặng giáng sinh cho lông thủ', DATEFROMPARTS(YEAR(GETDATE()), 12, 1), DATEFROMPARTS(YEAR(GETDATE()), 12, 25), 15, 200000, 100),
(N'Xả kho cuối năm', N'Thanh lý các mẫu vợt đời cũ', DATEFROMPARTS(YEAR(GETDATE()), 12, 26), DATEFROMPARTS(YEAR(GETDATE()), 12, 31), 50, NULL, 20),
(N'Khách hàng thân thiết', N'Tri ân khách hàng đã mua trên 5 triệu', DATEFROMPARTS(YEAR(GETDATE()), 1, 1), DATEFROMPARTS(YEAR(GETDATE()), 12, 31), 5, 500000, NULL);
GO

-- =====================================
-- 6 BẢNG MAUSAC
-- =====================================
INSERT INTO MauSac (TenMau)
VALUES (N'Đen'),--1
       (N'Xanh dương'),--2
       (N'Đỏ'),--3
       (N'Vàng'),--4
       (N'Bạc'),--5
       (N'Trắng'),--6
	   (N'TÍm'),--7
	   (N'Xanh lá'),--8
	   (N'Cam'),--9
	   (N'Hồng');--10
GO

-- =====================================
-- 7 BẢNG SIZE
-- =====================================
INSERT INTO Size (TenSize, LoaiSize)
VALUES ('3U', N'Vot'),--1
       ('4U', N'Vot'),--2
	   ('5U', N'Vot'),--3
       ('S', N'AoQuan'),--4
	   ('M', N'AoQuan'),--5
	   ('L', N'AoQuan'),--6
	   ('XL', N'AoQuan'),--7
	   ('2XL', N'AoQuan'),--8
	   ('30', N'Giay'),--9
	   ('31', N'Giay'),--10
	   ('32', N'Giay'),--11
	   ('33', N'Giay'),--12
	   ('34', N'Giay'),--13
	   ('35', N'Giay'),--14
	   ('36', N'Giay'),--15
	   ('37', N'Giay'),--16
       ('38', N'Giay'),--17
	   ('39', N'Giay'),--18
	   ('40', N'Giay'),--19
	   ('41', N'Giay'),--20
	   ('42', N'Giay'),--21
       ('43', N'Giay'),--22
	   ('44', N'Giay'),--23
	   ('45', N'Giay'),--24
	   ('46', N'Giay'),--25
	   ('47', N'Giay');--26
GO

INSERT INTO TaiKhoan (TenDangNhap, MatKhau, Email, MaQuyen)
VALUES 
('admin', 'pbkdf2-sha256$600000$duwyu3wEh8gS1V9IP4FHPw==$wWe4GVakPM4eiElgio7rOvJrWHJofqC4WxHGK0qL/V4=', 'admin@shopcaulong.com', 1),
('nhanvien_banhang', 'pbkdf2-sha256$600000$7sZAzydrpsN3esCKiaaOqg==$/j4GaDzGH6Xn0uuc7Xqqg4ysXGerQKJMf0MtCbDvw9k=', 'nhanvien1@shopcaulong.com', 2),
('nguyenvana', 'pbkdf2-sha256$600000$LalxSGJqymxi2LqXWyaJ9Q==$Wr/KTqJWR0hpSa8r4RgfMI0Ejv+KVYQxM0okSxR89Ow=', 'nguyenvana@gmail.com', 3),
('tranthib', 'pbkdf2-sha256$600000$3qcnqrXYkZdPdYYKEOXaHg==$mQsym0sXjgYryC7D/JLrJnnB95lJU30Y1m84qGBxOVQ=', 'tranthib@gmail.com', 3);
GO

INSERT INTO KhachHang (HoTen, Email, SoDienThoai, DiaChi, MaTaiKhoan)
VALUES
(N'Admin', 'admin@shopcaulong.com', '0000000000', N'Tại cửa hàng', 1),
(N'Nhân Viên', 'nhanvien1@shopcaulong.com', '0000000000', N'Tại cửa hàng', 2),
(N'Nguyễn Văn A', 'nguyenvana@gmail.com', '0901234567', N'123 Nguyễn Trãi, Q.1, TP.HCM', 3),
(N'Trần Thị B', 'tranthib@gmail.com', '0909876543', N'456 Lê Lợi, Q.3, TP.HCM', 4);
GO

INSERT INTO SanPham (TenSanPham, MoTa, GiaGoc, HinhAnhDaiDien, MaLoai, MaNhaCungCap, MaHang, MaKhuyenMai, CoSize, CoMau)
VALUES 
--Vợt
(N'Vợt Cầu Lông Yonex Astrox 100ZZ', N'Yonex Astrox 100ZZ Kurenai là phiên bản nâng cấp của Astrox 100ZZ (ra mắt 2020), nổi bật với màu đỏ thẫm và công nghệ cải tiến cho lối chơi tấn công mạnh mẽ. Đây là cây vợt tiêu biểu của Yonex, được nhiều vận động viên hàng đầu như Viktor Axelsen (top 1 thế giới) sử dụng.', 4500000, 'astrox100zz.jpg', 1, 2, 1, NULL, 1, 1),
(N'Vợt Cầu Lông Yonex Astrox 88D Pro 2024', N'Chuyên dụng cho đánh đôi, vị trí cầu sau, thiên về tấn công.', 4799000, 'astrox88dpro.jpg', 1, 2, 1, NULL, 1, 1),
(N'Vợt Cầu Lông Yonex Astrox 88S Pro 2024', N'Chuyên dụng cho đánh đôi, vị trí cầu trước, thiên về tốc độ và kiểm soát.', 4799000, 'astrox88spro.jpg', 1, 2, 1, NULL, 1, 1),
(N'Vợt Cầu Lông Yonex Astrox 99 Pro', N'Vợt nặng đầu, thiên công, dành cho VĐV chuyên nghiệp.', 4190000, 'astrox99pro.jpg', 1, 2, 1, 8, 1, 1),
(N'Vợt Cầu Lông Yonex Astrox 77 Pro', N'Vợt cân bằng, linh hoạt, dễ chơi, phù hợp cho người chơi phong trào.', 3900000, 'astrox77pro.jpg', 1, 2, 1, NULL, 1, 1),
(N'Vợt Cầu Lông Yonex Nanoflare 1000Z', N'Dòng vợt nhẹ đầu, tốc độ nhanh nhất, phù hợp cho phản tạt.', 4600000, 'nanoflare1000z.jpg', 1, 2, 1, NULL, 1, 1),
(N'Vợt Cầu Lông Yonex Nanoflare 700 Pro', N'Vợt nhẹ đầu, tốc độ cao, hỗ trợ phản tạt nhanh.', 4489000, 'nanoflare700pro.jpg', 1, 2, 1, 8, 1, 1),
(N'Vợt Cầu Lông Yonex Arcsaber 11 Pro', N'Dòng vợt cân bằng, kiểm soát cầu tuyệt vời, huyền thoại trở lại.', 4100000, 'arcsaber11pro.jpg', 1, 2, 1, NULL, 1, 1),

(N'Vợt Cầu Lông Lining Aeronaut 9000C', N'Dòng vợt tấn công, nặng đầu, khung vát gió', 4300000, 'lining_aero9000c.jpg', 1, 2, 2, NULL, 1, 1),
(N'Vợt Cầu Lông Lining Aeronaut 9000I', N'Dòng vợt chuyên đánh tốc độ, phản tạt nhanh', 4300000, 'lining_aero9000i.jpg', 1, 2, 2, 8, 1, 1),
(N'Vợt Cầu Lông Lining Tectonic 7', N'Vợt công thủ toàn diện, dễ thuần', 3200000, 'lining_tectonic7.jpg', 1, 2, 2, NULL, 1, 1),
(N'Vợt Cầu Lông Lining Axforce 90 Max', N'Vợt "Rồng" chuyên công, rất nặng đầu', 4100000, 'lining_axforce90max.jpg', 1, 2, 2, NULL, 1, 1),
(N'Vợt Cầu Lông Lining Axforce 80', N'Vợt tấn công, trợ lực tốt, dễ chơi hơn Axforce 90', 3900000, 'lining_axforce80.jpg', 1, 2, 2, 8, 1, 1),
(N'Vợt Cầu Lông Lining Calibar 600', N'Vợt tầm trung, thiên công, giá cả phải chăng', 3100000, 'lining_calibar600.jpg', 1, 2, 2, NULL, 1, 1),
(N'Vợt Cầu Lông Lining Bladex 800', N'Dòng vợt mới, khung sắc, tốc độ nhanh', 4200000, 'lining_bladex800.jpg', 1, 2, 2, NULL, 1, 1),
(N'Vợt Cầu Lông Lining Tectonic 9', N'Vợt cao cấp, nặng đầu, tăng cường lực đập', 3500000, 'lining_tectonic9.jpg', 1, 2, 2, NULL, 1, 1),

(N'Vợt Cầu Lông Victor Auraspeed 100X Ultra', N'Dòng vợt tốc độ, linh hoạt, công thủ toàn diện', 4100000, 'victor_as100x_ultra.jpg', 1, 3, 3, NULL, 1, 1),
(N'Vợt Cầu Lông Victor TK Ryuga Metallic', N'Vợt chuyên công, thiết kế mạnh mẽ, đập cầu uy lực', 3500000, 'victor_ryuga_metallic.jpg', 1, 3, 3, NULL, 1, 1),
(N'Vợt Cầu Lông Victor Brave Sword 12 Pro', N'Huyền thoại vợt "Kiếm", khung vát kim cương, tốc độ cực nhanh', 3200000, 'victor_brs12_pro.jpg', 1, 3, 3, NULL, 1, 1),
(N'Vợt Cầu Lông Victor Jetspeed S 10', N'Vợt tốc độ, nhẹ, phản tạt nhanh, dễ điều khiển', 2850000, 'victor_js10.jpg', 1, 3, 3, 8, 1, 1),
(N'Vợt Cầu Lông Victor DriveX 12', N'Vợt công thủ toàn diện, kiểm soát cầu tốt', 3800000, 'victor_dx12.jpg', 1, 3, 3, NULL, 1, 1),
(N'Vợt Cầu Lông Victor Thruster F Claw', N'Vợt thiên công, nặng đầu, biệt danh "Móng Vuốt"', 2150000, 'victor_tfclaw.jpg', 1, 3, 3, 8, 1, 1),

(N'Vợt Cầu Lông Mizuno Fortius 10 Power', N'Vợt cao cấp, chuyên công, sản xuất tại Nhật Bản', 4800000, 'mizuno_f10power.jpg', 1, 4, 4, NULL, 1, 1),
(N'Vợt Cầu Lông Mizuno Fortius 10 Quick', N'Vợt cao cấp, chuyên tốc độ, sản xuất tại Nhật Bản', 4800000, 'mizuno_f10quick.jpg', 1, 4, 4, NULL, 1, 1),
(N'Vợt Cầu Lông Mizuno JPX Reserve Edition', N'Phiên bản đặc biệt, công thủ toàn diện', 4990000, 'mizuno_jpx_reserve.jpg', 1, 4, 4, 8, 1, 1),
(N'Vợt Cầu Lông Mizuno Fortius 70', N'Vợt tầm trung, nặng đầu, hỗ trợ tấn công', 3599000, 'mizuno_fortius70.jpg', 1, 4, 4, NULL, 1, 1),
(N'Vợt Cầu Lông Mizuno Altius 01 Speed Limited', N'Vợt cân bằng, linh hoạt, dễ điều khiển', 4500000, 'mizuno_altius01speedlimited.jpg', 1, 4, 4, NULL, 1, 1),

--Giày
(N'Giày Cầu Lông Yonex SHB 65Z4', N'Dòng giày toàn diện, êm ái, bám sân', 2800000, 'yonex_65z4.jpg', 2, 1, 1, NULL, 1, 1),
(N'Giày Cầu Lông Yonex Eclipsion Z3', N'Tăng cường độ ổn định, chống lật cổ chân', 3100000, 'yonex_eclipsion_trang_z3.jpg', 2, 1, 1, 1, 1, 1),
(N'Giày Cầu Lông Yonex Aerus Z2', N'Siêu nhẹ, tăng tốc độ di chuyển', 3000000, 'yonex_aerus_z2_den.jpg', 2, 1, 1, NULL, 1, 1),

(N'Giày Cầu Lông Lining AYAS012-1', N'Dòng "Lưỡi Dao Bóng Tối", bám sân, ổn định', 3000000, 'lining_ayas012_den.jpg', 2, 2, 2, NULL, 1, 1),
(N'Giày Cầu Lông Lining AYZU017-1', N'Giày bền bỉ, công nghệ Bounse+', 2160000, 'lining_ayzu017.jpg', 2, 2, 2, NULL, 1, 1),
(N'Giày Cầu Lông Lining AYAS018-6', N'Giày tầm trung, êm ái, thiết kế đẹp', 2450000, 'lining_ayas018.jpg', 2, 2, 2, 3, 1, 1),

(N'Giày Cầu Lông Victor A970ACE', N'Phiên bản đặc biệt, ổn định, êm ái', 2190000, 'victor_a970.jpg', 2, 3, 3, 5, 1, 1),
(N'Giày Cầu Lông Victor P9200III', N'Dòng P9200 huyền thoại, siêu bền', 2140000, 'victor_p9200iii.jpg', 2, 3, 3, NULL, 1, 1),

(N'Giày Cầu Lông Mizuno Wave Claw Neo 2', N'Tốc độ, êm ái, công nghệ Enerzy', 2750000, 'mizuno_waveclaw_neo2_xanh.jpg', 2, 4, 4, NULL, 1, 1),
(N'Giày Cầu Lông Mizuno Wave Fang Pro', N'Dòng giày ổn định, da thật, sản xuất tại Nhật', 3900000, 'mizuno_fangpro.jpg', 2, 4, 4, NULL, 1, 1),

--Áo/Quần
(N'Áo Cầu Lông Yonex TRM3089', N'Áo thi đấu đội tuyển, chất liệu poly', 119000, 'yonex_trm3089.jpg', 3, 1, 1, 2, 1, 1),
(N'Áo Cầu Lông Yonex TRM3053 ', N'Áo thi đấu đội tuyển, chất liệu poly', 169000, 'yonex_trm3053.jpg', 3, 1, 1, NULL, 1, 1),
(N'Quần Cầu Lông Yonex TSM3085', N'Quần short thể thao, co giãn 4 chiều', 139000, 'yonex_tsm3085.jpg', 3, 1, 1, NULL, 1, 1),

(N'Áo Cầu Lông Lining A421 ', N'Áo thi đấu đội tuyển Trung Quốc 2024', 130000, 'lining_a421.jpg', 3, 2, 2, NULL, 1, 1),
(N'Áo Cầu Lông Lining 3715', N'Áo thi đấu đội tuyển Trung Quốc 2024', 160000, 'lining_3715.jpg', 3, 2, 2, NULL, 1, 1),
(N'Quần Cầu Lông Lining Q21', N'Quần short, chất liệu thoáng khí', 110000, 'lining_q21.jpg', 3, 2, 2, 2, 1, 1);
GO

INSERT INTO ChiTietSanPham (MaSanPham, MaMau, MaSize, GiaBan, SoLuongTon, SKU, HinhAnh)
VALUES 
--Vợt
(1, 1, 1, 4500000, 50, 'YN-AX100ZZ-3U', 'astrox100zz.jpg'),
(1, 1, 2, 4500000, 100, 'YN-AX100ZZ-4U', 'astrox100zz.jpg'),
(2, 2, 1, 4799000, 100, 'YN-AX88DPRO2024-3U', 'astrox88dpro.jpg'),
(2, 2, 2, 4799000, 100, 'YN-AX88DPRO2024-4U', 'astrox88dpro.jpg'),
(3, 2, 1, 4799000, 100, 'YN-AX88SPRO2024-3U', 'astrox88spro.jpg'),
(3, 2, 2, 4799000, 100, 'YN-AX88SPRO2024-4U', 'astrox88spro.jpg'),
(4, 3, 1, 4190000, 50, 'YN-AX99PRO-DO-3U', 'astrox99pro.jpg'),
(4, 3, 2, 4190000, 100, 'YN-AX99PRO-DO-4U', 'astrox99pro.jpg'),
(4, 6, 1, 4190000, 50, 'YN-AX99PRO-TRANG-3U', 'astrox99protrang.jpg'),
(4, 6, 2, 4190000, 100, 'YN-AX99PRO-TRANG-4U', 'astrox99protrang.jpg'),
(5, 3, 1, 3900000, 50, 'YN-AX77PRO-DO-3U', 'astrox77pro.jpg'),
(5, 3, 2, 3900000, 100, 'YN-AX77PRO-DO-4U', 'astrox77pro.jpg'),
(6, 4, 1, 4600000, 50, 'YN-NNF1000Z-VANG-3U', 'nanoflare1000z.jpg'),
(6, 4, 2, 4600000, 100, 'YN-NNF1000Z-VANG-4U', 'nanoflare1000z.jpg'),
(7, 1, 1, 4489000, 50, 'YN-NNF700PRO-DEN-4U', 'nanoflare700pro.jpg'),
(8, 3, 1, 4100000, 50, 'YN-ARC11PRO-DO-3U', 'arcsaber11pro.jpg'),
(8, 3, 2, 4100000, 100, 'YN-ARC11PRO-DO-4U', 'arcsaber11pro.jpg'),

(9, 2, 1, 4300000, 100, 'LN-AER9000C-XANH-3U', 'lining_aero9000c.jpg'),
(9, 2, 2, 4300000, 100, 'LN-AER9000C-XANH-4U', 'lining_aero9000c.jpg'),
(10, 7, 3, 4300000, 100, 'LN-AER9000I-TIM-5U', 'lining_aero9000i.jpg'),
(11, 6, 2, 3200000, 100, 'LN-TEC7-TRANG-4U', 'lining_tectonic7.jpg'),
(12, 2, 2, 4100000, 40, 'LN-AX90-XANH-4U', 'lining_axforce90max.jpg'),
(13, 1, 1, 3900000, 40, 'LN-AX80-DEN-3U', 'lining_axforce80.jpg'),
(13, 1, 2, 3900000, 40, 'LN-AX80-DEN-4U', 'lining_axforce80.jpg'),
(13, 1, 3, 3900000, 40, 'LN-AX80-DEN-5U', 'lining_axforce80.jpg'),
(14, 1, 2, 3100000, 40, 'LN-CALIBAR600-VANG-4U', 'lining_calibar600.jpg'),
(15, 3, 1, 4200000, 40, 'LN-BLADEX800-DO-3U', 'lining_bladex800.jpg'),
(15, 3, 2, 4200000, 40, 'LN-BLADEX800-DO-4U', 'lining_bladex800.jpg'),
(15, 1, 1, 4200000, 40, 'LN-BLADEX800-XANH-3U', 'lining_bladex800_xanh.jpg'),
(15, 2, 2, 4200000, 40, 'LN-BLADEX800-XANH-4U', 'lining_bladex800_xanh.jpg'),
(16, 6, 1, 3500000, 40, 'LN-TEC9-TRANG-3U', 'lining_tectonic9.jpg'),
(16, 6, 2, 3500000, 40, 'LN-TEC9-TRANG-4U', 'lining_tectonic9.jpg'),
(16, 6, 3, 3500000, 40, 'LN-TEC9-TRANG-5U', 'lining_tectonic9.jpg'),

(17, 1, 1, 4100000, 40, 'VT-ARS100XULTRA-DEN-3U', 'victor_as100x_ultra.jpg'),
(17, 1, 2, 4100000, 40, 'VT-ARS100XULTRA-DEN-4U', 'victor_as100x_ultra.jpg'),
(18, 3, 1, 3500000, 40, 'VT-RYUGA-METALLIC-DO-3U', 'victor_ryuga_metallic.jpg'),
(18, 3, 2, 3500000, 40, 'VT-RYUGA-METALLIC-DO-4U', 'victor_ryuga_metallic.jpg'),
(19, 2, 1, 3200000, 40, 'VT-BS12PRO-XANH-3U', 'victor_brs12_pro.jpg'),
(19, 2, 2, 3200000, 40, 'VT-BS12PRO-XANH-4U', 'victor_brs12_pro.jpg'),
(20, 1, 1, 2850000, 40, 'VT-JS10-DEN-3U', 'victor_js10.jpg'),
(20, 1, 2, 2850000, 40, 'VT-JS10-DEN-4U', 'victor_js10.jpg'),
(21, 9, 1, 3800000, 40, 'VT-DX12-CAM-3U', 'victor_dx12.jpg'),
(21, 9, 2, 3800000, 40, 'VT-DX12-CAM-4U', 'victor_dx12.jpg'),
(22, 6, 2, 2150000, 40, 'VT-THRUSTER-F-CLAW-TRANG-4U', 'victor_tfclaw.jpg'),

(23, 1, 2, 4800000, 40, 'MIZUNO-F10POWER-DEN-4U', 'mizuno_f10power.jpg'),
(24, 1, 2, 4800000, 40, 'MIZUNO-F10QUICK-DEN-4U', 'mizuno_f10quick.jpg'),
(25, 1, 1, 4990000, 40, 'MIZUNO-JPX-RESERVE-EDITION-DEN-3U', 'mizuno_jpx_reserve.jpg'),
(25, 1, 2, 4990000, 40, 'MIZUNO-JPX-RESERVE-EDITION-DEN-4U', 'mizuno_jpx_reserve.jpg'),
(26, 1, 2, 3599000, 40, 'MIZUNO-F70-DEN-4U', 'mizuno_fortius70.jpg'),
(27, 1, 2, 4500000, 40, 'MIZUNO-ALTIUS-01SPEEDLIMITED-DEN-4U', 'mizuno_altius01speedlimited.jpg'),

(28, 6, 14, 2800000, 30, 'YN-SHB65Z4-TRANG-35', 'yonex_65z4.jpg'),
(28, 6, 15, 2800000, 30, 'YN-SHB65Z4-TRANG-36', 'yonex_65z4.jpg'),
(28, 6, 16, 2800000, 30, 'YN-SHB65Z4-TRANG-37', 'yonex_65z4.jpg'),
(28, 6, 17, 2800000, 30, 'YN-SHB65Z4-TRANG-38', 'yonex_65z4.jpg'),
(28, 6, 18, 2800000, 30, 'YN-SHB65Z4-TRANG-39', 'yonex_65z4.jpg'),
(28, 6, 19, 2800000, 30, 'YN-SHB65Z4-TRANG-40', 'yonex_65z4.jpg'),
(28, 6, 20, 2800000, 30, 'YN-SHB65Z4-TRANG-41', 'yonex_65z4.jpg'),
(28, 6, 21, 2800000, 30, 'YN-SHB65Z4-TRANG-42', 'yonex_65z4.jpg'),
(28, 6, 22, 2800000, 30, 'YN-SHB65Z4-TRANG-43', 'yonex_65z4.jpg'),
(28, 6, 23, 2800000, 30, 'YN-SHB65Z4-TRANG-44', 'yonex_65z4.jpg'),
(28, 6, 24, 2800000, 30, 'YN-SHB65Z4-TRANG-45', 'yonex_65z4.jpg'),
(28, 6, 25, 2800000, 30, 'YN-SHB65Z4-TRANG-46', 'yonex_65z4.jpg'),
(28, 6, 26, 2800000, 30, 'YN-SHB65Z4-TRANG-47', 'yonex_65z4.jpg'),
(29, 6, 14, 3100000, 30, 'YN-ECLIPSONZ3-TRANG-35', 'yonex_eclipsion_trang_z3.jpg'),
(29, 6, 15, 3100000, 30, 'YN-ECLIPSONZ3-TRANG-36', 'yonex_eclipsion_trang_z3.jpg'),
(29, 6, 16, 3100000, 30, 'YN-ECLIPSONZ3-TRANG-37', 'yonex_eclipsion_trang_z3.jpg'),
(29, 6, 17, 3100000, 30, 'YN-ECLIPSONZ3-TRANG-38', 'yonex_eclipsion_trang_z3.jpg'),
(29, 6, 18, 3100000, 30, 'YN-ECLIPSONZ3-TRANG-39', 'yonex_eclipsion_trang_z3.jpg'),
(29, 6, 19, 3100000, 30, 'YN-ECLIPSONZ3-TRANG-40', 'yonex_eclipsion_trang_z3.jpg'),
(29, 6, 20, 3100000, 30, 'YN-ECLIPSONZ3-TRANG-41', 'yonex_eclipsion_trang_z3.jpg'),
(29, 6, 21, 3100000, 30, 'YN-ECLIPSONZ3-TRANG-42', 'yonex_eclipsion_trang_z3.jpg'),
(29, 6, 22, 3100000, 30, 'YN-ECLIPSONZ3-TRANG-43', 'yonex_eclipsion_trang_z3.jpg'),
(29, 6, 23, 3100000, 30, 'YN-ECLIPSONZ3-TRANG-44', 'yonex_eclipsion_trang_z3.jpg'),
(29, 6, 24, 3100000, 30, 'YN-ECLIPSONZ3-TRANG-45', 'yonex_eclipsion_trang_z3.jpg'),
(29, 6, 25, 3100000, 30, 'YN-ECLIPSONZ3-TRANG-46', 'yonex_eclipsion_trang_z3.jpg'),
(29, 6, 26, 3100000, 30, 'YN-ECLIPSONZ3-TRANG-47', 'yonex_eclipsion_trang_z3.jpg'),
(29, 2, 14, 3100000, 30, 'YN-ECLIPSONZ3-XANH-35', 'yonex_eclipsion_xanh_z3.jpg'),
(29, 2, 15, 3100000, 30, 'YN-ECLIPSONZ3-XANH-36', 'yonex_eclipsion_xanh_z3.jpg'),
(29, 2, 16, 3100000, 30, 'YN-ECLIPSONZ3-XANH-37', 'yonex_eclipsion_xanh_z3.jpg'),
(29, 2, 17, 3100000, 30, 'YN-ECLIPSONZ3-XANH-38', 'yonex_eclipsion_xanh_z3.jpg'),
(29, 2, 18, 3100000, 30, 'YN-ECLIPSONZ3-XANH-39', 'yonex_eclipsion_xanh_z3.jpg'),
(29, 2, 19, 3100000, 30, 'YN-ECLIPSONZ3-XANH-40', 'yonex_eclipsion_xanh_z3.jpg'),
(29, 2, 20, 3100000, 30, 'YN-ECLIPSONZ3-XANH-41', 'yonex_eclipsion_xanh_z3.jpg'),
(29, 2, 21, 3100000, 30, 'YN-ECLIPSONZ3-XANH-42', 'yonex_eclipsion_xanh_z3.jpg'),
(29, 2, 22, 3100000, 30, 'YN-ECLIPSONZ3-XANH-43', 'yonex_eclipsion_xanh_z3.jpg'),
(29, 2, 23, 3100000, 30, 'YN-ECLIPSONZ3-XANH-44', 'yonex_eclipsion_xanh_z3.jpg'),
(29, 2, 24, 3100000, 30, 'YN-ECLIPSONZ3-XANH-45', 'yonex_eclipsion_xanh_z3.jpg'),
(29, 2, 25, 3100000, 30, 'YN-ECLIPSONZ3-XANH-46', 'yonex_eclipsion_xanh_z3.jpg'),
(29, 2, 26, 3100000, 30, 'YN-ECLIPSONZ3-XANH-47', 'yonex_eclipsion_xanh_z3.jpg'),
(30, 1, 14, 3000000, 30, 'YN-AERUSZ2-DEN-35', 'yonex_aerus_z2_den.jpg'),
(30, 1, 15, 3000000, 30, 'YN-AERUSZ2-DEN-36', 'yonex_aerus_z2_den.jpg'),
(30, 1, 16, 3000000, 30, 'YN-AERUSZ2-DEN-37', 'yonex_aerus_z2_den.jpg'),
(30, 1, 17, 3000000, 30, 'YN-AERUSZ2-DEN-38', 'yonex_aerus_z2_den.jpg'),
(30, 1, 18, 3000000, 30, 'YN-AERUSZ2-DEN-39', 'yonex_aerus_z2_den.jpg'),
(30, 1, 19, 3000000, 30, 'YN-AERUSZ2-DEN-40', 'yonex_aerus_z2_den.jpg'),
(30, 1, 20, 3000000, 30, 'YN-AERUSZ2-DEN-41', 'yonex_aerus_z2_den.jpg'),
(30, 1, 21, 3000000, 30, 'YN-AERUSZ2-DEN-42', 'yonex_aerus_z2_den.jpg'),
(30, 1, 22, 3000000, 30, 'YN-AERUSZ2-DEN-43', 'yonex_aerus_z2_den.jpg'),
(30, 1, 23, 3000000, 30, 'YN-AERUSZ2-DEN-44', 'yonex_aerus_z2_den.jpg'),
(30, 1, 24, 3000000, 30, 'YN-AERUSZ2-DEN-45', 'yonex_aerus_z2_den.jpg'),
(30, 1, 25, 3000000, 30, 'YN-AERUSZ2-DEN-46', 'yonex_aerus_z2_den.jpg'),
(30, 1, 26, 3000000, 30, 'YN-AERUSZ2-DEN-47', 'yonex_aerus_z2_den.jpg'),
(30, 5, 14, 3000000, 30, 'YN-AERUSZ2-BAC-35', 'yonex_aerus_z2_bac.jpg'),
(30, 5, 15, 3000000, 30, 'YN-AERUSZ2-BAC-36', 'yonex_aerus_z2_bac.jpg'),
(30, 5, 16, 3000000, 30, 'YN-AERUSZ2-BAC-37', 'yonex_aerus_z2_bac.jpg'),
(30, 5, 17, 3000000, 30, 'YN-AERUSZ2-BAC-38', 'yonex_aerus_z2_bac.jpg'),
(30, 5, 18, 3000000, 30, 'YN-AERUSZ2-BAC-39', 'yonex_aerus_z2_bac.jpg'),
(30, 5, 19, 3000000, 30, 'YN-AERUSZ2-BAC-40', 'yonex_aerus_z2_bac.jpg'),
(30, 5, 20, 3000000, 30, 'YN-AERUSZ2-BAC-41', 'yonex_aerus_z2_bac.jpg'),
(30, 5, 21, 3000000, 30, 'YN-AERUSZ2-BAC-42', 'yonex_aerus_z2_bac.jpg'),
(30, 5, 22, 3000000, 30, 'YN-AERUSZ2-BAC-43', 'yonex_aerus_z2_bac.jpg'),
(30, 5, 23, 3000000, 30, 'YN-AERUSZ2-BAC-44', 'yonex_aerus_z2_bac.jpg'),
(30, 5, 24, 3000000, 30, 'YN-AERUSZ2-BAC-45', 'yonex_aerus_z2_bac.jpg'),
(30, 5, 25, 3000000, 30, 'YN-AERUSZ2-BAC-46', 'yonex_aerus_z2_bac.jpg'),
(30, 5, 26, 3000000, 30, 'YN-AERUSZ2-BAC-47', 'yonex_aerus_z2_bac.jpg'),
(30, 8, 14, 3000000, 30, 'YN-AERUSZ2-XANHLA-35', 'yonex_aerus_z2_xanhla.jpg'),
(30, 8, 15, 3000000, 30, 'YN-AERUSZ2-XANHLA-36', 'yonex_aerus_z2_xanhla.jpg'),
(30, 8, 16, 3000000, 30, 'YN-AERUSZ2-XANHLA-37', 'yonex_aerus_z2_xanhla.jpg'),
(30, 8, 17, 3000000, 30, 'YN-AERUSZ2-XANHLA-38', 'yonex_aerus_z2_xanhla.jpg'),
(30, 8, 18, 3000000, 30, 'YN-AERUSZ2-XANHLA-39', 'yonex_aerus_z2_xanhla.jpg'),
(30, 8, 19, 3000000, 30, 'YN-AERUSZ2-XANHLA-40', 'yonex_aerus_z2_xanhla.jpg'),
(30, 8, 20, 3000000, 30, 'YN-AERUSZ2-XANHLA-41', 'yonex_aerus_z2_xanhla.jpg'),
(30, 8, 21, 3000000, 30, 'YN-AERUSZ2-XANHLA-42', 'yonex_aerus_z2_xanhla.jpg'),
(30, 8, 22, 3000000, 30, 'YN-AERUSZ2-XANHLA-43', 'yonex_aerus_z2_xanhla.jpg'),
(30, 8, 23, 3000000, 30, 'YN-AERUSZ2-XANHLA-44', 'yonex_aerus_z2_xanhla.jpg'),
(30, 8, 24, 3000000, 30, 'YN-AERUSZ2-XANHLA-45', 'yonex_aerus_z2_xanhla.jpg'),
(30, 8, 25, 3000000, 30, 'YN-AERUSZ2-XANHLA-46', 'yonex_aerus_z2_xanhla.jpg'),
(30, 8, 26, 3000000, 30, 'YN-AERUSZ2-XANHLA-47', 'yonex_aerus_z2_xanhla.jpg'),

(31, 1, 14, 3000000, 30, 'LN-AYAS012-1-DEN-35', 'lining_ayas012_den.jpg'),
(31, 1, 15, 3000000, 30, 'LN-AYAS012-1-DEN-36', 'lining_ayas012_den.jpg'),
(31, 1, 16, 3000000, 30, 'LN-AYAS012-1-DEN-37', 'lining_ayas012_den.jpg'),
(31, 1, 17, 3000000, 30, 'LN-AYAS012-1-DEN-38', 'lining_ayas012_den.jpg'),
(31, 1, 18, 3000000, 30, 'LN-AYAS012-1-DEN-39', 'lining_ayas012_den.jpg'),
(31, 1, 19, 3000000, 30, 'LN-AYAS012-1-DEN-40', 'lining_ayas012_den.jpg'),
(31, 1, 20, 3000000, 30, 'LN-AYAS012-1-DEN-41', 'lining_ayas012_den.jpg'),
(31, 1, 21, 3000000, 30, 'LN-AYAS012-1-DEN-42', 'lining_ayas012_den.jpg'),
(31, 1, 22, 3000000, 30, 'LN-AYAS012-1-DEN-43', 'lining_ayas012_den.jpg'),
(31, 1, 23, 3000000, 30, 'LN-AYAS012-1-DEN-44', 'lining_ayas012_den.jpg'),
(31, 1, 24, 3000000, 30, 'LN-AYAS012-1-DEN-45', 'lining_ayas012_den.jpg'),
(31, 1, 25, 3000000, 30, 'LN-AYAS012-1-DEN-46', 'lining_ayas012_den.jpg'),
(31, 1, 26, 3000000, 30, 'LN-AYAS012-1-DEN-47', 'lining_ayas012_den.jpg'),
(31, 6, 14, 3000000, 30, 'LN-AYAS012-1-TRANG-35', 'lining_ayas012_trang.jpg'),
(31, 6, 15, 3000000, 30, 'LN-AYAS012-1-TRANG-36', 'lining_ayas012_trang.jpg'),
(31, 6, 16, 3000000, 30, 'LN-AYAS012-1-TRANG-37', 'lining_ayas012_trang.jpg'),
(31, 6, 17, 3000000, 30, 'LN-AYAS012-1-TRANG-38', 'lining_ayas012_trang.jpg'),
(31, 6, 18, 3000000, 30, 'LN-AYAS012-1-TRANG-39', 'lining_ayas012_trang.jpg'),
(31, 6, 19, 3000000, 30, 'LN-AYAS012-1-TRANG-40', 'lining_ayas012_trang.jpg'),
(31, 6, 20, 3000000, 30, 'LN-AYAS012-1-TRANG-41', 'lining_ayas012_trang.jpg'),
(31, 6, 21, 3000000, 30, 'LN-AYAS012-1-TRANG-42', 'lining_ayas012_trang.jpg'),
(31, 6, 22, 3000000, 30, 'LN-AYAS012-1-TRANG-43', 'lining_ayas012_trang.jpg'),
(31, 6, 23, 3000000, 30, 'LN-AYAS012-1-TRANG-44', 'lining_ayas012_trang.jpg'),
(31, 6, 24, 3000000, 30, 'LN-AYAS012-1-TRANG-45', 'lining_ayas012_trang.jpg'),
(31, 6, 25, 3000000, 30, 'LN-AYAS012-1-TRANG-46', 'lining_ayas012_trang.jpg'),
(31, 6, 26, 3000000, 30, 'LN-AYAS012-1-TRANG-47', 'lining_ayas012_trang.jpg'),
(32, 6, 14, 2160000, 30, 'LN-AYZU017-1-TRANG-35', 'lining_ayzu017.jpg'),
(32, 6, 15, 2160000, 30, 'LN-AYZU017-1-TRANG-36', 'lining_ayzu017.jpg'),
(32, 6, 16, 2160000, 30, 'LN-AYZU017-1-TRANG-37', 'lining_ayzu017.jpg'),
(32, 6, 17, 2160000, 30, 'LN-AYZU017-1-TRANG-38', 'lining_ayzu017.jpg'),
(32, 6, 18, 2160000, 30, 'LN-AYZU017-1-TRANG-39', 'lining_ayzu017.jpg'),
(32, 6, 19, 2160000, 30, 'LN-AYZU017-1-TRANG-40', 'lining_ayzu017.jpg'),
(32, 6, 20, 2160000, 30, 'LN-AYZU017-1-TRANG-41', 'lining_ayzu017.jpg'),
(32, 6, 21, 2160000, 30, 'LN-AYZU017-1-TRANG-42', 'lining_ayzu017.jpg'),
(32, 6, 22, 2160000, 30, 'LN-AYZU017-1-TRANG-43', 'lining_ayzu017.jpg'),
(32, 6, 23, 2160000, 30, 'LN-AYZU017-1-TRANG-44', 'lining_ayzu017.jpg'),
(32, 6, 24, 2160000, 30, 'LN-AYZU017-1-TRANG-45', 'lining_ayzu017.jpg'),
(32, 6, 25, 2160000, 30, 'LN-AYZU017-1-TRANG-46', 'lining_ayzu017.jpg'),
(32, 6, 26, 2160000, 30, 'LN-AYZU017-1-TRANG-47', 'lining_ayzu017.jpg'),
(33, 10, 14, 2450000, 30, 'LN-AYAS018-6-HONG-35', 'lining_ayas018.jpg'),
(33, 10, 15, 2450000, 30, 'LN-AYAS018-6-HONG-36', 'lining_ayas018.jpg'),
(33, 10, 16, 2450000, 30, 'LN-AYAS018-6-HONG-37', 'lining_ayas018.jpg'),
(33, 10, 17, 2450000, 30, 'LN-AYAS018-6-HONG-38', 'lining_ayas018.jpg'),
(33, 10, 18, 2450000, 30, 'LN-AYAS018-6-HONG-39', 'lining_ayas018.jpg'),
(33, 10, 19, 2450000, 30, 'LN-AYAS018-6-HONG-40', 'lining_ayas018.jpg'),
(33, 10, 20, 2450000, 30, 'LN-AYAS018-6-HONG-41', 'lining_ayas018.jpg'),
(33, 10, 21, 2450000, 30, 'LN-AYAS018-6-HONG-42', 'lining_ayas018.jpg'),
(33, 10, 22, 2450000, 30, 'LN-AYAS018-6-HONG-43', 'lining_ayas018.jpg'),
(33, 10, 23, 2450000, 30, 'LN-AYAS018-6-HONG-44', 'lining_ayas018.jpg'),
(33, 10, 24, 2450000, 30, 'LN-AYAS018-6-HONG-45', 'lining_ayas018.jpg'),
(33, 10, 25, 2450000, 30, 'LN-AYAS018-6-HONG-46', 'lining_ayas018.jpg'),
(33, 10, 26, 2450000, 30, 'LN-AYAS018-6-HONG-47', 'lining_ayas018.jpg'),

(34, 1, 14, 2190000, 30, 'VT-A970ACE-DEN-35', 'victor_a970.jpg'),
(34, 1, 15, 2190000, 30, 'VT-A970ACE-DEN-36', 'victor_a970.jpg'),
(34, 1, 16, 2190000, 30, 'VT-A970ACE-DEN-37', 'victor_a970.jpg'),
(34, 1, 17, 2190000, 30, 'VT-A970ACE-DEN-38', 'victor_a970.jpg'),
(34, 1, 18, 2190000, 30, 'VT-A970ACE-DEN-39', 'victor_a970.jpg'),
(34, 1, 19, 2190000, 30, 'VT-A970ACE-DEN-40', 'victor_a970.jpg'),
(34, 1, 20, 2190000, 30, 'VT-A970ACE-DEN-41', 'victor_a970.jpg'),
(34, 1, 21, 2190000, 30, 'VT-A970ACE-DEN-42', 'victor_a970.jpg'),
(34, 1, 22, 2190000, 30, 'VT-A970ACE-DEN-43', 'victor_a970.jpg'),
(34, 1, 23, 2190000, 30, 'VT-A970ACE-DEN-44', 'victor_a970.jpg'),
(34, 1, 24, 2190000, 30, 'VT-A970ACE-DEN-45', 'victor_a970.jpg'),
(34, 1, 25, 2190000, 30, 'VT-A970ACE-DEN-46', 'victor_a970.jpg'),
(34, 1, 26, 2190000, 30, 'VT-A970ACE-DEN-47', 'victor_a970.jpg'),
(35, 3, 14, 2140000, 30, 'VT-P9200III-DO-35', 'victor_p9200iii.jpg'),
(35, 3, 15, 2140000, 30, 'VT-P9200III-DO-36', 'victor_p9200iii.jpg'),
(35, 3, 16, 2140000, 30, 'VT-P9200III-DO-37', 'victor_p9200iii.jpg'),
(35, 3, 17, 2140000, 30, 'VT-P9200III-DO-38', 'victor_p9200iii.jpg'),
(35, 3, 18, 2140000, 30, 'VT-P9200III-DO-39', 'victor_p9200iii.jpg'),
(35, 3, 19, 2140000, 30, 'VT-P9200III-DO-40', 'victor_p9200iii.jpg'),
(35, 3, 20, 2140000, 30, 'VT-P9200III-DO-41', 'victor_p9200iii.jpg'),
(35, 3, 21, 2140000, 30, 'VT-P9200III-DO-42', 'victor_p9200iii.jpg'),
(35, 3, 22, 2140000, 30, 'VT-P9200III-DO-43', 'victor_p9200iii.jpg'),
(35, 3, 23, 2140000, 30, 'VT-P9200III-DO-44', 'victor_p9200iii.jpg'),
(35, 3, 24, 2140000, 30, 'VT-P9200III-DO-45', 'victor_p9200iii.jpg'),
(35, 3, 25, 2140000, 30, 'VT-P9200III-DO-46', 'victor_p9200iii.jpg'),
(35, 3, 26, 2140000, 30, 'VT-P9200III-DO-47', 'victor_p9200iii.jpg'),

(36, 6, 14, 2750000, 30, 'MIZUNO-WAVECLWANEO2-TRANG-35', 'mizuno_waveclaw_neo2_trang.jpg'),
(36, 6, 15, 2750000, 30, 'MIZUNO-WAVECLWANEO2-TRANG-36', 'mizuno_waveclaw_neo2_trang.jpg'),
(36, 6, 16, 2750000, 30, 'MIZUNO-WAVECLWANEO2-TRANG-37', 'mizuno_waveclaw_neo2_trang.jpg'),
(36, 6, 17, 2750000, 30, 'MIZUNO-WAVECLWANEO2-TRANG-38', 'mizuno_waveclaw_neo2_trang.jpg'),
(36, 6, 18, 2750000, 30, 'MIZUNO-WAVECLWANEO2-TRANG-39', 'mizuno_waveclaw_neo2_trang.jpg'),
(36, 6, 19, 2750000, 30, 'MIZUNO-WAVECLWANEO2-TRANG-40', 'mizuno_waveclaw_neo2_trang.jpg'),
(36, 6, 20, 2750000, 30, 'MIZUNO-WAVECLWANEO2-TRANG-41', 'mizuno_waveclaw_neo2_trang.jpg'),
(36, 6, 21, 2750000, 30, 'MIZUNO-WAVECLWANEO2-TRANG-42', 'mizuno_waveclaw_neo2_trang.jpg'),
(36, 6, 22, 2750000, 30, 'MIZUNO-WAVECLWANEO2-TRANG-43', 'mizuno_waveclaw_neo2_trang.jpg'),
(36, 6, 23, 2750000, 30, 'MIZUNO-WAVECLWANEO2-TRANG-44', 'mizuno_waveclaw_neo2_trang.jpg'),
(36, 6, 24, 2750000, 30, 'MIZUNO-WAVECLWANEO2-TRANG-45', 'mizuno_waveclaw_neo2_trang.jpg'),
(36, 6, 25, 2750000, 30, 'MIZUNO-WAVECLWANEO2-TRANG-46', 'mizuno_waveclaw_neo2_trang.jpg'),
(36, 6, 26, 2750000, 30, 'MIZUNO-WAVECLWANEO2-TRANG-47', 'mizuno_waveclaw_neo2_trang.jpg'),
(36, 2, 14, 2750000, 30, 'MIZUNO-WAVECLWANEO2-XANH-35', 'mizuno_waveclaw_neo2_xanh.jpg'),
(36, 2, 15, 2750000, 30, 'MIZUNO-WAVECLWANEO2-XANH-36', 'mizuno_waveclaw_neo2_xanh.jpg'),
(36, 2, 16, 2750000, 30, 'MIZUNO-WAVECLWANEO2-XANH-37', 'mizuno_waveclaw_neo2_xanh.jpg'),
(36, 2, 17, 2750000, 30, 'MIZUNO-WAVECLWANEO2-XANH-38', 'mizuno_waveclaw_neo2_xanh.jpg'),
(36, 2, 18, 2750000, 30, 'MIZUNO-WAVECLWANEO2-XANH-39', 'mizuno_waveclaw_neo2_xanh.jpg'),
(36, 2, 19, 2750000, 30, 'MIZUNO-WAVECLWANEO2-XANH-40', 'mizuno_waveclaw_neo2_xanh.jpg'),
(36, 2, 20, 2750000, 30, 'MIZUNO-WAVECLWANEO2-XANH-41', 'mizuno_waveclaw_neo2_xanh.jpg'),
(36, 2, 21, 2750000, 30, 'MIZUNO-WAVECLWANEO2-XANH-42', 'mizuno_waveclaw_neo2_xanh.jpg'),
(36, 2, 22, 2750000, 30, 'MIZUNO-WAVECLWANEO2-XANH-43', 'mizuno_waveclaw_neo2_xanh.jpg'),
(36, 2, 23, 2750000, 30, 'MIZUNO-WAVECLWANEO2-XANH-44', 'mizuno_waveclaw_neo2_xanh.jpg'),
(36, 2, 24, 2750000, 30, 'MIZUNO-WAVECLWANEO2-XANH-45', 'mizuno_waveclaw_neo2_xanh.jpg'),
(36, 2, 25, 2750000, 30, 'MIZUNO-WAVECLWANEO2-XANH-46', 'mizuno_waveclaw_neo2_xanh.jpg'),
(36, 2, 26, 2750000, 30, 'MIZUNO-WAVECLWANEO2-XANH-47', 'mizuno_waveclaw_neo2_xanh.jpg'),
(37, 6, 14, 3900000, 30, 'MIZUNO-WAVEFANGPRO-TRANG-35', 'mizuno_fangpro.jpg'),
(37, 6, 15, 3900000, 30, 'MIZUNO-WAVEFANGPRO-TRANG-36', 'mizuno_fangpro.jpg'),
(37, 6, 16, 3900000, 30, 'MIZUNO-WAVEFANGPRO-TRANG-37', 'mizuno_fangpro.jpg'),
(37, 6, 17, 3900000, 30, 'MIZUNO-WAVEFANGPRO-TRANG-38', 'mizuno_fangpro.jpg'),
(37, 6, 18, 3900000, 30, 'MIZUNO-WAVEFANGPRO-TRANG-39', 'mizuno_fangpro.jpg'),
(37, 6, 19, 3900000, 30, 'MIZUNO-WAVEFANGPRO-TRANG-40', 'mizuno_fangpro.jpg'),
(37, 6, 20, 3900000, 30, 'MIZUNO-WAVEFANGPRO-TRANG-41', 'mizuno_fangpro.jpg'),
(37, 6, 21, 3900000, 30, 'MIZUNO-WAVEFANGPRO-TRANG-42', 'mizuno_fangpro.jpg'),
(37, 6, 22, 3900000, 30, 'MIZUNO-WAVEFANGPRO-TRANG-43', 'mizuno_fangpro.jpg'),
(37, 6, 23, 3900000, 30, 'MIZUNO-WAVEFANGPRO-TRANG-44', 'mizuno_fangpro.jpg'),
(37, 6, 24, 3900000, 30, 'MIZUNO-WAVEFANGPRO-TRANG-45', 'mizuno_fangpro.jpg'),
(37, 6, 25, 3900000, 30, 'MIZUNO-WAVEFANGPRO-TRANG-46', 'mizuno_fangpro.jpg'),
(37, 6, 26, 3900000, 30, 'MIZUNO-WAVEFANGPRO-TRANG-47', 'mizuno_fangpro.jpg'),

--Áo/Quần
(38,6,4,119000,15,'YN-TRM3089-TRANG-S','yonex_trm3089.jpg'),
(38,6,5,119000,17,'YN-TRM3089-TRANG-M','yonex_trm3089.jpg'),
(38,6,6,119000,12,'YN-TRM3089-TRANG-L','yonex_trm3089.jpg'),
(38,6,7,119000,20,'YN-TRM3089-TRANG-XL','yonex_trm3089.jpg'),
(38,6,8,119000,8,'YN-TRM3089-TRANG-2XL','yonex_trm3089.jpg'),
(39,8,4,169000,18,'YN-TRM3053-XANHLA-S','yonex_trm3053.jpg'),
(39,8,5,169000,13,'YN-TRM3053-XANHLA-M','yonex_trm3053.jpg'),
(39,8,6,169000,14,'YN-TRM3053-XANHLA-L','yonex_trm3053.jpg'),
(39,8,7,169000,8,'YN-TRM3053-XANHLA-XL','yonex_trm3053.jpg'),
(39,8,8,169000,10,'YN-TRM3053-XANHLA-2XL','yonex_trm3053.jpg'),
(40,1,4,139000,7,'YN-TSM3085-DEN-S','yonex_tsm3085.jpg'),
(40,1,5,139000,7,'YN-TSM3085-DEN-M','yonex_tsm3085.jpg'),
(40,1,6,139000,7,'YN-TSM3085-DEN-L','yonex_tsm3085.jpg'),
(40,1,7,139000,7,'YN-TSM3085-DEN-XL','yonex_tsm3085.jpg'),

(41,6,4,130000,10,'LN-A421-TRANG-S','lining_a421.jpg'),
(41,6,5,130000,11,'LN-A421-TRANG-M','lining_a421.jpg'),
(41,6,6,130000,5,'LN-A421-TRANG-L','lining_a421.jpg'),
(41,6,7,130000,11,'LN-A421-TRANG-XL','lining_a421.jpg'),
(41,6,8,130000,13,'LN-A421-TRANG-2XL','lining_a421.jpg'),
(42,3,4,130000,10,'LN-3175-DO-S','lining_3715.jpg'),
(42,3,5,130000,10,'LN-3175-DO-M','lining_3715.jpg'),
(42,3,6,130000,10,'LN-3175-DO-L','lining_3715.jpg'),
(42,3,7,130000,10,'LN-3175-DO-XL','lining_3715.jpg'),
(42,3,8,130000,10,'LN-3175-DO-2XL','lining_3715.jpg'),
(43,6,4,110000,12,'LN-Q21-TRANG-S','lining_q21.jpg'),
(43,6,5,110000,12,'LN-Q21-TRANG-M','lining_q21.jpg'),
(43,6,6,110000,12,'LN-Q21-TRANG-L','lining_q21.jpg'),
(43,6,7,110000,12,'LN-Q21-TRANG-XL','lining_q21.jpg');
GO

INSERT INTO ThongSoVot (MaChiTiet, DoCanBang, TrongLuong, DoCung, ChieuDai, SucCang)
VALUES 
(1, N'Nặng đầu', '3U (85-89g)', N'Cứng', '675mm', '21-29 lbs'),
(2, N'Nặng đầu', '4U (80-84g)', N'Cứng', '675mm', '20-28 lbs'),
(3, N'Nặng đầu', '3U (85-89g)', N'Cứng', '675mm', '21-29 lbs'),
(4, N'Nặng đầu', '4U (80-84g)', N'Cứng', '675mm', '20-28 lbs'),
(5, N'Hơi nặng đầu', '3U (85-89g)', N'Cứng', '670mm', '21-29 lbs'),
(6, N'Hơi nặng đầu', '4U (80-84g)', N'Cứng', '670mm', '20-28 lbs'),
(7, N'Nặng đầu', '3U (85-89g)', N'Cứng', '675mm', '21-29 lbs'),
(8, N'Nặng đầu', '4U (80-84g)', N'Cứng', '675mm', '20-28 lbs'),
(9, N'Nặng đầu', '3U (85-89g)', N'Cứng', '675mm', '21-29 lbs'),
(10, N'Nặng đầu', '4U (80-84g)', N'Cứng', '675mm', '20-28 lbs'),
(11, N'Hơi nặng đầu', '3U (85-89g)', N'Trung bình', '675mm', '21-29 lbs'),
(12, N'Hơi nặng đầu', '4U (80-84g)', N'Trung bình', '675mm', '20-28 lbs'),
(13, N'Nhẹ đầu', '3U (85-89g)', N'Rất cứng', '675mm', '21-29 lbs'),
(14, N'Nhẹ đầu', '4U (80-84g)', N'Rất cứng', '675mm', '20-28 lbs'),
(15, N'Nhẹ đầu', '3U (85-89g)', N'Trung bình', '675mm', '21-29 lbs'),
(16, N'Cân bằng', '3U (85-89g)', N'Cứng', '675mm', '19-27 lbs'),
(17, N'Cân bằng', '4U (80-84g)', N'Cứng', '675mm', '19-27 lbs'),
(18, N'Nặng đầu', '3U (85-89g)', N'Cứng', '675mm', '22-30 lbs'),
(19, N'Nặng đầu', '4U (80-84g)', N'Cứng', '675mm', '21-29 lbs'),
(20, N'Nhẹ đầu', '5U (75-79g)', N'Dẻo', '675mm', '20-28 lbs'),
(21, N'Cân bằng', '4U (80-84g)', N'Trung bình', '675mm', '20-28 lbs'),
(22, N'Rất nặng đầu', '4U (80-84g)', N'Cứng', '675mm', '22-30 lbs'),
(23, N'Nặng đầu', '3U (85-89g)', N'Trung bình-Cứng', '675mm', '22-30 lbs'),
(24, N'Nặng đầu', '4U (80-84g)', N'Trung bình-Cứng', '675mm', '21-29 lbs'),
(25, N'Nặng đầu', '5U (75-79g)', N'Trung bình-Cứng', '675mm', '20-28 lbs'),
(26, N'Hơi nặng đầu', '4U (80-84g)', N'Trung bình', '675mm', '20-28 lbs'),
(27, N'Cân bằng', '3U (85-89g)', N'Cứng', '675mm', '22-30 lbs'),
(28, N'Cân bằng', '4U (80-84g)', N'Cứng', '675mm', '21-29 lbs'),
(29, N'Cân bằng', '3U (85-89g)', N'Cứng', '675mm', '22-30 lbs'),
(30, N'Cân bằng', '4U (80-84g)', N'Cứng', '675mm', '21-29 lbs'),
(31, N'Nặng đầu', '3U (85-89g)', N'Cứng', '675mm', '22-30 lbs'),
(32, N'Nặng đầu', '4U (80-84g)', N'Cứng', '675mm', '21-29 lbs'),
(33, N'Nặng đầu', '5U (75-79g)', N'Cứng', '675mm', '20-28 lbs'),
(34, N'Cân bằng', '3U (85-89g)', N'Cứng', '675mm', '21-29 lbs'),
(35, N'Cân bằng', '4U (80-84g)', N'Cứng', '675mm', '20-28 lbs'),
(36, N'Nặng đầu', '3U (85-89g)', N'Cứng', '675mm', '21-29 lbs'),
(37, N'Nặng đầu', '4U (80-84g)', N'Cứng', '675mm', '20-28 lbs'),
(38, N'Cân bằng', '3U (85-89g)', N'Trung bình-Cứng', '675mm', '21-29 lbs'),
(39, N'Cân bằng', '4U (80-84g)', N'Trung bình-Cứng', '675mm', '20-28 lbs'),
(40, N'Cân bằng', '3U (85-89g)', N'Cứng', '675mm', '21-29 lbs'),
(41, N'Cân bằng', '4U (80-84g)', N'Cứng', '675mm', '20-28 lbs'),
(42, N'Cân bằng', '3U (85-89g)', N'Trung bình-Cứng', '675mm', '21-29 lbs'),
(43, N'Cân bằng', '4U (80-84g)', N'Trung bình-Cứng', '675mm', '20-28 lbs'),
(44, N'Nặng đầu', '4U (80-84g)', N'Trung bình', '675mm', '20-28 lbs'),
(45, N'Nặng đầu', '4U (80-84g)', N'Cứng', '675mm', '23-27 lbs'),
(46, N'Hơi nặng đầu', '4U (80-84g)', N'Cứng', '675mm', '23-27 lbs'),
(47, N'Nặng đầu', '3U (85-89g)', N'Cứng', '675mm', '22-30 lbs'),
(48, N'Nặng đầu', '4U (80-84g)', N'Cứng', '675mm', '21-29 lbs'),
(49, N'Nặng đầu', '4U (80-84g)', N'Trung bình', '675mm', '20-28 lbs'),
(50, N'Cân bằng', '4U (80-84g)', N'Trung bình', '675mm', '20-28 lbs');
GO

-- =====================================
-- Hào
-- =====================================
CREATE PROCEDURE ThemDonHang
    @MaKhachHang INT,
    @DiaChi NVARCHAR(255),
    @SoDienThoai VARCHAR(15),
    @GhiChu NVARCHAR(500),
    @MaDonHang_OUT INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO DonHang (MaKhachHang, DiaChiGiaoHang, SoDienThoaiNhanHang, GhiChu, TongTien, TongTienSauGiam, NgayDat, TrangThai)
    VALUES (@MaKhachHang, @DiaChi, @SoDienThoai, @GhiChu, 0, 0, GETDATE(), N'Chờ xác nhận');
    SET @MaDonHang_OUT = SCOPE_IDENTITY();
END;
GO

CREATE FUNCTION TinhTongTienDonHang (@MaDonHang INT)
RETURNS DECIMAL(15,2)
AS
BEGIN
    DECLARE @TongTien DECIMAL(15,2);
    SELECT @TongTien = SUM(SoLuong * DonGia)
    FROM ChiTietDonHang
    WHERE MaDonHang = @MaDonHang;
    RETURN ISNULL(@TongTien, 0);
END;
GO

CREATE TRIGGER CapNhatTongTien_AfterInsert
ON ChiTietDonHang
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        DECLARE @MaDonHang INT;
        SELECT @MaDonHang = MaDonHang FROM INSERTED;
        BEGIN TRANSACTION;
        UPDATE DonHang
        SET TongTien = dbo.TinhTongTienDonHang(@MaDonHang),
            TongTienSauGiam = dbo.TinhTongTienDonHang(@MaDonHang) - ISNULL(TienGiam,0)
        WHERE MaDonHang = @MaDonHang;
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        ROLLBACK TRANSACTION;
        PRINT N'Lỗi khi cập nhật tổng tiền: ' + ERROR_MESSAGE();
    END CATCH
END;
GO

CREATE PROCEDURE KiemTraDonHangChuaThanhToan
AS
BEGIN
    BEGIN TRY
        BEGIN TRANSACTION;
        DECLARE @MaDonHang INT, @TenKhach NVARCHAR(100), @TongTien DECIMAL(15,2);
        DECLARE DonHangCursor CURSOR FOR
            SELECT d.MaDonHang, k.HoTen, d.TongTien
            FROM DonHang d
            JOIN KhachHang k ON d.MaKhachHang = k.MaKhachHang
            WHERE d.TrangThai = N'Đang xử lý';
        OPEN DonHangCursor;
        FETCH NEXT FROM DonHangCursor INTO @MaDonHang, @TenKhach, @TongTien;
        WHILE @@FETCH_STATUS = 0
        BEGIN
            PRINT N'Đơn hàng #' + CAST(@MaDonHang AS NVARCHAR(10))
                + N' - Khách: ' + @TenKhach
                + N' - Tổng: ' + CAST(@TongTien AS NVARCHAR(20));
            FETCH NEXT FROM DonHangCursor INTO @MaDonHang, @TenKhach, @TongTien;
        END;
        CLOSE DonHangCursor;
        DEALLOCATE DonHangCursor;
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        ROLLBACK TRANSACTION;
        PRINT N'Lỗi khi duyệt đơn hàng chưa thanh toán: ' + ERROR_MESSAGE();
    END CATCH
END;
GO

-- =====================================
-- Trúc
-- =====================================
CREATE PROCEDURE ThemSanPhamKhuyenMai
    @TenSanPham NVARCHAR(100),
    @MoTa NVARCHAR(MAX),
    @GiaGoc DECIMAL(15,2),
    @HinhAnhDaiDien VARCHAR(255),
    @MaLoai INT,
    @MaNhaCungCap INT,
    @MaHang INT,
    @MaKhuyenMai INT = NULL,
    @CoSize BIT = 0,
    @CoMau BIT = 0
AS
BEGIN
    SET NOCOUNT ON;
    IF @MaKhuyenMai IS NOT NULL
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM KhuyenMai WHERE MaKhuyenMai = @MaKhuyenMai)
        BEGIN
            RAISERROR(N'Khuyến mãi không tồn tại!', 16, 1);
            RETURN;
        END
    END
    INSERT INTO SanPham (TenSanPham, MoTa, GiaGoc, HinhAnhDaiDien, MaLoai, MaNhaCungCap, MaHang, MaKhuyenMai, CoSize, CoMau)
    VALUES (@TenSanPham, @MoTa, @GiaGoc, @HinhAnhDaiDien, @MaLoai, @MaNhaCungCap, @MaHang, @MaKhuyenMai, @CoSize, @CoMau);
    PRINT N'Thêm sản phẩm thành công!';
END
GO

SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

CREATE FUNCTION [dbo].[GiaSauKhuyenMai](@MaSanPham INT)
RETURNS DECIMAL(15,2)
AS
BEGIN
    DECLARE @GiaGoc DECIMAL(15,2);
    DECLARE @PhanTramGiam INT;
    DECLARE @GiamToiDa DECIMAL(15,2);
    DECLARE @NgayBatDau DATETIME;
    DECLARE @NgayKetThuc DATETIME;
    DECLARE @GiaSauGiam DECIMAL(15,2);

    SELECT TOP 1 
        @GiaGoc = sp.GiaGoc,
        @PhanTramGiam = km.PhanTramGiam,
        @GiamToiDa = km.GiamToiDa,
        @NgayBatDau = km.NgayBatDau,
        @NgayKetThuc = km.NgayKetThuc
    FROM SanPham sp
    LEFT JOIN KhuyenMai km ON sp.MaKhuyenMai = km.MaKhuyenMai
    WHERE sp.MaSanPham = @MaSanPham;

    SET @GiaSauGiam = ISNULL(@GiaGoc, 0);

    DECLARE @Now DATETIME = GETDATE();
    DECLARE @TienGiam DECIMAL(15,2) = 0;
    
    IF @NgayKetThuc IS NOT NULL AND CAST(@NgayKetThuc AS TIME) = '00:00:00'
    BEGIN
        SET @NgayKetThuc = DATEADD(SECOND, -1, DATEADD(DAY, 1, @NgayKetThuc));
    END

    IF (@PhanTramGiam IS NOT NULL AND @PhanTramGiam > 0)
       AND (@NgayBatDau IS NULL OR @NgayBatDau <= @Now)
       AND (@NgayKetThuc IS NULL OR @NgayKetThuc >= @Now)
    BEGIN
        SET @TienGiam = @GiaGoc * (@PhanTramGiam / 100.0);
        IF (@GiamToiDa IS NOT NULL AND @GiamToiDa > 0 AND @TienGiam > @GiamToiDa)
        BEGIN
            SET @TienGiam = @GiamToiDa;
        END
        SET @GiaSauGiam = @GiaGoc - @TienGiam;
    END

    RETURN @GiaSauGiam;
END
GO

CREATE TRIGGER trg_SanPham_ResetKhuyenMaiHetHan
ON SanPham
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @AffectedProducts TABLE (MaSanPham INT);
    INSERT INTO @AffectedProducts(MaSanPham)
    SELECT i.MaSanPham
    FROM inserted i
    JOIN KhuyenMai km ON i.MaKhuyenMai = km.MaKhuyenMai
    WHERE km.NgayKetThuc < CONVERT(date, GETDATE());
    IF EXISTS (SELECT 1 FROM @AffectedProducts)
    BEGIN
        UPDATE SanPham
        SET MaKhuyenMai = NULL
        WHERE MaSanPham IN (SELECT MaSanPham FROM @AffectedProducts);
        PRINT N'Cảnh báo: Một số sản phẩm đã được gán khuyến mãi đã hết hạn. Đã tự động gỡ khuyến mãi.';
    END
END
GO

CREATE TABLE LichSuThayDoiGia (
    MaLichSu INT PRIMARY KEY IDENTITY(1,1),
    MaChiTiet INT NOT NULL,
    GiaCu DECIMAL(15,2) NOT NULL,
    GiaMoi DECIMAL(15,2) NOT NULL,
    SoLuongCu INT NOT NULL,
    SoLuongMoi INT NOT NULL,
    ThoiGianThayDoi DATETIME DEFAULT GETDATE(),
    NguoiThayDoi NVARCHAR(100) DEFAULT SYSTEM_USER,
    FOREIGN KEY (MaChiTiet) REFERENCES ChiTietSanPham(MaChiTiet)
);
GO

CREATE TABLE LogLoiGiaoTac (
    MaLog INT PRIMARY KEY IDENTITY(1,1),
    MaChiTiet INT,
    Loi NVARCHAR(1000),
    ThoiGian DATETIME DEFAULT GETDATE(),
    NguoiThucHien NVARCHAR(100) DEFAULT SYSTEM_USER
);
GO

CREATE PROCEDURE CapNhatGiaVaTonKho
    @MaChiTiet INT,
    @GiaBanMoi DECIMAL(15,2),
    @SoLuongTonMoi INT,
    @MucCoLap NVARCHAR(20) = 'READ_COMMITTED'
AS
BEGIN
    DECLARE @RetryCount INT = 0
    DECLARE @MaxRetries INT = 3
    DECLARE @DeadlockPriority NVARCHAR(20) = 'LOW'
    
    WHILE @RetryCount < @MaxRetries
    BEGIN
        BEGIN TRY
            IF @MucCoLap = 'READ_UNCOMMITTED'
                SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED
            ELSE IF @MucCoLap = 'READ_COMMITTED'
                SET TRANSACTION ISOLATION LEVEL READ COMMITTED
            ELSE IF @MucCoLap = 'REPEATABLE_READ'
                SET TRANSACTION ISOLATION LEVEL REPEATABLE READ
            ELSE IF @MucCoLap = 'SERIALIZABLE'
                SET TRANSACTION ISOLATION LEVEL SERIALIZABLE
            
            IF @DeadlockPriority = 'HIGH'
                SET DEADLOCK_PRIORITY HIGH
            ELSE
                SET DEADLOCK_PRIORITY LOW
            
            BEGIN TRANSACTION
            
            DECLARE @GiaCu DECIMAL(15,2), @SoLuongCu INT
            
            SELECT @GiaCu = GiaBan, @SoLuongCu = SoLuongTon
            FROM ChiTietSanPham WITH (UPDLOCK, ROWLOCK)
            WHERE MaChiTiet = @MaChiTiet
            
            IF @GiaBanMoi < 0 OR @SoLuongTonMoi < 0
            BEGIN
                RAISERROR(N'Giá và số lượng không được âm', 16, 1)
            END
            
            UPDATE ChiTietSanPham 
            SET GiaBan = @GiaBanMoi
            WHERE MaChiTiet = @MaChiTiet
            
            UPDATE ChiTietSanPham 
            SET SoLuongTon = @SoLuongTonMoi
            WHERE MaChiTiet = @MaChiTiet
            
            INSERT INTO LichSuThayDoiGia (MaChiTiet, GiaCu, GiaMoi, SoLuongCu, SoLuongMoi)
            VALUES (@MaChiTiet, @GiaCu, @GiaBanMoi, @SoLuongCu, @SoLuongTonMoi)
            
            COMMIT TRANSACTION
            
            PRINT N'Thành công! Isolation: ' + @MucCoLap + N', Retry: ' + CAST(@RetryCount AS NVARCHAR)
            RETURN 0
            
        END TRY
        BEGIN CATCH
            DECLARE @ErrorNumber INT = ERROR_NUMBER()
            DECLARE @ErrorMessage NVARCHAR(4000) = ERROR_MESSAGE()
            
            IF XACT_STATE() <> 0
                ROLLBACK TRANSACTION
            
            IF @ErrorNumber = 1205 
            BEGIN
                SET @RetryCount = @RetryCount + 1
                IF @RetryCount < @MaxRetries
                BEGIN
                    PRINT N'Deadlock! Thử lại lần ' + CAST(@RetryCount AS NVARCHAR) + N' sau 1 giây...'
                    WAITFOR DELAY '00:00:01'
                    CONTINUE
                END
                ELSE
                BEGIN
                    PRINT N'Thất bại sau ' + CAST(@MaxRetries AS NVARCHAR) + N' lần thử'
                    RETURN -1
                END
            END
            ELSE
            BEGIN
                PRINT N'Lỗi: ' + @ErrorMessage
                RETURN -1
            END
        END CATCH
    END
    
    RETURN -1
END
GO

-- =====================================
-- Uyên
-- =====================================
CREATE PROCEDURE ThemTaiKhoanMoi
    @TenDangNhap VARCHAR(50),
    @MatKhau VARCHAR(255),
    @Email VARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @MaQuyenMacDinh INT;
    SELECT @MaQuyenMacDinh = MaQuyen FROM PhanQuyen WHERE TenQuyen = N'Khách hàng';
    IF @MaQuyenMacDinh IS NULL
    BEGIN
        INSERT INTO PhanQuyen (TenQuyen) VALUES (N'Khách hàng');
        SET @MaQuyenMacDinh = SCOPE_IDENTITY();
    END
    INSERT INTO TaiKhoan (TenDangNhap, MatKhau, Email, MaQuyen)
    VALUES (@TenDangNhap, @MatKhau, @Email, @MaQuyenMacDinh);
    PRINT N'Tạo tài khoản mới thành công!';
END
GO

-- Ứng dụng xác minh mật khẩu PBKDF2 trong PasswordHash.Verify.

CREATE TRIGGER KiemTraEmailTrung
ON TaiKhoan
FOR INSERT, UPDATE
AS
BEGIN
    IF EXISTS (
        SELECT Email
        FROM TaiKhoan
        WHERE Email IN (SELECT Email FROM inserted)
        GROUP BY Email
        HAVING COUNT(*) > 1
    )
    BEGIN
        RAISERROR (N'Email này đã tồn tại! Không thể thêm hoặc cập nhật.', 16, 1);
        ROLLBACK TRANSACTION;
    END
END
GO

-- =====================================
-- Tiên
-- =====================================
CREATE PROCEDURE THEMPHANHOI
    @NoiDung NVARCHAR(300),
    @DanhGia INT,
    @MaKH INT,
    @MaSP INT
AS    
BEGIN
    SET NOCOUNT ON;
    IF @DanhGia IS NULL OR @DanhGia < 1 OR @DanhGia > 5
    BEGIN
        RAISERROR(N'Lỗi: Đánh giá không hợp lệ (phải nằm trong khoảng từ 1 sao đến 5 sao)', 16, 1)
        RETURN
    END
    IF NOT EXISTS(SELECT 1 FROM KhachHang WHERE MaKhachHang = @MaKH)
    BEGIN
        RAISERROR(N'Lỗi: Không tìm thấy khách hàng này.', 16, 1)
        RETURN
    END
    IF NOT EXISTS(SELECT 1 FROM SanPham WHERE MaSanPham = @MaSP)
    BEGIN    
        RAISERROR(N'Lỗi: Không tìm thấy sản phẩm.', 16, 1)
        RETURN
    END   
    INSERT INTO PhanHoi (NoiDung, NgayPhanHoi, DanhGia, MaKhachHang, MaSanPham)
    VALUES (@NoiDung, GETDATE(), @DanhGia, @MaKH, @MaSP)
    SELECT N'Thêm phản hồi thành công' AS ThongBao
END
GO
exec THEMPHANHOI 
    @NoiDung = N'Đơn hàng 1: Vợt chơi rất tốt, chơi cực đã',
    @DanhGia = 2,
    @MaKH = 1, 
    @MaSP = 2;
select * from PhanHoi where MaKhachHang=1
GO
CREATE FUNCTION TrungBinhDanhGia (@MaSP int)
RETURNS DECIMAL(4,2)
AS 
BEGIN 
    DECLARE @DiemTB DECIMAL(4,2)
    SELECT @DiemTB = AVG(CAST(DanhGia AS DECIMAL(3,2)))
    FROM PhanHoi
    WHERE MaSanPham = @MaSP
    IF @DiemTB IS NULL
        SET @DiemTB = 0.0
    RETURN @DiemTB
END
GO

SELECT sp.MaSanPham, TenSanPham, dbo.TrungBinhDanhGia(sp.MaSanPham) AS DiemTrungBinh
FROM SanPham sp;
SELECT * FROM PhanHoi;
GO
CREATE TRIGGER XoaKhachHang_XoaPhanHoi
ON KhachHang
INSTEAD OF DELETE
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRAN;
        DELETE FROM PhanHoi WHERE MaKhachHang IN (SELECT MaKhachHang FROM deleted);
        DELETE FROM GioHang WHERE MaKhachHang IN (SELECT MaKhachHang FROM deleted);
        DELETE FROM ChiTietDonHang
        WHERE MaDonHang IN (
            SELECT MaDonHang FROM DonHang
            WHERE MaKhachHang IN (SELECT MaKhachHang FROM deleted)
        );
        DELETE FROM DonHang WHERE MaKhachHang IN (SELECT MaKhachHang FROM deleted);
        DELETE FROM KhachHang WHERE MaKhachHang IN (SELECT MaKhachHang FROM deleted);
        COMMIT TRAN;
        PRINT N'Đã xóa khách hàng và dữ liệu liên quan thành công.';
    END TRY
    BEGIN CATCH
        ROLLBACK TRAN;
        PRINT N'Lỗi khi xóa khách hàng: ' + ERROR_MESSAGE();
    END CATCH
END;
GO
select * from PhanHoi where MaKhachHang=3
-- NOTE: Demo xóa KhachHang đã chuyển xuống cuối file để không ảnh hưởng INSERT mẫu
GO
Create PROCEDURE SP_ThongBaoDanhGiaThap
AS
BEGIN
    SELECT 
        PH.MaPhanHoi, PH.NoiDung, PH.DanhGia, PH.MaKhachHang,
        KH.HoTen, SP.TenSanPham
    FROM PhanHoi PH
    JOIN KhachHang KH ON PH.MaKhachHang = KH.MaKhachHang
    JOIN SanPham SP ON PH.MaSanPham = SP.MaSanPham
    WHERE PH.DanhGia <= 2
    ORDER BY PH.MaPhanHoi DESC;
END
GO
declare cs_DuyetPhanHoi cursor
for
select MaPhanHoi, NoiDung, DanhGia, MaKhachHang
from PhanHoi
where DanhGia <= 2

open cs_DuyetPhanHoi
declare @MaPH int, @NoiDung nvarchar(255), @DanhGia int, @MaKH int

fetch next from cs_DuyetPhanHoi into @MaPH, @NoiDung, @DanhGia, @MaKH
while @@FETCH_STATUS = 0
begin
    print N'Cảnh báo: Phản hồi mã sản phẩm ' + cast(@MaPH as varchar(10))
        + N' của khách hàng ' + cast(@MaKH as varchar(10))
        + N' có đánh giá thấp (' + cast(@DanhGia as varchar(10)) + N').';
    print N'Nội dung: ' + isnull(@NoiDung, N'[Không có nội dung]');
    
    fetch next from cs_DuyetPhanHoi into @MaPH, @NoiDung, @DanhGia, @MaKH
end

close cs_DuyetPhanHoi
deallocate cs_DuyetPhanHoi
go
-- =====================================
-- THỐNG KÊ DOANH THU
-- =====================================
GO -- Bắt buộc có GO để tách batch
CREATE OR ALTER FUNCTION Tong_SPDaBan(@MaSP INT)
RETURNS TABLE
AS
RETURN
(
    SELECT 
        sp.TenSanPham, 
        ISNULL(SUM(ctdh.SoLuong), 0) AS TongSoLuongBan
    FROM SanPham sp
    INNER JOIN ChiTietSanPham ctsp ON sp.MaSanPham = ctsp.MaSanPham
    INNER JOIN ChiTietDonHang ctdh ON ctdh.MaChiTietSanPham = ctsp.MaChiTiet
    WHERE sp.MaSanPham = @MaSP
    GROUP BY sp.TenSanPham
);
GO

-- CÁCH GỌI ĐÚNG: Bạn phải truyền ID sản phẩm vào ngoặc
SELECT * FROM dbo.Tong_SPDaBan(1); -- Thay số 1 bằng mã SP bạn muốn kiểm tra
GO
CREATE PROC ThongKeDoanhThuThang_Nam @Thang INT, @Nam INT
AS
BEGIN
    SELECT 
        MONTH(dh.NgayDat) AS Thang,
        YEAR(dh.NgayDat) AS Nam,
        SUM(dh.TongTienSauGiam) AS TongDoanhThu,
        COUNT(dh.MaDonHang) AS SoLuongDon
    FROM DonHang dh
    
    WHERE MONTH(dh.NgayDat) = @Thang AND YEAR(dh.NgayDat) = @Nam
          AND dh.TrangThai IN (N'Đã hoàn thành', N'Đã thanh toán bằng MoMo', N'Đã thanh toán MoMo', N'Đã thanh toán MoMo (mô phỏng)')
    GROUP BY MONTH(dh.NgayDat), YEAR(dh.NgayDat)
END
DECLARE @NamHienTai INT = YEAR(GETDATE());
DECLARE @ThangHienTai INT = MONTH(GETDATE());
EXEC ThongKeDoanhThuThang_Nam @Thang = @ThangHienTai, @Nam = @NamHienTai;
GO
CREATE PROC ThongKeDoanhThu_Quy
    @Nam INT
AS
BEGIN
    SELECT 
        DATEPART(QUARTER, NgayDat) AS Quy,
        YEAR(NgayDat) AS Nam,
        SUM(TongTienSauGiam) AS TongDoanhThu,
        COUNT(MaDonHang) AS SoLuongDon
    FROM DonHang
    
    WHERE YEAR(NgayDat) = @Nam
          AND TrangThai IN (N'Đã hoàn thành', N'Đã thanh toán bằng MoMo', N'Đã thanh toán MoMo', N'Đã thanh toán MoMo (mô phỏng)')
    GROUP BY DATEPART(QUARTER, NgayDat), YEAR(NgayDat)
    ORDER BY Quy;
END
GO

CREATE PROCEDURE ThongKeDoanhThuNam
    @Nam INT
AS
BEGIN
    SELECT 
        YEAR(NgayDat) AS Nam,
        SUM(TongTienSauGiam) AS TongDoanhThu,
        COUNT(MaDonHang) AS SoLuongDon
    FROM DonHang
    
    WHERE YEAR(NgayDat) = @Nam
          AND TrangThai IN (N'Đã hoàn thành', N'Đã thanh toán bằng MoMo', N'Đã thanh toán MoMo', N'Đã thanh toán MoMo (mô phỏng)')
    GROUP BY YEAR(NgayDat)
END
GO

CREATE PROCEDURE ThongKeDoanhThuTheoThang
    @Nam INT
AS
BEGIN
    SELECT 
        MONTH(NgayDat) AS Thang,
        SUM(TongTienSauGiam) AS TongDoanhThu
    FROM DonHang
    
    WHERE YEAR(NgayDat) = @Nam
          AND TrangThai IN (N'Đã hoàn thành', N'Đã thanh toán bằng MoMo', N'Đã thanh toán MoMo', N'Đã thanh toán MoMo (mô phỏng)')
    GROUP BY MONTH(NgayDat)
    ORDER BY Thang
END
GO

CREATE TRIGGER trg_DoanhThuCuaHang
ON DonHang
AFTER UPDATE
AS
BEGIN
    IF UPDATE(TrangThai)
    BEGIN
        DECLARE @TongDoanhThu DECIMAL(15,2)
        SET @TongDoanhThu = (
            SELECT SUM(TongTienSauGiam)
            FROM DonHang
            WHERE TrangThai = N'Đã hoàn thành'
        )
        PRINT N'Tổng doanh thu cửa hàng hiện tại: ' + CAST(@TongDoanhThu AS NVARCHAR) + 'VND'
    END
END;
GO

-- CURSOR: Duyệt doanh thu của cửa hàng từng tháng trong năm
DECLARE cur_DoanhThu CURSOR
FOR SELECT MONTH(NgayDat), SUM(TongTienSauGiam)
    FROM DonHang
    WHERE YEAR(NgayDat) = YEAR(GETDATE()) AND TrangThai = N'Đã hoàn thành'
    GROUP BY MONTH(NgayDat)

OPEN cur_DoanhThu

DECLARE @Thang INT, @DoanhThu DECIMAL(15,2)
FETCH NEXT FROM cur_DoanhThu INTO @Thang, @DoanhThu

PRINT N'Báo cáo doanh thu năm ' + CAST(YEAR(GETDATE()) AS NVARCHAR(4)) + N':'
WHILE @@FETCH_STATUS = 0
BEGIN
    PRINT N'Tháng ' + CAST(@Thang AS NVARCHAR) + ' : ' 
          + CAST(@DoanhThu AS NVARCHAR)
    FETCH NEXT FROM cur_DoanhThu INTO @Thang, @DoanhThu
END

CLOSE cur_DoanhThu
DEALLOCATE cur_DoanhThu
GO
-- =====================================

-- ĐƠN HÀNG QUÝ 1 (tháng 1)
INSERT INTO DonHang (MaKhachHang, TrangThai, TongTien, TongTienSauGiam, DiaChiGiaoHang, SoDienThoaiNhanHang, NgayDat)
VALUES (3, N'Đã hoàn thành', 4500000, 4500000, N'123 Nguyễn Trãi, Q.1, TP.HCM', N'0901234567', DATEFROMPARTS(YEAR(GETDATE()), 1, 10));
DECLARE @DH_Q1A INT = SCOPE_IDENTITY();
INSERT INTO ChiTietDonHang (MaDonHang, MaChiTietSanPham, SoLuong, DonGia, ThanhTien)
VALUES (@DH_Q1A, 2, 1, 4500000, 4500000);

INSERT INTO DonHang (MaKhachHang, TrangThai, TongTien, TongTienSauGiam, DiaChiGiaoHang, SoDienThoaiNhanHang, NgayDat)
VALUES (4, N'Đã hoàn thành', 4799000, 4799000, N'456 Lê Lợi, Q.3, TP.HCM', N'0909876543', DATEFROMPARTS(YEAR(GETDATE()), 2, 14));
DECLARE @DH_Q1B INT = SCOPE_IDENTITY();
INSERT INTO ChiTietDonHang (MaDonHang, MaChiTietSanPham, SoLuong, DonGia, ThanhTien)
VALUES (@DH_Q1B, 4, 1, 4799000, 4799000);

INSERT INTO DonHang (MaKhachHang, TrangThai, TongTien, TongTienSauGiam, DiaChiGiaoHang, SoDienThoaiNhanHang, NgayDat)
VALUES (3, N'Đã hoàn thành', 3900000, 3900000, N'123 Nguyễn Trãi, Q.1, TP.HCM', N'0901234567', DATEFROMPARTS(YEAR(GETDATE()), 3, 20));
DECLARE @DH_Q1C INT = SCOPE_IDENTITY();
INSERT INTO ChiTietDonHang (MaDonHang, MaChiTietSanPham, SoLuong, DonGia, ThanhTien)
VALUES (@DH_Q1C, 11, 1, 3900000, 3900000);

-- ĐƠN HÀNG QUÝ 2 (tháng 4, 5, 6)
INSERT INTO DonHang (MaKhachHang, TrangThai, TongTien, TongTienSauGiam, DiaChiGiaoHang, SoDienThoaiNhanHang, NgayDat)
VALUES (4, N'Đã hoàn thành', 4600000, 4600000, N'456 Lê Lợi, Q.3, TP.HCM', N'0909876543', DATEFROMPARTS(YEAR(GETDATE()), 4, 5));
DECLARE @DH_Q2A INT = SCOPE_IDENTITY();
INSERT INTO ChiTietDonHang (MaDonHang, MaChiTietSanPham, SoLuong, DonGia, ThanhTien)
VALUES (@DH_Q2A, 13, 1, 4600000, 4600000);

INSERT INTO DonHang (MaKhachHang, TrangThai, TongTien, TongTienSauGiam, DiaChiGiaoHang, SoDienThoaiNhanHang, NgayDat)
VALUES (3, N'Đã hoàn thành', 4100000, 4100000, N'123 Nguyễn Trãi, Q.1, TP.HCM', N'0901234567', DATEFROMPARTS(YEAR(GETDATE()), 5, 18));
DECLARE @DH_Q2B INT = SCOPE_IDENTITY();
INSERT INTO ChiTietDonHang (MaDonHang, MaChiTietSanPham, SoLuong, DonGia, ThanhTien)
VALUES (@DH_Q2B, 16, 1, 4100000, 4100000);

INSERT INTO DonHang (MaKhachHang, TrangThai, TongTien, TongTienSauGiam, DiaChiGiaoHang, SoDienThoaiNhanHang, NgayDat)
VALUES (4, N'Đã hoàn thành', 2800000, 2800000, N'456 Lê Lợi, Q.3, TP.HCM', N'0909876543', DATEFROMPARTS(YEAR(GETDATE()), 6, 1));
DECLARE @DH_Q2C INT = SCOPE_IDENTITY();
INSERT INTO ChiTietDonHang (MaDonHang, MaChiTietSanPham, SoLuong, DonGia, ThanhTien)
VALUES (@DH_Q2C, 49, 1, 2800000, 2800000);

-- ĐƠN HÀNG QUÝ 3 (tháng 7, 8, 9)
INSERT INTO DonHang (MaKhachHang, TrangThai, TongTien, TongTienSauGiam, DiaChiGiaoHang, SoDienThoaiNhanHang, NgayDat)
VALUES (3, N'Đã hoàn thành', 4300000, 4300000, N'123 Nguyễn Trãi, Q.1, TP.HCM', N'0901234567', DATEFROMPARTS(YEAR(GETDATE()), 7, 10));
DECLARE @DH_Q3A INT = SCOPE_IDENTITY();
INSERT INTO ChiTietDonHang (MaDonHang, MaChiTietSanPham, SoLuong, DonGia, ThanhTien)
VALUES (@DH_Q3A, 18, 1, 4300000, 4300000);

INSERT INTO DonHang (MaKhachHang, TrangThai, TongTien, TongTienSauGiam, DiaChiGiaoHang, SoDienThoaiNhanHang, NgayDat)
VALUES (4, N'Đã hoàn thành', 3200000, 3200000, N'456 Lê Lợi, Q.3, TP.HCM', N'0909876543', DATEFROMPARTS(YEAR(GETDATE()), 8, 22));
DECLARE @DH_Q3B INT = SCOPE_IDENTITY();
INSERT INTO ChiTietDonHang (MaDonHang, MaChiTietSanPham, SoLuong, DonGia, ThanhTien)
VALUES (@DH_Q3B, 39, 1, 3200000, 3200000);

-- ĐƠN HÀNG QUÝ 4 (tháng 10, 11, 12)
INSERT INTO DonHang (MaKhachHang, TrangThai, TongTien, TongTienSauGiam, DiaChiGiaoHang, SoDienThoaiNhanHang, NgayDat)
VALUES (3, N'Đã hoàn thành', 4800000, 4800000, N'123 Nguyễn Trãi, Q.1, TP.HCM', N'0901234567', DATEFROMPARTS(YEAR(GETDATE()), 10, 5));
DECLARE @DH_Q4A INT = SCOPE_IDENTITY();
INSERT INTO ChiTietDonHang (MaDonHang, MaChiTietSanPham, SoLuong, DonGia, ThanhTien)
VALUES (@DH_Q4A, 44, 1, 4800000, 4800000);

INSERT INTO DonHang (MaKhachHang, TrangThai, TongTien, TongTienSauGiam, DiaChiGiaoHang, SoDienThoaiNhanHang, NgayDat)
VALUES (4, N'Đã hoàn thành', 4990000, 4990000, N'456 Lê Lợi, Q.3, TP.HCM', N'0909876543', DATEFROMPARTS(YEAR(GETDATE()), 11, 15));
DECLARE @DH_Q4B INT = SCOPE_IDENTITY();
INSERT INTO ChiTietDonHang (MaDonHang, MaChiTietSanPham, SoLuong, DonGia, ThanhTien)
VALUES (@DH_Q4B, 45, 1, 4990000, 4990000);

-- ĐƠN HÀNG ĐANG XỬ LÝ (không ảnh hưởng thống kê)
INSERT INTO DonHang (MaKhachHang, TrangThai, TongTien, TongTienSauGiam, DiaChiGiaoHang, SoDienThoaiNhanHang, NgayDat)
VALUES (3, N'Đang xử lý', 4489000, 4489000, N'123 Nguyễn Trãi, Q.1, TP.HCM', N'0901234567', DATEFROMPARTS(YEAR(GETDATE()), 6, 1));

 --=====================================
-- THÊM THÀNH VIÊN & PHẢN HỒI MẪU
-- =====================================
INSERT INTO TaiKhoan (TenDangNhap, MatKhau, Email, MaQuyen)
VALUES ('levand', 'pbkdf2-sha256$600000$1DRkSemoOKjzosmBWimrwA==$qP7UBMVeQFGHU5miYGHswx0pCjYUCcwPn8tClNBMJ3w=', 'levand@gmail.com', 3);
GO
INSERT INTO KhachHang (HoTen, Email, SoDienThoai, DiaChi, MaTaiKhoan, NgayTao)
VALUES (N'Lê Văn D', 'levand@gmail.com', '0987654321', N'789 Trường Chinh, Q. Tân Bình, TP.HCM', 5, GETDATE());
GO

EXEC THEMPHANHOI
    @NoiDung = N'Chất lượng vợt tuyệt vời, đánh rất đầm tay và trợ lực tốt.',
    @DanhGia = 5,
    @MaKH = 3, 
    @MaSP = 2;
GO

-- =====================================
-- KIỂM TRA CUỐI (tuỳ chọn)
-- =====================================
DECLARE @NamBaoCao INT = YEAR(GETDATE());
EXEC ThongKeDoanhThu_Quy @Nam = @NamBaoCao;
EXEC ThongKeDoanhThuNam @Nam = @NamBaoCao;
EXEC ThongKeDoanhThuTheoThang @Nam = @NamBaoCao;
GO
-- Xem có đơn hàng nào không
SELECT COUNT(*) AS TongDon FROM DonHang
-- Bước 1: Update TrangThai cho đúng (thay 'Đã Giao', 'Hoàn Thành'... về chuẩn)
UPDATE DonHang 
SET TrangThai = N'Đã hoàn thành'
WHERE TrangThai IN (
    N'Hoàn Thành', N'Hoàn thành', N'Đã Giao', 
    N'đã hoàn thành', N'Hoàn thanh'
)

-- Bước 2: (Đã có đơn hàng Q1-Q4 đầy đủ ở trên, không cần INSERT thêm)
-- INSERT dự phòng này đã được comment out để tránh duplicate data

-- (UPDATE chuẩn hóa TrangThai đã thực hiện ở Bước 1 ở trên)
GO

USE QLDN_CAULONG;

-- Kiểm tra dữ liệu cuối
SELECT MaDonHang, NgayDat, TrangThai, TongTienSauGiam 
FROM DonHang
ORDER BY NgayDat;

-- =====================================
-- DEMO TRIGGER XóaKhachHang (chạy sau cùng - tuỳ chọn)
-- =====================================
-- Kiểm tra phản hồi của KH3 trước khi xóa
 SELECT * FROM PhanHoi WHERE MaKhachHang = 3;
 -- Không xóa dữ liệu demo khi khởi tạo. Xóa khách hàng chỉ là thao tác thử nghiệm riêng.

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

IF COL_LENGTH('dbo.TaiKhoan', 'DaAnDenMaTinNhan') IS NULL
    ALTER TABLE dbo.TaiKhoan ADD DaAnDenMaTinNhan BIGINT NULL;

-- Cac cap nhat dung chung cho ban khoi tao moi.
GO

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
GO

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

USE QLDN_CAULONG;
GO

-- Bổ sung mẫu phụ kiện theo ba loại đang có trong menu và thêm băng cổ tay.
-- Script có thể chạy lại: không tạo trùng tên sản phẩm hoặc SKU.
IF NOT EXISTS (SELECT 1 FROM LoaiSanPham WHERE TenLoai = N'Phụ kiện cầu lông')
    INSERT INTO LoaiSanPham (TenLoai, MoTa) VALUES (N'Phụ kiện cầu lông', N'Túi, balo và phụ kiện tập luyện cầu lông');

DECLARE @LoaiPhuKien INT = (SELECT TOP 1 MaLoai FROM LoaiSanPham WHERE TenLoai = N'Phụ kiện cầu lông');
DECLARE @NhaCungCap INT = (SELECT TOP 1 MaNhaCungCap FROM NhaCungCap ORDER BY MaNhaCungCap);
IF NOT EXISTS (SELECT 1 FROM Hang WHERE TenHang = N'Taro')
    INSERT INTO Hang (TenHang, QuocGia) VALUES (N'Taro', N'Việt Nam');
IF NOT EXISTS (SELECT 1 FROM Hang WHERE TenHang = N'VS')
    INSERT INTO Hang (TenHang, QuocGia) VALUES (N'VS', N'Đang cập nhật');
IF NOT EXISTS (SELECT 1 FROM Hang WHERE TenHang = N'Yasu')
    INSERT INTO Hang (TenHang, QuocGia) VALUES (N'Yasu', N'Đang cập nhật');
DECLARE @HangTaro INT = (SELECT TOP 1 MaHang FROM Hang WHERE TenHang = N'Taro');
DECLARE @HangVictor INT = (SELECT TOP 1 MaHang FROM Hang WHERE TenHang = N'Victor');
DECLARE @HangLining INT = (SELECT TOP 1 MaHang FROM Hang WHERE TenHang = N'Lining');
DECLARE @HangYonex INT = (SELECT TOP 1 MaHang FROM Hang WHERE TenHang = N'Yonex');

-- Thêm màu còn thiếu để dùng chung bộ chọn màu của trang chi tiết.
INSERT INTO MauSac (TenMau)
SELECT s.TenMau FROM (VALUES
    (N'Trắng vàng'), (N'Đen vàng'), (N'D - Cam đất'), (N'FB - Xanh đậm'),
    (N'JC - Tím'), (N'Q - Đỏ'), (N'U - Xanh ngọc'), (N'VK - Xám đen'),
    (N'Blue/White'), (N'Green/White'), (N'Purple/White')
) s(TenMau)
WHERE NOT EXISTS (SELECT 1 FROM MauSac m WHERE m.TenMau = s.TenMau);

DECLARE @BagProducts TABLE
(
    TenSanPham NVARCHAR(100), MoTa NVARCHAR(1000), Gia DECIMAL(15,2), Anh VARCHAR(255),
    TenHang NVARCHAR(100), SKUChinh VARCHAR(50)
);
INSERT INTO @BagProducts VALUES
(N'Túi đựng vợt Yonex Bag 92026 (GC)', N'Túi cầu lông Yonex Bag 92026 làm từ polyester, kích thước 75 x 26 x 33 cm, có 2 ngăn lớn chứa vợt, quần áo và phụ kiện cùng ngăn giày riêng. Có 6 màu lựa chọn.', 950000, 'yonex_92026_den_vang.jpg', N'Yonex', 'VNB021614-DV'),
(N'Túi đựng vợt Victor AG650', N'Túi đựng vợt Victor AG650 chất liệu polyester, kích thước 72 x 20 x 30 cm, gồm 2 ngăn lớn và 1 ngăn nhỏ; có ngăn đựng vợt và ngăn giày riêng. Có 6 màu lựa chọn.', 799000, 'victor_ag650_cam_dat.jpg', N'Victor', 'VNB029305-JC'),
(N'Túi đựng vợt Taro TR024-BAG01', N'Túi đựng vợt Taro TR024-BAG01 kích thước 78 x 32 x 24 cm, chất liệu da nhân tạo và vải. Thiết kế có ngăn vợt, ngăn phụ kiện, ngăn giày và túi lưới; có 3 màu lựa chọn.', 599000, 'taro_tr024_blue_white.jpg', N'Taro', 'VNB021689-PW');

-- Chuyển mẫu túi Yonex chung trước đó thành sản phẩm Bag 92026.
UPDATE p
SET p.TenSanPham = N'Túi đựng vợt Yonex Bag 92026 (GC)',
    p.MoTa = b.MoTa,
    p.GiaGoc = b.Gia,
    p.HinhAnhDaiDien = b.Anh,
    p.MaHang = h.MaHang,
    p.CoSize = 0,
    p.CoMau = 1
FROM SanPham p
JOIN ChiTietSanPham c ON c.MaSanPham = p.MaSanPham
JOIN @BagProducts b ON b.SKUChinh = 'VNB021614-DV'
JOIN Hang h ON h.TenHang = b.TenHang
WHERE c.SKU IN ('PK-TUI-YONEX-ACTIVE', 'VNB021614-DV');

UPDATE c
SET c.MaMau = (SELECT TOP 1 MaMau FROM MauSac WHERE TenMau = N'Đen vàng'),
    c.MaSize = NULL, c.GiaBan = 950000, c.SKU = 'VNB021614-DV',
    c.HinhAnh = 'yonex_92026_den_vang.jpg'
FROM ChiTietSanPham c
WHERE c.SKU IN ('PK-TUI-YONEX-ACTIVE', 'VNB021614-DV');

-- Đồng bộ các biến thể đã có sang tên hiển thị của danh mục "Túi đựng vợt".
UPDATE p
SET p.TenSanPham = b.TenSanPham, p.MoTa = b.MoTa, p.GiaGoc = b.Gia,
    p.HinhAnhDaiDien = b.Anh, p.MaHang = h.MaHang, p.CoSize = 0, p.CoMau = 1
FROM SanPham p
JOIN ChiTietSanPham c ON c.MaSanPham = p.MaSanPham
JOIN @BagProducts b ON b.SKUChinh = c.SKU
JOIN Hang h ON h.TenHang = b.TenHang
WHERE p.MaLoai = @LoaiPhuKien;

-- Dọn bản trống do lần đồng bộ tên trước, chỉ khi không có chi tiết/đánh giá.
DELETE p
FROM SanPham p
JOIN @BagProducts b ON b.TenSanPham = p.TenSanPham
WHERE p.MaLoai = @LoaiPhuKien
  AND NOT EXISTS (SELECT 1 FROM ChiTietSanPham c WHERE c.MaSanPham = p.MaSanPham)
  AND NOT EXISTS (SELECT 1 FROM PhanHoi r WHERE r.MaSanPham = p.MaSanPham);

INSERT INTO SanPham (TenSanPham, MoTa, GiaGoc, HinhAnhDaiDien, MaLoai, MaNhaCungCap, MaHang, MaKhuyenMai, CoSize, CoMau)
SELECT b.TenSanPham, b.MoTa, b.Gia, b.Anh, @LoaiPhuKien, @NhaCungCap, h.MaHang, NULL, 0, 1
FROM @BagProducts b
JOIN Hang h ON h.TenHang = b.TenHang
WHERE NOT EXISTS (SELECT 1 FROM SanPham p WHERE p.TenSanPham = b.TenSanPham AND p.MaLoai = @LoaiPhuKien);

UPDATE p
SET p.MoTa = b.MoTa, p.GiaGoc = b.Gia, p.HinhAnhDaiDien = b.Anh,
    p.MaHang = h.MaHang, p.CoSize = 0, p.CoMau = 1
FROM SanPham p
JOIN @BagProducts b ON b.TenSanPham = p.TenSanPham
JOIN Hang h ON h.TenHang = b.TenHang;

DECLARE @BagVariants TABLE
(
    TenSanPham NVARCHAR(100), TenMau NVARCHAR(50), Gia DECIMAL(15,2),
    SKU VARCHAR(50), Anh VARCHAR(255)
);
INSERT INTO @BagVariants VALUES
(N'Túi đựng vợt Yonex Bag 92026 (GC)', N'Trắng vàng', 950000, 'VNB021614-TV', 'yonex_92026_trang_vang.jpg'),
(N'Túi đựng vợt Yonex Bag 92026 (GC)', N'Đen vàng', 950000, 'VNB021614-DV', 'yonex_92026_den_vang.jpg'),
(N'Túi đựng vợt Yonex Bag 92026 (GC)', N'Cam', 950000, 'VNB021614-C', 'yonex_92026_cam.jpg'),
(N'Túi đựng vợt Yonex Bag 92026 (GC)', N'Đen', 950000, 'VNB021614-D', 'yonex_92026_den.jpg'),
(N'Túi đựng vợt Yonex Bag 92026 (GC)', N'Xanh dương', 950000, 'VNB021614-XD', 'yonex_92026_xanh_duong.jpg'),
(N'Túi đựng vợt Yonex Bag 92026 (GC)', N'Bạc', 950000, 'VNB021614-B', 'yonex_92026_bac.jpg'),
(N'Túi đựng vợt Victor AG650', N'D - Cam đất', 799000, 'VNB029305-D', 'victor_ag650_cam_dat.jpg'),
(N'Túi đựng vợt Victor AG650', N'FB - Xanh đậm', 679000, 'VNB029305-FB', 'victor_ag650_xanh_dam.jpg'),
(N'Túi đựng vợt Victor AG650', N'JC - Tím', 679000, 'VNB029305-JC', 'victor_ag650_tim.jpg'),
(N'Túi đựng vợt Victor AG650', N'Q - Đỏ', 691000, 'VNB029305-Q', 'victor_ag650_do.jpg'),
(N'Túi đựng vợt Victor AG650', N'U - Xanh ngọc', 700000, 'VNB029305-U', 'victor_ag650_xanh_ngoc.jpg'),
(N'Túi đựng vợt Victor AG650', N'VK - Xám đen', 700000, 'VNB029305-VK', 'victor_ag650_xam_den.jpg'),
(N'Túi đựng vợt Taro TR024-BAG01', N'Blue/White', 599000, 'VNB021689-BW', 'taro_tr024_blue_white.jpg'),
(N'Túi đựng vợt Taro TR024-BAG01', N'Green/White', 599000, 'VNB021689-GW', 'taro_tr024_green_white.jpg'),
(N'Túi đựng vợt Taro TR024-BAG01', N'Purple/White', 599000, 'VNB021689-PW', 'taro_tr024_purple_white.jpg');

UPDATE c
SET c.MaMau = m.MaMau, c.MaSize = NULL, c.GiaBan = v.Gia, c.HinhAnh = v.Anh
FROM ChiTietSanPham c
JOIN @BagVariants v ON v.SKU = c.SKU
JOIN MauSac m ON m.TenMau = v.TenMau;

INSERT INTO ChiTietSanPham (MaSanPham, MaMau, MaSize, GiaBan, SoLuongTon, SKU, HinhAnh)
SELECT p.MaSanPham, m.MaMau, NULL, v.Gia, 30, v.SKU, v.Anh
FROM @BagVariants v
JOIN SanPham p ON p.TenSanPham = v.TenSanPham AND p.MaLoai = @LoaiPhuKien
JOIN MauSac m ON m.TenMau = v.TenMau
WHERE NOT EXISTS (SELECT 1 FROM ChiTietSanPham c WHERE c.SKU = v.SKU);

-- Nâng mẫu balo Victor cũ lên đúng sản phẩm BR5081-HYQ.
UPDATE p
SET p.TenSanPham = N'Balo cầu lông Victor BR5081-HYQ chính hãng',
    p.MoTa = N'Balo Victor BR5081-HYQ màu Bright White, chất liệu Polyester kết hợp PU Leather, kích thước 32 x 20 x 48 cm. Thiết kế ngăn đựng vợt, ngăn giày, ngăn phụ kiện chống nhiệt và dây đeo điều chỉnh.',
    p.GiaGoc = 1400000,
    p.HinhAnhDaiDien = 'balo_victor_br5081_hyq.jpg',
    p.MaHang = @HangVictor
FROM SanPham p
JOIN ChiTietSanPham c ON c.MaSanPham = p.MaSanPham
WHERE c.SKU = 'PK-BALO-VICTOR-TEAM';

UPDATE ChiTietSanPham
SET SKU = 'VNB030648', GiaBan = 1400000, HinhAnh = 'balo_victor_br5081_hyq.jpg'
WHERE SKU = 'PK-BALO-VICTOR-TEAM';

-- Chuẩn hóa các mẫu balo này khi chạy lại script.
UPDATE p SET p.GiaGoc = s.Gia, p.MoTa = s.MoTa, p.HinhAnhDaiDien = s.Anh, p.MaHang = h.MaHang
FROM SanPham p
JOIN ChiTietSanPham c ON c.MaSanPham = p.MaSanPham
JOIN (VALUES
    ('VNB030648', N'Balo cầu lông Victor BR5081-HYQ chính hãng', N'Balo Victor BR5081-HYQ màu Bright White, chất liệu Polyester kết hợp PU Leather, kích thước 32 x 20 x 48 cm. Thiết kế ngăn đựng vợt, ngăn giày, ngăn phụ kiện chống nhiệt và dây đeo điều chỉnh.', 1400000, 'balo_victor_br5081_hyq.jpg', N'Victor'),
    ('VNB030740', N'Balo cầu lông Lining ABSW639-1 China Master 2026 chính hãng', N'Balo Lining China Master 2026, thiết kế unisex với ngăn đựng giày riêng. Chất liệu chính gồm 70% polyurethane và 30% polyester; lớp lót và các mảng phụ bằng polyester. Sản xuất tại Trung Quốc.', 990000, 'balo_lining_absw639_1.jpg', N'Lining'),
    ('VNB031029', N'Balo cầu lông Yonex BAGBA02612VE Dark Blue chính hãng', N'Balo Yonex màu Dark Blue, chất liệu PU và polyester, kích thước 31,5 x 21 x 48 cm, dung tích 29 lít. Có ngăn giày, ống đựng cầu, túi đựng bình nước, túi giặt, dây ngực và khóa kéo YKK. Sản xuất tại Trung Quốc.', 4319000, 'balo_yonex_bagba02612ve.jpg', N'Yonex'),
    ('VNB030073', N'Băng cổ tay VS VH8310 chính hãng', N'Băng hỗ trợ cổ tay VS VH8310 màu đen, size Oversize. Chất liệu vải OK ép xốp cao su Neoprene co giãn 4 chiều, có dây đai khóa dán Velcro bản rộng giúp điều chỉnh độ ôm và hỗ trợ cố định cổ tay.', 150000, 'bang_co_tay_vs_vh8310.jpg', N'VS'),
    ('VNB028892', N'Băng cổ tay Yasu 7937 chính hãng', N'Băng quấn cổ tay Yasu 7937 dạng xỏ ngón, freesize. Chất liệu Cloth và Leica, bản quấn rộng, khóa dán chắc chắn, bề mặt đục lỗ thoáng khí, hỗ trợ cố định và trợ lực cổ tay.', 60000, 'bang_co_tay_yasu_7937.jpg', N'Yasu'),
    ('VNB021356', N'Băng cổ tay Lining AQAH254-1', N'Băng cổ tay Lining AQAH254-1 phiên bản CH, chất liệu cotton thấm hút mồ hôi, co giãn và thoáng khí. Thiết kế áp suất nhẹ giúp cổ tay ổn định khi chơi cầu lông và các môn thể thao.', 110000, 'bang_co_tay_lining_aqah254_1.jpg', N'Lining')
) s(SKU, TenSanPham, MoTa, Gia, Anh, TenHang) ON s.SKU = c.SKU
JOIN Hang h ON h.TenHang = s.TenHang;

UPDATE ChiTietSanPham SET GiaBan = 1400000, HinhAnh = 'balo_victor_br5081_hyq.jpg' WHERE SKU = 'VNB030648';
UPDATE ChiTietSanPham SET GiaBan = 990000, HinhAnh = 'balo_lining_absw639_1.jpg' WHERE SKU = 'VNB030740';
UPDATE ChiTietSanPham SET GiaBan = 4319000, HinhAnh = 'balo_yonex_bagba02612ve.jpg' WHERE SKU = 'VNB031029';

-- Gỡ mẫu băng cổ tay Yonex cũ nếu chưa được dùng trong giao dịch hoặc dữ liệu lịch sử.
DELETE c
FROM ChiTietSanPham c
JOIN SanPham p ON p.MaSanPham = c.MaSanPham
WHERE p.TenSanPham = N'Băng cổ tay Yonex thể thao'
  AND c.SKU = 'PK-BANGTAY-YONEX-PAIR'
  AND NOT EXISTS (SELECT 1 FROM ChiTietDonHang d WHERE d.MaChiTietSanPham = c.MaChiTiet)
  AND NOT EXISTS (SELECT 1 FROM GioHang g WHERE g.MaChiTietSanPham = c.MaChiTiet)
  AND NOT EXISTS (SELECT 1 FROM LichSuThayDoiGia l WHERE l.MaChiTiet = c.MaChiTiet)
  AND NOT EXISTS (SELECT 1 FROM ThongSoVot t WHERE t.MaChiTiet = c.MaChiTiet)
  AND NOT EXISTS (SELECT 1 FROM PhanHoi r WHERE r.MaSanPham = p.MaSanPham);

DELETE p
FROM SanPham p
WHERE p.TenSanPham = N'Băng cổ tay Yonex thể thao'
  AND NOT EXISTS (SELECT 1 FROM ChiTietSanPham c WHERE c.MaSanPham = p.MaSanPham)
  AND NOT EXISTS (SELECT 1 FROM PhanHoi r WHERE r.MaSanPham = p.MaSanPham);

-- Chuyển sản phẩm grip mẫu trước đó sang đúng sản phẩm Taro Grip Y.
DECLARE @GripYLegacyId INT = (SELECT TOP 1 MaSanPham FROM SanPham WHERE TenSanPham = N'Dây cuốn cán Yonex Super Grap' AND MaLoai = @LoaiPhuKien);
IF @GripYLegacyId IS NOT NULL
BEGIN
    UPDATE SanPham
    SET TenSanPham = N'Quấn cán Taro Grip Y QC01-26 chính hãng',
        MoTa = N'Taro Grip Y QC01-26, PU cao cấp, kích thước 2,7 x 110 cm, dày 0,7 mm. Bề mặt êm, bám tốt và thấm hút mồ hôi; có nhiều màu lựa chọn.',
        GiaGoc = 10000,
        HinhAnhDaiDien = 'taro_grip_y_qc01_26.jpg',
        MaHang = @HangTaro
    WHERE MaSanPham = @GripYLegacyId;

    UPDATE ChiTietSanPham
    SET GiaBan = 10000,
        SKU = 'VNB030136',
        HinhAnh = 'taro_grip_y_qc01_26.webp'
    WHERE MaSanPham = @GripYLegacyId AND SKU = 'PK-QUANCAN-YONEX-SG';
END;

UPDATE ChiTietSanPham
    SET SKU = 'VNB030136', GiaBan = 10000, HinhAnh = 'taro_grip_y_qc01_26.jpg'
WHERE SKU = 'PK-TARO-GRIP-Y-QC01-26';
UPDATE ChiTietSanPham
    SET SKU = 'VNB030135', GiaBan = 15000, HinhAnh = 'taro_grip_x_qc01_26.jpg'
WHERE SKU = 'PK-TARO-GRIP-X-QC01-26';
UPDATE ChiTietSanPham SET HinhAnh = 'taro_grip_y_qc01_26.jpg' WHERE SKU = 'VNB030136';
UPDATE ChiTietSanPham SET HinhAnh = 'taro_grip_x_qc01_26.jpg' WHERE SKU = 'VNB030135';

-- Đảm bảo sản phẩm đang có được chuẩn hóa tên theo mục lọc "Dây cuốn cán".
UPDATE p
SET p.TenSanPham = N'Quấn cán Taro Grip Y QC01-26 chính hãng',
    p.MoTa = N'Taro Grip Y QC01-26, PU cao cấp, kích thước 2,7 x 110 cm, dày 0,7 mm. Bề mặt êm, bám tốt và thấm hút mồ hôi; có nhiều màu lựa chọn.',
    p.GiaGoc = 10000,
    p.HinhAnhDaiDien = 'taro_grip_y_qc01_26.jpg',
    p.MaHang = @HangTaro
FROM SanPham p
JOIN ChiTietSanPham c ON c.MaSanPham = p.MaSanPham
WHERE c.SKU = 'VNB030136';

UPDATE p
SET p.TenSanPham = N'Quấn cán Taro Grip X QC01-26 chính hãng',
    p.MoTa = N'Taro Grip X QC01-26, PU cao cấp, kích thước 2,7 x 110 cm, dày 0,6 mm. Bề mặt mềm, bám tốt và thấm hút mồ hôi; có nhiều màu lựa chọn.',
    p.GiaGoc = 15000,
    p.HinhAnhDaiDien = 'taro_grip_x_qc01_26.jpg',
    p.MaHang = @HangTaro
FROM SanPham p
JOIN ChiTietSanPham c ON c.MaSanPham = p.MaSanPham
WHERE c.SKU = 'VNB030135';

DECLARE @Seed TABLE
(
    TenSanPham NVARCHAR(100), MoTa NVARCHAR(500), Gia DECIMAL(15,2), Anh VARCHAR(255),
    TenHang NVARCHAR(100), SKU VARCHAR(50)
);
INSERT INTO @Seed VALUES
(N'Quấn cán Taro Grip Y QC01-26 chính hãng', N'Taro Grip Y QC01-26, PU cao cấp, kích thước 2,7 x 110 cm, dày 0,7 mm. Bề mặt êm, bám tốt và thấm hút mồ hôi; có nhiều màu lựa chọn.', 10000, 'taro_grip_y_qc01_26.jpg', N'Taro', 'VNB030136'),
(N'Quấn cán Taro Grip X QC01-26 chính hãng', N'Taro Grip X QC01-26, PU cao cấp, kích thước 2,7 x 110 cm, dày 0,6 mm. Bề mặt mềm, bám tốt và thấm hút mồ hôi; có nhiều màu lựa chọn.', 15000, 'taro_grip_x_qc01_26.jpg', N'Taro', 'VNB030135'),
(N'Balo cầu lông Victor BR5081-HYQ chính hãng', N'Balo Victor BR5081-HYQ màu Bright White, chất liệu Polyester kết hợp PU Leather, kích thước 32 x 20 x 48 cm. Thiết kế ngăn đựng vợt, ngăn giày, ngăn phụ kiện chống nhiệt và dây đeo điều chỉnh.', 1400000, 'balo_victor_br5081_hyq.jpg', N'Victor', 'VNB030648'),
(N'Balo cầu lông Lining ABSW639-1 China Master 2026 chính hãng', N'Balo Lining China Master 2026, thiết kế unisex với ngăn đựng giày riêng. Chất liệu chính gồm 70% polyurethane và 30% polyester; lớp lót và các mảng phụ bằng polyester. Sản xuất tại Trung Quốc.', 990000, 'balo_lining_absw639_1.jpg', N'Lining', 'VNB030740'),
(N'Balo cầu lông Yonex BAGBA02612VE Dark Blue chính hãng', N'Balo Yonex màu Dark Blue, chất liệu PU và polyester, kích thước 31,5 x 21 x 48 cm, dung tích 29 lít. Có ngăn giày, ống đựng cầu, túi đựng bình nước, túi giặt, dây ngực và khóa kéo YKK. Sản xuất tại Trung Quốc.', 4319000, 'balo_yonex_bagba02612ve.jpg', N'Yonex', 'VNB031029'),
(N'Băng cổ tay VS VH8310 chính hãng', N'Băng hỗ trợ cổ tay VS VH8310 màu đen, size Oversize. Chất liệu vải OK ép xốp cao su Neoprene co giãn 4 chiều, có dây đai khóa dán Velcro bản rộng giúp điều chỉnh độ ôm và hỗ trợ cố định cổ tay.', 150000, 'bang_co_tay_vs_vh8310.jpg', N'VS', 'VNB030073'),
(N'Băng cổ tay Yasu 7937 chính hãng', N'Băng quấn cổ tay Yasu 7937 dạng xỏ ngón, freesize. Chất liệu Cloth và Leica, bản quấn rộng, khóa dán chắc chắn, bề mặt đục lỗ thoáng khí, hỗ trợ cố định và trợ lực cổ tay.', 60000, 'bang_co_tay_yasu_7937.jpg', N'Yasu', 'VNB028892'),
(N'Băng cổ tay Lining AQAH254-1', N'Băng cổ tay Lining AQAH254-1 phiên bản CH, chất liệu cotton thấm hút mồ hôi, co giãn và thoáng khí. Thiết kế áp suất nhẹ giúp cổ tay ổn định khi chơi cầu lông và các môn thể thao.', 110000, 'bang_co_tay_lining_aqah254_1.jpg', N'Lining', 'VNB021356');

INSERT INTO SanPham (TenSanPham, MoTa, GiaGoc, HinhAnhDaiDien, MaLoai, MaNhaCungCap, MaHang, MaKhuyenMai, CoSize, CoMau)
SELECT s.TenSanPham, s.MoTa, s.Gia, s.Anh, @LoaiPhuKien, @NhaCungCap, h.MaHang, NULL, 0, 0
FROM @Seed s
JOIN Hang h ON h.TenHang = s.TenHang
WHERE NOT EXISTS (SELECT 1 FROM SanPham p WHERE p.TenSanPham = s.TenSanPham AND p.MaLoai = @LoaiPhuKien);

INSERT INTO ChiTietSanPham (MaSanPham, MaMau, MaSize, GiaBan, SoLuongTon, SKU, HinhAnh)
SELECT p.MaSanPham, NULL, NULL, s.Gia, 30, s.SKU, s.Anh
FROM @Seed s
JOIN SanPham p ON p.TenSanPham = s.TenSanPham AND p.MaLoai = @LoaiPhuKien
WHERE NOT EXISTS (SELECT 1 FROM ChiTietSanPham c WHERE c.SKU = s.SKU);
GO
