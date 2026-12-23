using Microsoft.EntityFrameworkCore;
using WebApplication1.Models;

namespace WebApplication1.Services
{
    /// <summary>
    /// Helper đồng bộ trạng thái Quá hạn (4) cho các hóa đơn đã phát hành nhưng quá hạn chưa thanh toán đủ.
    /// </summary>
    public static class HoaDonStatusHelper
    {
        public static bool ShouldMarkOverdue(HoaDon h, DateOnly today) =>
            h.TrangThai == 1 &&
            h.HanThanhToan.HasValue &&
            h.HanThanhToan.Value < today &&
            h.SoTienDaTra < h.TongTien;

        public static async Task<int> SyncOverdueInvoicesAsync(
            QuanLyChungCuContext context,
            IEnumerable<int>? idCanHoFilter = null,
            int? hoaDonId = null,
            DateOnly? currentDate = null)
        {
            var today = currentDate ?? DateOnly.FromDateTime(VnTime.Today);

            var query = context.HoaDons
                .Where(h => h.TrangThai == 1
                         && h.HanThanhToan != null
                         && h.HanThanhToan < today
                         && h.SoTienDaTra < h.TongTien);

            if (idCanHoFilter != null)
            {
                var ids = idCanHoFilter.Distinct().ToList();
                if (ids.Count == 0) return 0;
                query = query.Where(h => ids.Contains(h.IdCanHo));
            }

            if (hoaDonId.HasValue)
            {
                query = query.Where(h => h.Id == hoaDonId.Value);
            }

            var overdueList = await query.ToListAsync();
            if (overdueList.Count == 0) return 0;

            foreach (var h in overdueList)
            {
                h.TrangThai = 4; // Quá hạn
            }

            await context.SaveChangesAsync();
            return overdueList.Count;
        }
    }
}
