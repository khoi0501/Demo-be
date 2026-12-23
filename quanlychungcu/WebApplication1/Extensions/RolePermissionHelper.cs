using Microsoft.EntityFrameworkCore;
using WebApplication1.Models;

namespace WebApplication1.Extensions
{
    public static class RolePermissionHelper
    {
        public static bool IsBanQuanLy(TaiKhoan user) =>
            user.IdPhanLoaiNguoiDung == 3;

        public static bool IsAdminOnlyAccount(TaiKhoan user) =>
            !IsBanQuanLy(user) && (user.IdPhanLoaiNguoiDung == 1 || (user.IsAdmin && user.IdPhanLoaiNguoiDung != 2));

        public static bool IsStaffOrAdmin(TaiKhoan user) =>
            user.IsAdmin || user.IdPhanLoaiNguoiDung != 2;

        public static async Task<(bool CoToanQuyen, bool LaAdminHeThong, List<int> ActionIds, List<string> ActionCodes)> LayQuyenHieuLucAsync(
            this QuanLyChungCuContext context,
            TaiKhoan user)
        {
            if (IsBanQuanLy(user))
            {
                var allActions = await context.HanhDongs
                    .Select(h => new { h.Id, h.MaHanhDong })
                    .ToListAsync();

                var codes = allActions.Select(h => h.MaHanhDong).ToList();
                if (!codes.Contains("*"))
                {
                    codes.Insert(0, "*");
                }

                return (true, false, allActions.Select(h => h.Id).ToList(), codes);
            }

            if (IsAdminOnlyAccount(user))
            {
                var adminActions = await context.HanhDongs
                    .Where(h => h.IdChucNangNavigation.MaChucNang == "TAI_KHOAN")
                    .Select(h => new { h.Id, h.MaHanhDong })
                    .ToListAsync();

                return (
                    false,
                    true,
                    adminActions.Select(h => h.Id).ToList(),
                    adminActions.Select(h => h.MaHanhDong).ToList()
                );
            }

            var granted = await context.PhanQuyenTaiKhoans
                .Where(p => p.IdTaiKhoan == user.Id)
                .Select(p => new { p.IdHanhDong, p.IdHanhDongNavigation.MaHanhDong })
                .ToListAsync();

            return (
                false,
                false,
                granted.Select(p => p.IdHanhDong).ToList(),
                granted.Select(p => p.MaHanhDong).ToList()
            );
        }
    }
}
