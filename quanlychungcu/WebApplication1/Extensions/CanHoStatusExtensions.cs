using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using WebApplication1.Models;
using WebApplication1.Services;

namespace WebApplication1.Extensions
{
    public sealed record GanCuDanResult(
        bool Success,
        int StatusCode,
        string? ErrorMessage,
        CanHoCuDan? Record = null,
        CanHo? CanHo = null);

    /// <summary>
    /// Wrapper transaction hỗ trợ cả request độc lập (mở transaction mới)
    /// và lời gọi lồng trong transaction sẵn có (dùng savepoint để rollback an toàn).
    /// </summary>
    public sealed class ScopedDbTransaction : IAsyncDisposable
    {
        private readonly QuanLyChungCuContext _context;
        private readonly IDbContextTransaction? _ownedTx;
        private readonly string? _savepoint;

        private ScopedDbTransaction(QuanLyChungCuContext context, IDbContextTransaction? ownedTx, string? savepoint)
        {
            _context = context;
            _ownedTx = ownedTx;
            _savepoint = savepoint;
        }

        public static async Task<ScopedDbTransaction> BeginAsync(QuanLyChungCuContext context)
        {
            if (context.Database.CurrentTransaction == null)
            {
                var tx = await context.Database.BeginTransactionAsync();
                return new ScopedDbTransaction(context, tx, null);
            }

            var sp = "sp_" + Guid.NewGuid().ToString("N")[..12];
            await context.Database.CurrentTransaction.CreateSavepointAsync(sp);
            return new ScopedDbTransaction(context, null, sp);
        }

        public async Task CommitAsync()
        {
            if (_ownedTx != null)
            {
                await _ownedTx.CommitAsync();
            }
            else if (_savepoint != null && _context.Database.CurrentTransaction != null)
            {
                await _context.Database.CurrentTransaction.ReleaseSavepointAsync(_savepoint);
            }
        }

        public async Task RollbackAsync()
        {
            if (_ownedTx != null)
            {
                await _ownedTx.RollbackAsync();
            }
            else if (_savepoint != null && _context.Database.CurrentTransaction != null)
            {
                await _context.Database.CurrentTransaction.RollbackToSavepointAsync(_savepoint);
                foreach (var entry in _context.ChangeTracker.Entries().ToList())
                {
                    if (entry.State == EntityState.Added)
                        entry.State = EntityState.Detached;
                    else if (entry.State == EntityState.Modified || entry.State == EntityState.Deleted)
                    {
                        entry.CurrentValues.SetValues(entry.OriginalValues);
                        entry.State = EntityState.Unchanged;
                    }
                }
            }
        }

        public async ValueTask DisposeAsync()
        {
            if (_ownedTx != null)
            {
                await _ownedTx.DisposeAsync();
            }
        }
    }

