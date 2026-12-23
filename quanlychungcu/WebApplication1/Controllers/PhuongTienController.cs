using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.DTOs.QuanLyPhuongTien;
using WebApplication1.Extensions;
using WebApplication1.Models;
using WebApplication1.Services;

namespace WebApplication1.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class PhuongTienController : ControllerBase
    {
        private readonly QuanLyChungCuContext _context;
        private readonly ILogger<PhuongTienController> _logger;
        private readonly IWebHostEnvironment _env;

        private static readonly string[] DuoiAnhHopLe = [".jpg", ".jpeg", ".png", ".webp"];
        private const long DungLuongAnhToiDa = 5 * 1024 * 1024; // 5MB

        public PhuongTienController(
            QuanLyChungCuContext context,
            ILogger<PhuongTienController> logger,
            IWebHostEnvironment env)
        {
            _context = context;
            _logger = logger;
            _env = env;
        }

        private async Task<(string tenTep, string duongDan)> LuuAnhXeAsync(IFormFile file)
        {
            var thuMuc = Path.Combine(_env.ContentRootPath, "uploads", "phuongtien");
            Directory.CreateDirectory(thuMuc);

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            var tenLuu = $"{Guid.NewGuid():N}{ext}";
            var duongDanVatLy = Path.Combine(thuMuc, tenLuu);

            await using (var fs = new FileStream(duongDanVatLy, FileMode.Create))
            {
                await file.CopyToAsync(fs);
            }

            return (tenLuu, $"/uploads/phuongtien/{tenLuu}");
        }

        private static PhuongTienDTO MapToDto(PhuongTien p) => new()
        {
            Id = p.Id,
            IdCanHo = p.IdCanHo,
            MaCanHo = p.IdCanHoNavigation?.MaCanHo ?? "",
            IdNguoiDung = p.IdNguoiDung,
            HoVaTenChuXe = p.IdNguoiDungNavigation?.HoVaTen,
            SoDienThoaiChuXe = p.IdNguoiDungNavigation?.SoDienThoai,
            IdLoaiPhuongTien = p.IdLoaiPhuongTien,
            TenLoaiPhuongTien = p.IdLoaiPhuongTienNavigation?.TenLoai ?? "",
            PhiHangThang = p.IdLoaiPhuongTienNavigation?.PhiHangThang ?? 0,
            BienSo = p.BienSo,
            HangXe = p.HangXe,
            MauXe = p.MauXe,
            AnhXe = p.AnhXe,
            IdKhuVuc = p.IdKhuVuc,
            TenKhuVuc = p.IdKhuVucNavigation?.TenKhuVuc,
            TrangThai = p.TrangThai,
            NgayDangKy = p.NgayDangKy
        };

        // =====================================================================
        // PHÍA CƯ DÂN
        // =====================================================================

        // GET: api/phuongtien/cua-toi
        [HttpGet("cua-toi")]
        public async Task<IActionResult> GetPhuongTienCuaToi()
        {
            try
            {
                var me = await User.LayIdNguoiDungAsync(_context);
                if (me == null)
                    return Unauthorized(new { success = false, message = "Không xác định được danh tính người dùng" });

                // Lấy danh sách xe do chính cư dân này đứng tên đăng ký
                var list = await _context.PhuongTiens
                    .Include(p => p.IdCanHoNavigation)
                    .Include(p => p.IdLoaiPhuongTienNavigation)
                    .Include(p => p.IdNguoiDungNavigation)
                    .Include(p => p.IdKhuVucNavigation)
                    .AsNoTracking()
                    .Where(p => p.IdNguoiDung == me.Value)
                    .OrderByDescending(p => p.TrangThai)
                    .ThenByDescending(p => p.NgayDangKy)
                    .Select(p => MapToDto(p))
                    .ToListAsync();

                return Ok(new { success = true, data = list });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách phương tiện của cư dân");
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        // =====================================================================
        // PHÍA ADMIN
        // =====================================================================

        // GET: api/phuongtien (Admin: phân trang + bộ lọc)
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetDanhSachAdmin(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] int? idCanHo = null,
            [FromQuery] int? idLoaiPhuongTien = null,
            [FromQuery] byte? trangThai = null,
            [FromQuery] string? keyword = null)
        {
            try
            {
                pageNumber = Math.Max(1, pageNumber);
                pageSize = Math.Clamp(pageSize, 1, 100);

                var query = _context.PhuongTiens
                    .Include(p => p.IdCanHoNavigation)
                    .Include(p => p.IdLoaiPhuongTienNavigation)
                    .Include(p => p.IdNguoiDungNavigation)
                    .Include(p => p.IdKhuVucNavigation)
                    .AsNoTracking()
                    .AsQueryable();

                if (idCanHo.HasValue)
                    query = query.Where(p => p.IdCanHo == idCanHo.Value);

                if (idLoaiPhuongTien.HasValue)
                    query = query.Where(p => p.IdLoaiPhuongTien == idLoaiPhuongTien.Value);

                if (trangThai.HasValue)
                    query = query.Where(p => p.TrangThai == trangThai.Value);

                if (!string.IsNullOrWhiteSpace(keyword))
                {
                    var kw = keyword.Trim().ToLower();
                    query = query.Where(p =>
                        p.BienSo.ToLower().Contains(kw) ||
                        p.IdCanHoNavigation.MaCanHo.ToLower().Contains(kw) ||
                        (p.IdNguoiDungNavigation != null && p.IdNguoiDungNavigation.HoVaTen.ToLower().Contains(kw)) ||
                        (p.HangXe != null && p.HangXe.ToLower().Contains(kw)) ||
                        (p.MauXe != null && p.MauXe.ToLower().Contains(kw)));
                }

                var totalRecords = await query.CountAsync();
                var items = await query
                    .OrderByDescending(p => p.TrangThai)
                    .ThenByDescending(p => p.NgayDangKy)
                    .Skip((pageNumber - 1) * pageSize)
                    .Take(pageSize)
                    .Select(p => MapToDto(p))
                    .ToListAsync();

                return Ok(new
                {
                    success = true,
                    data = new DanhSachPhuongTienResponse
                    {
                        TotalRecords = totalRecords,
                        Items = items
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách phương tiện phía Admin");
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        // POST: api/phuongtien/dang-ky-giup (Admin đăng ký giúp cư dân không có tài khoản)
        [HttpPost("dang-ky-giup")]
        [Authorize(Roles = "Admin")]
        [RequestFormLimits(MultipartBodyLengthLimit = 20_000_000)]
        [RequestSizeLimit(20_000_000)]
        public async Task<IActionResult> DangKyGiup([FromForm] DangKyGiupCuDanForm form)
        {
            if (!ModelState.IsValid)
                return BadRequest(new { success = false, message = "Dữ liệu không hợp lệ", errors = ModelState });

            using var tran = await _context.Database.BeginTransactionAsync();
            try
            {
                // Kiểm tra căn hộ
                var canHoExists = await _context.CanHos.AnyAsync(c => c.Id == form.IdCanHo);
                if (!canHoExists)
                    return BadRequest(new { success = false, message = "Căn hộ không tồn tại" });

                // Kiểm tra loại phương tiện
                var loaiXe = await _context.LoaiPhuongTiens.FirstOrDefaultAsync(l => l.Id == form.IdLoaiPhuongTien && l.TrangThaiHoatDong);
                if (loaiXe == null)
                    return BadRequest(new { success = false, message = "Loại phương tiện không tồn tại hoặc đã ngừng áp dụng" });

                // Kiểm tra người dùng (nếu có chọn)
                if (form.IdNguoiDung.HasValue)
                {
                    var nguoiDungExists = await _context.NguoiDungs.AnyAsync(n => n.Id == form.IdNguoiDung.Value);
                    if (!nguoiDungExists)
                        return BadRequest(new { success = false, message = "Người dùng không tồn tại" });
                }

                // Chuẩn hoá biển số
                var bienSo = form.BienSo.Trim().ToUpper();
                var trungXe = await _context.PhuongTiens.AnyAsync(p => p.BienSo == bienSo && p.TrangThai == 1);
                if (trungXe)
                    return BadRequest(new { success = false, message = $"Biển số xe '{bienSo}' đã tồn tại và đang hoạt động trên hệ thống" });

                // Tăng SoChoDaDung bằng câu lệnh có điều kiện
                var updatedRows = await _context.KhuVucGuiXes
                    .Where(k => k.Id == form.IdKhuVuc && k.TrangThaiHoatDong && k.SoChoDaDung < k.SucChua)
                    .ExecuteUpdateAsync(s => s.SetProperty(k => k.SoChoDaDung, k => k.SoChoDaDung + 1));

                if (updatedRows == 0)
                {
                    await tran.RollbackAsync();
                    return BadRequest(new { success = false, message = "Khu vực gửi xe được chọn đã hết chỗ hoặc không hoạt động" });
                }

                // Lưu ảnh nếu có (kiểm tra bảo mật toàn diện qua FileSecurityHelper)
                string? anhXePath = null;
                if (form.AnhXe != null && form.AnhXe.Length > 0)
                {
                    var resultAnh = await FileSecurityHelper.LuuFileAnToanAsync(
                        form.AnhXe,
                        _env.ContentRootPath,
                        "phuongtien",
                        FileSecurityHelper.AllowedImageExtensions,
                        maxBytes: DungLuongAnhToiDa);

                    if (!resultAnh.IsValid)
                    {
                        await tran.RollbackAsync();
                        return BadRequest(new { success = false, message = $"Ảnh xe: {resultAnh.ErrorMessage}" });
                    }

                    anhXePath = resultAnh.RelativeUrl;
                }

                var phuongTien = new PhuongTien
                {
                    IdCanHo = form.IdCanHo,
                    IdNguoiDung = form.IdNguoiDung,
                    IdLoaiPhuongTien = form.IdLoaiPhuongTien,
                    IdKhuVuc = form.IdKhuVuc,
                    BienSo = bienSo,
                    HangXe = string.IsNullOrWhiteSpace(form.HangXe) ? null : form.HangXe.Trim(),
                    MauXe = string.IsNullOrWhiteSpace(form.MauXe) ? null : form.MauXe.Trim(),
                    AnhXe = anhXePath,
                    TrangThai = 1, // Đang sử dụng
                    NgayDangKy = VnTime.Now
                };

                _context.PhuongTiens.Add(phuongTien);
                await _context.SaveChangesAsync();

                // Ghi nhật ký
                var idAdmin = await User.LayIdNguoiDungAsync(_context);
                if (idAdmin.HasValue)
                {
                    _context.NhatKyHeThongs.Add(new NhatKyHeThong
                    {
                        IdNguoiDung = idAdmin.Value,
                        HanhDong = "Thêm mới",
                        TenDoiTuong = "PhuongTien",
                        IdDoiTuong = phuongTien.Id,
                        MoTa = $"Đăng ký phương tiện giúp cư dân: Biển số {bienSo}",
                        NgayTao = VnTime.Now
                    });
                    await _context.SaveChangesAsync();
                }

                await tran.CommitAsync();

                var created = await _context.PhuongTiens
                    .Include(p => p.IdCanHoNavigation)
                    .Include(p => p.IdLoaiPhuongTienNavigation)
                    .Include(p => p.IdNguoiDungNavigation)
                    .Include(p => p.IdKhuVucNavigation)
                    .FirstAsync(p => p.Id == phuongTien.Id);

                return Ok(new
                {
                    success = true,
                    message = "Đăng ký phương tiện giúp cư dân thành công",
                    data = MapToDto(created)
                });
            }
            catch (Exception ex)
            {
                await tran.RollbackAsync();
                _logger.LogError(ex, "Lỗi khi đăng ký giúp phương tiện");
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        // PUT: api/phuongtien/{id} (Admin cập nhật thông tin)
        [HttpPut("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CapNhat(int id, [FromBody] CapNhatPhuongTienDTO request)
        {
            if (!ModelState.IsValid)
                return BadRequest(new { success = false, message = "Dữ liệu không hợp lệ", errors = ModelState });

            try
            {
                var phuongTien = await _context.PhuongTiens.FindAsync(id);
                if (phuongTien == null)
                    return NotFound(new { success = false, message = "Không tìm thấy phương tiện" });

                var loaiXe = await _context.LoaiPhuongTiens.FindAsync(request.IdLoaiPhuongTien);
                if (loaiXe == null)
                    return BadRequest(new { success = false, message = "Loại phương tiện không tồn tại" });

                var bienSo = request.BienSo.Trim().ToUpper();
                var trungXe = await _context.PhuongTiens.AnyAsync(p => p.Id != id && p.BienSo == bienSo && p.TrangThai == 1);
                if (trungXe)
                    return BadRequest(new { success = false, message = $"Biển số xe '{bienSo}' đã tồn tại ở phương tiện khác đang sử dụng" });

                var khuVucCu = phuongTien.IdKhuVuc;
                var idKhuVucMoi = request.IdKhuVuc ?? phuongTien.IdKhuVuc;

                if (!idKhuVucMoi.HasValue)
                {
                    return BadRequest(new { success = false, message = "Vui lòng chọn khu vực gửi xe cho phương tiện" });
                }

                // Nếu đổi sang khu vực khác -> Kiểm tra chỗ trống và cập nhật số chỗ
                if (khuVucCu != idKhuVucMoi)
                {
                    var updatedRows = await _context.KhuVucGuiXes
                        .Where(k => k.Id == idKhuVucMoi.Value && k.TrangThaiHoatDong && k.SoChoDaDung < k.SucChua)
                        .ExecuteUpdateAsync(s => s.SetProperty(k => k.SoChoDaDung, k => k.SoChoDaDung + 1));

                    if (updatedRows == 0)
                    {
                        var khu = await _context.KhuVucGuiXes.FindAsync(idKhuVucMoi.Value);
                        var tenKhu = khu?.TenKhuVuc ?? $"ID {idKhuVucMoi.Value}";
                        var sucChua = khu?.SucChua ?? 0;
                        var daDung = khu?.SoChoDaDung ?? 0;
                        return BadRequest(new
                        {
                            success = false,
                            message = $"Khu vực gửi xe mới '{tenKhu}' đã hết chỗ ({daDung}/{sucChua}) hoặc đã ngừng hoạt động. Vui lòng chọn khu vực khác."
                        });
                    }

                    // Nhả chỗ ở khu vực cũ
                    if (khuVucCu.HasValue)
                    {
                        await _context.KhuVucGuiXes
                            .Where(k => k.Id == khuVucCu.Value && k.SoChoDaDung > 0)
                            .ExecuteUpdateAsync(s => s.SetProperty(k => k.SoChoDaDung, k => k.SoChoDaDung - 1));
                    }
                }

                phuongTien.BienSo = bienSo;
                phuongTien.IdLoaiPhuongTien = request.IdLoaiPhuongTien;
                phuongTien.IdKhuVuc = idKhuVucMoi;
                phuongTien.HangXe = string.IsNullOrWhiteSpace(request.HangXe) ? null : request.HangXe.Trim();
                phuongTien.MauXe = string.IsNullOrWhiteSpace(request.MauXe) ? null : request.MauXe.Trim();
                phuongTien.TrangThai = 1; // Luôn là Đang sử dụng

                await _context.SaveChangesAsync();

                // Ghi nhật ký
                var idAdminCn = await User.LayIdNguoiDungAsync(_context);
                if (idAdminCn.HasValue)
                {
                    _context.NhatKyHeThongs.Add(new NhatKyHeThong
                    {
                        IdNguoiDung = idAdminCn.Value,
                        HanhDong = "Cập nhật",
                        TenDoiTuong = "PhuongTien",
                        IdDoiTuong = phuongTien.Id,
                        MoTa = $"Cập nhật thông tin phương tiện: Biển số {phuongTien.BienSo}",
                        NgayTao = VnTime.Now
                    });
                    await _context.SaveChangesAsync();
                }

                var updated = await _context.PhuongTiens
                    .Include(p => p.IdCanHoNavigation)
                    .Include(p => p.IdLoaiPhuongTienNavigation)
                    .Include(p => p.IdNguoiDungNavigation)
                    .Include(p => p.IdKhuVucNavigation)
                    .FirstAsync(p => p.Id == phuongTien.Id);

                return Ok(new
                {
                    success = true,
                    message = "Cập nhật phương tiện thành công",
                    data = MapToDto(updated)
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi cập nhật phương tiện {Id}", id);
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        // DELETE: api/phuongtien/{id} (Admin xóa phương tiện)
        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Xoa(int id, [FromQuery] int? idKhuVucGiamCho = null)
        {
            try
            {
                var phuongTien = await _context.PhuongTiens
                    .Include(p => p.DonDangKyGuiXes)
                    .FirstOrDefaultAsync(p => p.Id == id);

                if (phuongTien == null)
                    return NotFound(new { success = false, message = "Không tìm thấy phương tiện" });

                // 1. Tìm tất cả đơn đăng ký liên quan (theo IdPhuongTien hoặc theo Căn hộ + Biển số)
                var relatedDons = await _context.DonDangKyGuiXes
                    .Where(d => d.IdPhuongTien == phuongTien.Id || (d.IdCanHo == phuongTien.IdCanHo && d.BienSo == phuongTien.BienSo))
                    .ToListAsync();

                // 2. Xóa các tệp ảnh/minh chứng của đơn và xóa luôn đơn đăng ký tương ứng
                foreach (var don in relatedDons)
                {
                    FileSecurityHelper.XoaFileVatLy(don.AnhXe, _env.ContentRootPath);
                    FileSecurityHelper.XoaFileVatLy(don.TepMinhChung, _env.ContentRootPath);
                    _context.DonDangKyGuiXes.Remove(don);
                }

                // 3. Giảm chỗ khu vực: ưu tiên IdKhuVuc trên xe, nếu không có thì dùng tham số admin truyền vào
                if (phuongTien.IdKhuVuc.HasValue)
                {
                    await _context.KhuVucGuiXes
                        .Where(k => k.Id == phuongTien.IdKhuVuc.Value && k.SoChoDaDung > 0)
                        .ExecuteUpdateAsync(s => s.SetProperty(k => k.SoChoDaDung, k => k.SoChoDaDung - 1));
                }
                else if (idKhuVucGiamCho.HasValue)
                {
                    await _context.KhuVucGuiXes
                        .Where(k => k.Id == idKhuVucGiamCho.Value && k.SoChoDaDung > 0)
                        .ExecuteUpdateAsync(s => s.SetProperty(k => k.SoChoDaDung, k => k.SoChoDaDung - 1));
                }

                // 4. Xoá tệp ảnh xe trên phương tiện nếu có
                FileSecurityHelper.XoaFileVatLy(phuongTien.AnhXe, _env.ContentRootPath);

                _context.PhuongTiens.Remove(phuongTien);
                await _context.SaveChangesAsync();

                // Ghi nhật ký
                var idAdminXoa = await User.LayIdNguoiDungAsync(_context);
                if (idAdminXoa.HasValue)
                {
                    _context.NhatKyHeThongs.Add(new NhatKyHeThong
                    {
                        IdNguoiDung = idAdminXoa.Value,
                        HanhDong = "Xóa",
                        TenDoiTuong = "PhuongTien",
                        IdDoiTuong = id,
                        MoTa = $"Xóa phương tiện: Biển số {phuongTien.BienSo}",
                        NgayTao = VnTime.Now
                    });
                    await _context.SaveChangesAsync();
                }

                return Ok(new { success = true, message = "Xoá phương tiện thành công" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xóa phương tiện {Id}", id);
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }
    }
}
