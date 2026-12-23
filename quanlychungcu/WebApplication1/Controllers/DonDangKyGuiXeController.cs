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
    public class DonDangKyGuiXeController : ControllerBase
    {
        private readonly QuanLyChungCuContext _context;
        private readonly ILogger<DonDangKyGuiXeController> _logger;
        private readonly IWebHostEnvironment _env;

        private static readonly string[] DuoiTepHopLe = [".jpg", ".jpeg", ".png", ".webp", ".pdf"];
        private const long DungLuongTepToiDa = 10 * 1024 * 1024; // 10MB

        public DonDangKyGuiXeController(
            QuanLyChungCuContext context,
            ILogger<DonDangKyGuiXeController> logger,
            IWebHostEnvironment env)
        {
            _context = context;
            _logger = logger;
            _env = env;
        }

        private async Task<(string tenTep, string duongDan)> LuuTepMinhChungAsync(IFormFile file)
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

        private static DonDangKyGuiXeDTO MapToDto(DonDangKyGuiXe d) => new()
        {
            Id = d.Id,
            IdCanHo = d.IdCanHo,
            MaCanHo = d.IdCanHoNavigation?.MaCanHo ?? "",
            IdNguoiDung = d.IdNguoiDung,
            HoVaTenNguoiDung = d.IdNguoiDungNavigation?.HoVaTen ?? "",
            SoDienThoaiNguoiDung = d.IdNguoiDungNavigation?.SoDienThoai,
            IdLoaiPhuongTien = d.IdLoaiPhuongTien,
            TenLoaiPhuongTien = d.IdLoaiPhuongTienNavigation?.TenLoai ?? "",
            PhiHangThang = d.IdLoaiPhuongTienNavigation?.PhiHangThang ?? 0,
            BienSo = d.BienSo,
            HangXe = d.HangXe,
            MauXe = d.MauXe,
            AnhXe = d.AnhXe,
            TepMinhChung = d.TepMinhChung,
            NgayYeuCau = d.NgayYeuCau,
            TrangThai = d.TrangThai,
            NguoiXuLy = d.NguoiXuLy,
            TenNguoiXuLy = d.NguoiXuLyNavigation?.HoVaTen,
            NgayXuLy = d.NgayXuLy,
            LyDoTuChoi = d.LyDoTuChoi,
            IdPhuongTien = d.IdPhuongTien,
            IdKhuVuc = d.IdKhuVuc,
            TenKhuVuc = d.IdKhuVucNavigation?.TenKhuVuc
        };

        // =====================================================================
        // PHÍA CƯ DÂN
        // =====================================================================

        // GET: api/dondangkyguixe/cua-toi
        [HttpGet("cua-toi")]
        public async Task<IActionResult> GetDonCuaToi()
        {
            try
            {
                var me = await User.LayIdNguoiDungAsync(_context);
                if (me == null)
                    return Unauthorized(new { success = false, message = "Không xác định được danh tính người dùng" });

                var list = await _context.DonDangKyGuiXes
                    .Include(d => d.IdCanHoNavigation)
                    .Include(d => d.IdLoaiPhuongTienNavigation)
                    .Include(d => d.IdNguoiDungNavigation)
                    .Include(d => d.NguoiXuLyNavigation)
                    .Include(d => d.IdKhuVucNavigation)
                    .AsNoTracking()
                    .Where(d => d.IdNguoiDung == me.Value)
                    .OrderByDescending(d => d.NgayYeuCau)
                    .Select(d => MapToDto(d))
                    .ToListAsync();

                return Ok(new { success = true, data = list });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách đơn gửi xe của cư dân");
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        // POST: api/dondangkyguixe
        [HttpPost]
        [RequestFormLimits(MultipartBodyLengthLimit = 20_000_000)]
        [RequestSizeLimit(20_000_000)]
        public async Task<IActionResult> GuiDon([FromForm] TaoDonDangKyGuiXeForm form)
        {
            if (!ModelState.IsValid)
                return BadRequest(new { success = false, message = "Dữ liệu không hợp lệ", errors = ModelState });

            try
            {
                var me = await User.LayIdNguoiDungAsync(_context);
                if (me == null)
                    return Unauthorized(new { success = false, message = "Không xác định được danh tính người dùng" });

                // 1. Kiểm tra cư dân có đang ở tại căn hộ này không
                var cuDanHopLe = await _context.CanHoCuDans
                    .Include(c => c.IdCanHoNavigation)
                    .FirstOrDefaultAsync(c => c.IdCanHo == form.IdCanHo && c.IdNguoiDung == me.Value && c.TrangThaiHoatDong);

                if (cuDanHopLe == null)
                    return BadRequest(new { success = false, message = "Bạn không có quyền đăng ký xe cho căn hộ này hoặc căn hộ đã ngừng cư trú" });

                var idToaNha = cuDanHopLe.IdCanHoNavigation.IdToaNha;

                // 2. Kiểm tra loại phương tiện
                var loaiXe = await _context.LoaiPhuongTiens.FirstOrDefaultAsync(l => l.Id == form.IdLoaiPhuongTien && l.TrangThaiHoatDong);
                if (loaiXe == null)
                    return BadRequest(new { success = false, message = "Loại phương tiện không hợp lệ hoặc đã ngừng áp dụng" });

                // 3. Chuẩn hoá và kiểm tra trùng biển số
                var bienSo = form.BienSo.Trim().ToUpper();

                var trungXeDangSuDung = await _context.PhuongTiens
                    .AnyAsync(p => p.BienSo == bienSo && p.TrangThai == 1);
                if (trungXeDangSuDung)
                    return BadRequest(new { success = false, message = $"Biển số xe '{bienSo}' đã được đăng ký và đang sử dụng trong hệ thống" });

                var trungDonDangCho = await _context.DonDangKyGuiXes
                    .AnyAsync(d => d.BienSo == bienSo && d.TrangThai == 0);
                if (trungDonDangCho)
                    return BadRequest(new { success = false, message = $"Biển số xe '{bienSo}' đã có một đơn đăng ký đang chờ duyệt" });

                // 4. Kiểm tra & validate khu vực cư dân chọn
                // Lấy danh sách khu vực còn chỗ phù hợp với toà nhà và loại xe
                var khuVucHopLe = await _context.KhuVucGuiXes
                    .Where(k => k.IdToaNha == idToaNha
                                && k.TrangThaiHoatDong
                                && (k.IdLoaiPhuongTien == null || k.IdLoaiPhuongTien == form.IdLoaiPhuongTien)
                                && k.SoChoDaDung < k.SucChua)
                    .Select(k => k.Id)
                    .ToListAsync();

                if (!khuVucHopLe.Any())
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "Hiện tại các khu vực gửi xe của tòa nhà dành cho loại xe này đã hết chỗ. Vui lòng liên hệ ban quản lý để được hỗ trợ."
                    });
                }

                // Có khu vực còn chỗ => bắt buộc phải chọn khu vực
                if (!form.IdKhuVuc.HasValue)
                    return BadRequest(new { success = false, message = "Vui lòng chọn khu vực gửi xe" });

                if (!khuVucHopLe.Contains(form.IdKhuVuc.Value))
                    return BadRequest(new { success = false, message = "Khu vực gửi xe không hợp lệ, không còn chỗ, hoặc không thuộc tòa nhà của bạn" });

                // 5. Upload ảnh phương tiện thực tế nếu có (Kiểm tra bảo mật toàn diện qua FileSecurityHelper)
                string? duongDanAnhXe = null;
                if (form.AnhXe != null && form.AnhXe.Length > 0)
                {
                    var resultAnh = await FileSecurityHelper.LuuFileAnToanAsync(
                        form.AnhXe,
                        _env.ContentRootPath,
                        "phuongtien",
                        FileSecurityHelper.AllowedImageExtensions,
                        maxBytes: 5 * 1024 * 1024);

                    if (!resultAnh.IsValid)
                        return BadRequest(new { success = false, message = $"Ảnh xe: {resultAnh.ErrorMessage}" });

                    duongDanAnhXe = resultAnh.RelativeUrl;
                }

                // 6. Upload tệp minh chứng (cà vẹt/đăng kiểm) nếu có (Ảnh hoặc PDF)
                string? duongDanTep = null;
                if (form.TepMinhChung != null && form.TepMinhChung.Length > 0)
                {
                    var resultTep = await FileSecurityHelper.LuuFileAnToanAsync(
                        form.TepMinhChung,
                        _env.ContentRootPath,
                        "phuongtien",
                        FileSecurityHelper.AllowedDocumentExtensions,
                        maxBytes: DungLuongTepToiDa);

                    if (!resultTep.IsValid)
                        return BadRequest(new { success = false, message = $"Tệp minh chứng: {resultTep.ErrorMessage}" });

                    duongDanTep = resultTep.RelativeUrl;
                }

                // 7. Tạo đơn
                var don = new DonDangKyGuiXe
                {
                    IdCanHo = form.IdCanHo,
                    IdNguoiDung = me.Value,
                    IdLoaiPhuongTien = form.IdLoaiPhuongTien,
                    IdKhuVuc = form.IdKhuVuc.Value,
                    BienSo = bienSo,
                    HangXe = string.IsNullOrWhiteSpace(form.HangXe) ? null : form.HangXe.Trim(),
                    MauXe = string.IsNullOrWhiteSpace(form.MauXe) ? null : form.MauXe.Trim(),
                    AnhXe = duongDanAnhXe,
                    TepMinhChung = duongDanTep,
                    NgayYeuCau = VnTime.Now,
                    TrangThai = 0 // Chờ duyệt
                };

                _context.DonDangKyGuiXes.Add(don);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Cư dân {UserId} gửi đơn đăng ký gửi xe {BienSo}, khu vực {IdKhuVuc}", me.Value, bienSo, form.IdKhuVuc.Value);

                var created = await _context.DonDangKyGuiXes
                    .Include(d => d.IdCanHoNavigation)
                    .Include(d => d.IdLoaiPhuongTienNavigation)
                    .Include(d => d.IdNguoiDungNavigation)
                    .Include(d => d.IdKhuVucNavigation)
                    .FirstAsync(d => d.Id == don.Id);

                return Ok(new
                {
                    success = true,
                    message = "Gửi đơn đăng ký gửi xe thành công! Vui lòng chờ ban quản lý xét duyệt.",
                    data = MapToDto(created)
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tạo đơn đăng ký gửi xe");
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        // POST: api/dondangkyguixe/{id}/huy
        [HttpPost("{id:int}/huy")]
        public async Task<IActionResult> HuyDon(int id)
        {
            try
            {
                var me = await User.LayIdNguoiDungAsync(_context);
                if (me == null)
                    return Unauthorized(new { success = false, message = "Không xác định được danh tính người dùng" });

                var don = await _context.DonDangKyGuiXes.FirstOrDefaultAsync(d => d.Id == id);
                if (don == null)
                    return NotFound(new { success = false, message = "Không tìm thấy đơn đăng ký gửi xe" });

                if (don.IdNguoiDung != me.Value)
                    return Forbid();

                if (don.TrangThai != 0)
                    return BadRequest(new { success = false, message = "Chỉ có thể hủy đơn khi đang ở trạng thái 'Chờ duyệt'" });

                don.TrangThai = 3; // Đã hủy
                await _context.SaveChangesAsync();

                return Ok(new { success = true, message = "Hủy đơn đăng ký gửi xe thành công" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi hủy đơn đăng ký gửi xe {Id}", id);
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        // =====================================================================
        // PHÍA ADMIN
        // =====================================================================

        // GET: api/dondangkyguixe (Admin: phân trang + bộ lọc)
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetDanhSachAdmin(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] byte? trangThai = null,
            [FromQuery] string? keyword = null)
        {
            try
            {
                pageNumber = Math.Max(1, pageNumber);
                pageSize = Math.Clamp(pageSize, 1, 100);

                var query = _context.DonDangKyGuiXes
                    .Include(d => d.IdCanHoNavigation)
                    .Include(d => d.IdLoaiPhuongTienNavigation)
                    .Include(d => d.IdNguoiDungNavigation)
                    .Include(d => d.NguoiXuLyNavigation)
                    .Include(d => d.IdKhuVucNavigation)
                    .AsNoTracking()
                    .AsQueryable();

                if (trangThai.HasValue)
                {
                    query = query.Where(d => d.TrangThai == trangThai.Value);
                }

                if (!string.IsNullOrWhiteSpace(keyword))
                {
                    var kw = keyword.Trim().ToLower();
                    query = query.Where(d =>
                        d.BienSo.ToLower().Contains(kw) ||
                        d.IdCanHoNavigation.MaCanHo.ToLower().Contains(kw) ||
                        d.IdNguoiDungNavigation.HoVaTen.ToLower().Contains(kw) ||
                        (d.HangXe != null && d.HangXe.ToLower().Contains(kw)));
                }

                var totalRecords = await query.CountAsync();
                var items = await query
                    .OrderByDescending(d => d.NgayYeuCau)
                    .Skip((pageNumber - 1) * pageSize)
                    .Take(pageSize)
                    .Select(d => MapToDto(d))
                    .ToListAsync();

                return Ok(new
                {
                    success = true,
                    data = new DanhSachDonDangKyResponse
                    {
                        TotalRecords = totalRecords,
                        Items = items
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách đơn đăng ký gửi xe phía Admin");
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        // POST: api/dondangkyguixe/{id}/duyet (Admin duyệt đơn)
        [HttpPost("{id:int}/duyet")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DuyetDon(int id, [FromBody] DuyetDonDangKyRequest request)
        {
            if (!ModelState.IsValid)
                return BadRequest(new { success = false, message = "Dữ liệu không hợp lệ", errors = ModelState });

            using var tran = await _context.Database.BeginTransactionAsync();
            try
            {
                var adminId = await User.LayIdNguoiDungAsync(_context);

                var don = await _context.DonDangKyGuiXes
                    .FirstOrDefaultAsync(d => d.Id == id);

                if (don == null)
                    return NotFound(new { success = false, message = "Không tìm thấy đơn đăng ký gửi xe" });

                if (don.TrangThai != 0)
                    return BadRequest(new { success = false, message = "Đơn không ở trạng thái Chờ duyệt" });

                // Kiểm tra biển số trong PhuongTien
                var trungXe = await _context.PhuongTiens
                    .AnyAsync(p => p.BienSo == don.BienSo && p.TrangThai == 1);
                if (trungXe)
                    return BadRequest(new { success = false, message = $"Biển số '{don.BienSo}' đã tồn tại phương tiện đang sử dụng trong hệ thống" });

                // Xác định khu vực duyệt: admin có thể đổi hoặc dùng khu vực cư dân đã chọn
                var idKhuVucDuyet = request.IdKhuVuc ?? don.IdKhuVuc;
                if (!idKhuVucDuyet.HasValue)
                {
                    await tran.RollbackAsync();
                    return BadRequest(new { success = false, message = "Vui lòng chọn khu vực gửi xe để duyệt đơn" });
                }

                // Tăng SoChoDaDung bằng câu lệnh có điều kiện để tránh vượt quá SucChua khi 2 admin thao tác cùng lúc
                var updatedRows = await _context.KhuVucGuiXes
                    .Where(k => k.Id == idKhuVucDuyet.Value && k.TrangThaiHoatDong && k.SoChoDaDung < k.SucChua)
                    .ExecuteUpdateAsync(s => s.SetProperty(k => k.SoChoDaDung, k => k.SoChoDaDung + 1));

                if (updatedRows == 0)
                {
                    await tran.RollbackAsync();
                    return BadRequest(new { success = false, message = "Khu vực gửi xe đã hết chỗ hoặc không hoạt động. Đơn vẫn ở trạng thái Chờ duyệt." });
                }

                // Tạo phương tiện
                var now = VnTime.Now;
                var phuongTien = new PhuongTien
                {
                    IdCanHo = don.IdCanHo,
                    IdNguoiDung = don.IdNguoiDung,
                    IdLoaiPhuongTien = don.IdLoaiPhuongTien,
                    IdKhuVuc = idKhuVucDuyet.Value,
                    BienSo = don.BienSo,
                    HangXe = don.HangXe,
                    MauXe = don.MauXe,
                    AnhXe = don.AnhXe ?? don.TepMinhChung,
                    TrangThai = 1, // Đang sử dụng
                    NgayDangKy = now
                };

                _context.PhuongTiens.Add(phuongTien);
                await _context.SaveChangesAsync();

                // Cập nhật đơn đăng ký
                don.TrangThai = 1; // Đã duyệt
                don.IdPhuongTien = phuongTien.Id;
                don.IdKhuVuc = idKhuVucDuyet.Value;
                don.NguoiXuLy = adminId;
                don.NgayXuLy = now;

                await _context.SaveChangesAsync();
                await tran.CommitAsync();

                // Ghi nhật ký
                if (adminId.HasValue)
                {
                    _context.NhatKyHeThongs.Add(new NhatKyHeThong
                    {
                        IdNguoiDung = adminId.Value,
                        HanhDong = "Duyệt",
                        TenDoiTuong = "DonDangKyGuiXe",
                        IdDoiTuong = don.Id,
                        MoTa = $"Duyệt đơn đăng ký gửi xe: Biển số {don.BienSo} (Căn hộ ID {don.IdCanHo})",
                        NgayTao = VnTime.Now
                    });
                    await _context.SaveChangesAsync();
                }

                _logger.LogInformation("Admin {AdminId} đã duyệt đơn {DonId}, tạo phương tiện {BienSo}, khu vực {IdKhuVuc}", adminId, don.Id, don.BienSo, idKhuVucDuyet.Value);

                return Ok(new
                {
                    success = true,
                    message = "Duyệt đơn đăng ký thành công",
                    data = new { idPhuongTien = phuongTien.Id }
                });
            }
            catch (Exception ex)
            {
                await tran.RollbackAsync();
                _logger.LogError(ex, "Lỗi khi duyệt đơn gửi xe {Id}", id);
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        // POST: api/dondangkyguixe/{id}/tu-choi (Admin từ chối)
        [HttpPost("{id:int}/tu-choi")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> TuChoiDon(int id, [FromBody] TuChoiDonDangKyRequest request)
        {
            if (!ModelState.IsValid)
                return BadRequest(new { success = false, message = "Dữ liệu không hợp lệ", errors = ModelState });

            try
            {
                var adminId = await User.LayIdNguoiDungAsync(_context);

                var don = await _context.DonDangKyGuiXes.FirstOrDefaultAsync(d => d.Id == id);
                if (don == null)
                    return NotFound(new { success = false, message = "Không tìm thấy đơn đăng ký gửi xe" });

                if (don.TrangThai != 0)
                    return BadRequest(new { success = false, message = "Chỉ có thể từ chối đơn đang ở trạng thái Chờ duyệt" });

                var now = VnTime.Now;
                don.TrangThai = 2; // Từ chối
                don.LyDoTuChoi = request.LyDoTuChoi.Trim();
                don.NguoiXuLy = adminId;
                don.NgayXuLy = now;

                await _context.SaveChangesAsync();

                // Ghi nhật ký
                if (adminId.HasValue)
                {
                    _context.NhatKyHeThongs.Add(new NhatKyHeThong
                    {
                        IdNguoiDung = adminId.Value,
                        HanhDong = "Từ chối",
                        TenDoiTuong = "DonDangKyGuiXe",
                        IdDoiTuong = don.Id,
                        MoTa = $"Từ chối đơn đăng ký gửi xe: Biển số {don.BienSo} - Lý do: {don.LyDoTuChoi}",
                        NgayTao = VnTime.Now
                    });
                    await _context.SaveChangesAsync();
                }

                _logger.LogInformation("Admin {AdminId} từ chối đơn {DonId} vì: {LyDo}", adminId, don.Id, don.LyDoTuChoi);

                return Ok(new { success = true, message = "Đã từ chối đơn đăng ký gửi xe" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi từ chối đơn gửi xe {Id}", id);
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }
    }
}