    public static class CanHoStatusExtensions
    {
        /// <summary>
        /// Helper nghiệp vụ dùng chung khi gắn 1 người dùng vào căn hộ (CanHoCuDan):
        /// - Chặn tài khoản Admin (IsAdmin = true)
        /// - Chặn trùng lặp cư trú active tại cùng căn hộ
        /// - Đảm bảo mỗi căn hộ chỉ có tối đa 1 Chủ hộ (LoaiQuanHe == 0)
        /// - Tự động hạ Người đại diện cũ nếu chọn LaNguoiDaiDien = true
        /// - Cập nhật NguoiDung.TrangThai = "Đang cư trú", ghi NhatKyHeThong và đồng bộ CanHo.TrangThai (giữ nguyên NgayBanGiao).
        /// </summary>
        public static async Task<GanCuDanResult> GanCuDanVaoCanHoAsync(
            this QuanLyChungCuContext context,
            int idCanHo,
            NguoiDung nguoiDung,
            byte loaiQuanHe,
            bool laNguoiDaiDien,
            DateOnly? ngayChuyenDen,
            int? idAdminThucHien)
        {
            if (loaiQuanHe > 2)
            {
                return new GanCuDanResult(false, 400, "Loại quan hệ không hợp lệ (0: Chủ hộ, 1: Người thuê, 2: Thành viên)");
            }

            var canHo = await context.CanHos.FirstOrDefaultAsync(c => c.Id == idCanHo);
            if (canHo == null)
            {
                return new GanCuDanResult(false, 404, "Không tìm thấy căn hộ");
            }

            var laAdmin = await context.TaiKhoans
                .AnyAsync(t => t.IdNguoiDung == nguoiDung.Id && t.IsAdmin == true);
            if (laAdmin)
            {
                return new GanCuDanResult(false, 400, "Không thể thêm tài khoản quản trị viên làm cư dân");
            }

            var daCoDongActive = await context.CanHoCuDans
                .AnyAsync(c => c.IdCanHo == idCanHo && c.IdNguoiDung == nguoiDung.Id && c.TrangThaiHoatDong);
            if (daCoDongActive)
            {
                return new GanCuDanResult(false, 400, "Người này đang ở căn hộ này rồi");
            }

            if (loaiQuanHe == 0)
            {
                var daCoChuHo = await context.CanHoCuDans
                    .AnyAsync(c => c.IdCanHo == idCanHo && c.TrangThaiHoatDong && c.LoaiQuanHe == 0);
                if (daCoChuHo)
                {
                    return new GanCuDanResult(false, 400, "Căn hộ này đã có chủ hộ đang sinh sống. Mỗi căn hộ chỉ có tối đa 1 chủ hộ.");
                }
            }

            if (laNguoiDaiDien)
            {
                var cacDongKhac = await context.CanHoCuDans
                    .Where(c => c.IdCanHo == idCanHo && c.TrangThaiHoatDong && c.LaNguoiDaiDien)
                    .ToListAsync();

                foreach (var dong in cacDongKhac)
                {
                    dong.LaNguoiDaiDien = false;
                }
            }

            var dongMoi = new CanHoCuDan
            {
                IdCanHo = idCanHo,
                IdNguoiDung = nguoiDung.Id,
                LoaiQuanHe = loaiQuanHe,
                LaNguoiDaiDien = laNguoiDaiDien,
                NgayChuyenDen = ngayChuyenDen ?? DateOnly.FromDateTime(VnTime.Now),
                TrangThaiHoatDong = true
            };

            context.CanHoCuDans.Add(dongMoi);

            if (nguoiDung.TrangThai != "Đang cư trú")
            {
                nguoiDung.TrangThai = "Đang cư trú";
                nguoiDung.NgayCapNhat = VnTime.Now;
            }

            await context.SaveChangesAsync();

            if (idAdminThucHien.HasValue)
            {
                var tenVaiTro = dongMoi.LoaiQuanHe == 0 ? "Chủ hộ" : (dongMoi.LoaiQuanHe == 1 ? "Người thuê" : "Thành viên");
                context.NhatKyHeThongs.Add(new NhatKyHeThong
                {
                    IdNguoiDung = idAdminThucHien.Value,
                    HanhDong = "Thêm mới",
                    TenDoiTuong = "CanHoCuDan",
                    IdDoiTuong = dongMoi.Id,
                    MoTa = $"Thêm cư dân '{nguoiDung.HoVaTen}' vào căn hộ '{canHo.MaCanHo}' (vai trò: {tenVaiTro})",
                    NgayTao = VnTime.Now
                });
                await context.SaveChangesAsync();
            }

            await context.DongBoTrangThaiCanHoAsync(idCanHo);

            return new GanCuDanResult(true, 200, null, dongMoi, canHo);
        }

