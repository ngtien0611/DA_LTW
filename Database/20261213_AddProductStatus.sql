/*
   Soft-delete status for products.
   TrangThai = 0: visible/active; TrangThai = 1: hidden/deleted.
   Existing DaAn values are copied when upgrading databases that used that column.
   Order lines, product variants, reviews, and other foreign-key rows are untouched.
*/
IF COL_LENGTH(N'dbo.SanPham', N'TrangThai') IS NULL
BEGIN
    ALTER TABLE dbo.SanPham ADD TrangThai BIT NULL;
END;
GO

IF COL_LENGTH(N'dbo.SanPham', N'DaAn') IS NOT NULL
    EXEC(N'UPDATE dbo.SanPham SET TrangThai = ISNULL(DaAn, 0) WHERE TrangThai IS NULL');

UPDATE dbo.SanPham SET TrangThai = 0 WHERE TrangThai IS NULL;

IF EXISTS
(
    SELECT 1
    FROM sys.columns
    WHERE object_id = OBJECT_ID(N'dbo.SanPham')
      AND name = N'TrangThai'
      AND is_nullable = 1
)
BEGIN
    ALTER TABLE dbo.SanPham ALTER COLUMN TrangThai BIT NOT NULL;
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c
        ON c.object_id = dc.parent_object_id
       AND c.column_id = dc.parent_column_id
    WHERE dc.parent_object_id = OBJECT_ID(N'dbo.SanPham')
      AND c.name = N'TrangThai'
)
BEGIN
    ALTER TABLE dbo.SanPham
        ADD CONSTRAINT DF_SanPham_TrangThai DEFAULT (0) FOR TrangThai;
END;
GO
