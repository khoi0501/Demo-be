using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Models;

namespace WebApplication1.Extensions
{
    public static class ClaimsPrincipalExtensions
    {
        /// <summary>
        /// Lấy TaiKhoanId từ claim "TaiKhoanId" trong JWT
        /// </summary>
        public static int? GetTaiKhoanId(this ClaimsPrincipal user)
        {
            var claim = user.FindFirst("TaiKhoanId")?.Value;
            return int.TryParse(claim, out var id) ? id : null;
        }

        /// <summary>
        /// Lấy IdNguoiDung từ TaiKhoan (truy vấn DB theo TaiKhoanId từ JWT)
        /// </summary>
        public static async Task<int?> LayIdNguoiDungAsync(this ClaimsPrincipal user, QuanLyChungCuContext context)
        {
            var taiKhoanId = user.GetTaiKhoanId();
            if (!taiKhoanId.HasValue) return null;

            return await context.TaiKhoans
                .Where(t => t.Id == taiKhoanId.Value)
                .Select(t => (int?)t.IdNguoiDung)
                .FirstOrDefaultAsync();
        }

        /// <summary>
        /// Lấy thông tin TaiKhoan từ DB theo TaiKhoanId từ JWT
        /// </summary>
        public static async Task<TaiKhoan?> LayTaiKhoanAsync(this ClaimsPrincipal user, QuanLyChungCuContext context)
        {
            var taiKhoanId = user.GetTaiKhoanId();
            if (!taiKhoanId.HasValue) return null;

            return await context.TaiKhoans.FirstOrDefaultAsync(t => t.Id == taiKhoanId.Value);
        }
    }
}
