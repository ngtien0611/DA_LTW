using System.Linq;

namespace DoAn_CauLong.Models
{
    public partial class QLDN_CAULONGEntities
    {
        public bool EmailInUse(string email, int excludedAccountId = 0)
        {
            return Database.SqlQuery<int>(@"
                SELECT CASE WHEN EXISTS (
                    SELECT 1 FROM dbo.TaiKhoan t
                    LEFT JOIN dbo.KhachHang k ON k.MaTaiKhoan = t.MaTaiKhoan
                    WHERE t.TrangThai = 0 AND t.MaTaiKhoan <> @p1
                      AND (LOWER(t.Email) = LOWER(@p0) OR LOWER(k.Email) = LOWER(@p0))
                ) THEN 1 ELSE 0 END", email ?? "", excludedAccountId).Single() == 1;
        }

        public int GetOrCreateCustomerId(int accountId)
        {
            var ids = KhachHangs.Where(k => k.MaTaiKhoan == accountId)
                .Select(k => (int?)k.MaKhachHang);
            var existingId = ids.SingleOrDefault();
            if (existingId.HasValue) return existingId.Value;

            // Lock the missing key until the insert completes if two requests arrive together.
            Database.ExecuteSqlCommand(@"
                INSERT INTO dbo.KhachHang (MaTaiKhoan, HoTen, Email, NgayTao)
                SELECT t.MaTaiKhoan, t.TenDangNhap, t.Email, GETDATE()
                FROM dbo.TaiKhoan t
                WHERE t.MaTaiKhoan = @p0 AND NOT EXISTS (
                    SELECT 1 FROM dbo.KhachHang WITH (UPDLOCK, HOLDLOCK)
                    WHERE MaTaiKhoan = t.MaTaiKhoan)", accountId);
            return ids.SingleOrDefault() ?? -1;
        }
    }
}