        /// <summary>
        /// Helper xử lý cập nhật / chuyển căn / rời căn hộ cho người dùng khi chỉnh sửa hồ sơ.
        /// Caller phải bọc trong transaction để đảm bảo rollback nếu thất bại.
        /// </summary>
        public static async Task<GanCuDanResult> CapNhatHoacChuyenCanHoAsync(
            this QuanLyChungCuContext context,
            NguoiDung nguoiDung,
            int? idCanHoCu,
            int? idCanHoMoi,
            byte loaiQuanHe,
            bool laNguoiDaiDien,
            DateOnly? ngayChuyenDen,
            int? idAdminThucHien)
        {
            if (loaiQuanHe > 2)
            {
                return new GanCuDanResult(false, 400, "Loại quan hệ không hợp lệ (0: Chủ hộ, 1: Người thuê, 2: Thành viên)");
            }

            if (!idCanHoCu.HasValue && !idCanHoMoi.HasValue)
            {
                return new GanCuDanResult(true, 200, null);
            }

            // 1. Chưa có căn hộ cũ -> gán vào căn hộ mới
            if (!idCanHoCu.HasValue && idCanHoMoi.HasValue)
            {
                var ganRes = await context.GanCuDanVaoCanHoAsync(
                    idCanHoMoi.Value, nguoiDung, loaiQuanHe, laNguoiDaiDien, ngayChuyenDen, idAdminThucHien);
                if (ganRes.Success && ganRes.CanHo != null)
                {
                    var tk = await context.TaiKhoans.FirstOrDefaultAsync(t => t.IdNguoiDung == nguoiDung.Id && !t.IsAdmin);
                    if (tk != null && tk.IdToaNha != ganRes.CanHo.IdToaNha)
                    {
                        tk.IdToaNha = ganRes.CanHo.IdToaNha;
                        await context.SaveChangesAsync();
                    }
                }
                return ganRes;
            }

            // Tìm bản ghi cư trú active hiện tại
            var dongCu = await context.CanHoCuDans
                .FirstOrDefaultAsync(c => c.IdNguoiDung == nguoiDung.Id && c.IdCanHo == idCanHoCu!.Value && c.TrangThaiHoatDong);
            if (dongCu == null)
            {
                return new GanCuDanResult(false, 404, "Không tìm thấy thông tin cư trú đang hoạt động tại căn hộ hiện tại");
            }

            // 2. Gỡ khỏi căn hộ (chuyển đi)
            if (!idCanHoMoi.HasValue)
            {
                dongCu.TrangThaiHoatDong = false;
                dongCu.NgayChuyenDi = DateOnly.FromDateTime(VnTime.Now);

                var conOcanHoKhac = await context.CanHoCuDans
                    .AnyAsync(c => c.IdNguoiDung == nguoiDung.Id && c.Id != dongCu.Id && c.TrangThaiHoatDong);
                if (!conOcanHoKhac && nguoiDung.TrangThai == "Đang cư trú")
                {
                    nguoiDung.TrangThai = "Đã chuyển đi";
                    nguoiDung.NgayCapNhat = VnTime.Now;
                }

                await context.SaveChangesAsync();
                await context.DongBoTrangThaiCanHoAsync(idCanHoCu!.Value);

                if (idAdminThucHien.HasValue)
                {
                    var canHoCu = await context.CanHos.FirstOrDefaultAsync(c => c.Id == idCanHoCu.Value);
                    context.NhatKyHeThongs.Add(new NhatKyHeThong
                    {
                        IdNguoiDung = idAdminThucHien.Value,
                        HanhDong = "Cập nhật",
                        TenDoiTuong = "CanHoCuDan",
                        IdDoiTuong = dongCu.Id,
                        MoTa = $"Ghi nhận cư dân '{nguoiDung.HoVaTen}' chuyển khỏi căn hộ '{canHoCu?.MaCanHo}'",
                        NgayTao = VnTime.Now
                    });
                    await context.SaveChangesAsync();
                }

                return new GanCuDanResult(true, 200, null, dongCu, null);
            }

            // 3. Giữ nguyên căn hộ -> cập nhật vai trò / đại diện / ngày chuyển đến
            if (idCanHoMoi.Value == idCanHoCu!.Value)
            {
                if (loaiQuanHe == 0 && dongCu.LoaiQuanHe != 0)
                {
                    var daCoChuHoKhac = await context.CanHoCuDans
                        .AnyAsync(c => c.IdCanHo == dongCu.IdCanHo && c.Id != dongCu.Id && c.TrangThaiHoatDong && c.LoaiQuanHe == 0);
                    if (daCoChuHoKhac)
                    {
                        return new GanCuDanResult(false, 400, "Căn hộ này đã có chủ hộ đang sinh sống. Mỗi căn hộ chỉ có tối đa 1 chủ hộ.");
                    }
                }

                if (laNguoiDaiDien && !dongCu.LaNguoiDaiDien)
                {
                    var cacDongKhac = await context.CanHoCuDans
                        .Where(c => c.IdCanHo == dongCu.IdCanHo && c.Id != dongCu.Id && c.TrangThaiHoatDong && c.LaNguoiDaiDien)
                        .ToListAsync();
                    foreach (var dong in cacDongKhac)
                    {
                        dong.LaNguoiDaiDien = false;
                    }
                }

                dongCu.LoaiQuanHe = loaiQuanHe;
                dongCu.LaNguoiDaiDien = laNguoiDaiDien;
                if (ngayChuyenDen.HasValue)
                {
                    dongCu.NgayChuyenDen = ngayChuyenDen.Value;
                }

                await context.SaveChangesAsync();
                await context.DongBoTrangThaiCanHoAsync(dongCu.IdCanHo);

                var canHo = await context.CanHos.FirstOrDefaultAsync(c => c.Id == dongCu.IdCanHo);
                if (idAdminThucHien.HasValue)
                {
                    var tenVaiTro = loaiQuanHe == 0 ? "Chủ hộ" : (loaiQuanHe == 1 ? "Người thuê" : "Thành viên");
                    context.NhatKyHeThongs.Add(new NhatKyHeThong
                    {
                        IdNguoiDung = idAdminThucHien.Value,
                        HanhDong = "Sửa",
                        TenDoiTuong = "CanHoCuDan",
                        IdDoiTuong = dongCu.Id,
                        MoTa = $"Cập nhật vai trò cư dân '{nguoiDung.HoVaTen}' tại căn hộ '{canHo?.MaCanHo}' thành '{tenVaiTro}'",
                        NgayTao = VnTime.Now
                    });
                    await context.SaveChangesAsync();
                }

                return new GanCuDanResult(true, 200, null, dongCu, canHo);
            }

            // 4. Chuyển từ căn hộ cũ sang căn hộ mới
            var ganMoiRes = await context.GanCuDanVaoCanHoAsync(
                idCanHoMoi.Value, nguoiDung, loaiQuanHe, laNguoiDaiDien, ngayChuyenDen, idAdminThucHien);
            if (!ganMoiRes.Success)
            {
                return ganMoiRes;
            }

            dongCu.TrangThaiHoatDong = false;
            dongCu.NgayChuyenDi = DateOnly.FromDateTime(VnTime.Now);
            await context.SaveChangesAsync();
            await context.DongBoTrangThaiCanHoAsync(idCanHoCu.Value);

            if (ganMoiRes.CanHo != null)
            {
                var tk = await context.TaiKhoans.FirstOrDefaultAsync(t => t.IdNguoiDung == nguoiDung.Id && !t.IsAdmin);
                if (tk != null && tk.IdToaNha != ganMoiRes.CanHo.IdToaNha)
                {
                    tk.IdToaNha = ganMoiRes.CanHo.IdToaNha;
                    await context.SaveChangesAsync();
                }
            }

            return ganMoiRes;
        }

        /// <summary>
        /// Tự động đồng bộ CanHo.TrangThai (0: Trống, 1: Đang ở, 2: Cho thuê)
        /// và CanHo.NgayBanGiao dựa trên cư dân đang cư trú và hợp đồng hiệu lực:
        /// - Thêm cư dân vào căn hộ KHÔNG tự động điền NgayBanGiao.
        /// - Chỉ khi hợp đồng được ký thành công (TrangThai == 1) mà NgayBanGiao đang trống: tự điền chuẩn theo NgayHieuLuc của hợp đồng.
        /// - Khi căn hộ về Trống (không còn cư dân và không còn hợp đồng hiệu lực): xóa NgayBanGiao về null.
        /// </summary>
        public static async Task DongBoTrangThaiCanHoAsync(this QuanLyChungCuContext context, int idCanHo)
        {
            var canHo = await context.CanHos.FirstOrDefaultAsync(c => c.Id == idCanHo);
            if (canHo == null) return;

            var cuDans = await context.CanHoCuDans
                .Where(c => c.IdCanHo == idCanHo && c.TrangThaiHoatDong)
                .Select(c => c.LoaiQuanHe)
                .ToListAsync();

            var hdHieuLuc = await context.HopDongs
                .Where(h => h.IdCanHo == idCanHo && h.TrangThai == 1)
                .OrderByDescending(h => h.Id)
                .FirstOrDefaultAsync();

            byte trangThaiMoi;
            DateOnly? ngayBanGiaoMoi = canHo.NgayBanGiao;

            if (cuDans.Count == 0 && hdHieuLuc == null)
            {
                trangThaiMoi = 0; // Trống
                ngayBanGiaoMoi = null; // Reset ngày bàn giao để chờ hợp đồng mới
            }
            else
            {
                trangThaiMoi = (cuDans.Contains((byte)1) || hdHieuLuc?.LoaiHopDong == 1)
                    ? (byte)2 // Cho thuê
                    : (byte)1; // Đang ở

                // Chỉ tự động điền Ngày bàn giao khi hợp đồng đã được ký (hiệu lực)
                if (!canHo.NgayBanGiao.HasValue && hdHieuLuc != null)
                {
                    ngayBanGiaoMoi = hdHieuLuc.NgayHieuLuc;
                }
            }

            if (canHo.TrangThai != trangThaiMoi || canHo.NgayBanGiao != ngayBanGiaoMoi)
            {
                canHo.TrangThai = trangThaiMoi;
                canHo.NgayBanGiao = ngayBanGiaoMoi;
                canHo.NgayCapNhat = VnTime.Now;
                await context.SaveChangesAsync();
            }
        }
    }
}
