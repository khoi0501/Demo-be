using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.DTOs.LoaiPhi;
using WebApplication1.Extensions;
using WebApplication1.Models;
using WebApplication1.Services;

namespace WebApplication1.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Admin")]
    public class LoaiPhiController : ControllerBase
    {
        private readonly QuanLyChungCuContext _context;
        private readonly ILogger<LoaiPhiController> _logger;

        public LoaiPhiController(QuanLyChungCuContext context, ILogger<LoaiPhiController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET /api/loaiphi?keyword=&chiHoatDong=true
        [HttpGet]
        public async Task<IActionResult> GetDanhSach(
            [FromQuery] string? keyword = null,
            [FromQuery] bool? chiHoatDong = null)
        {
            try
            {
                var query = _context.LoaiPhis.AsQueryable();

                if (!string.IsNullOrWhiteSpace(keyword))
                {
                    var kw = keyword.Trim().ToLower();
                    query = query.Where(l =>
                        l.MaPhi.ToLower().Contains(kw) ||
                        l.TenPhi.ToLower().Contains(kw));
                }

                if (chiHoatDong.HasValue)
                    query = query.Where(l => l.TrangThaiHoatDong == chiHoatDong.Value);

                var list = await query
                    .OrderBy(l => l.LaPhiDinhKy ? 0 : 1)
                    .ThenBy(l => l.MaPhi)
                    .Select(l => new LoaiPhiDTO
                    {
                        Id = l.Id,
                        MaPhi = l.MaPhi,
                        TenPhi = l.TenPhi,
                        CachTinh = l.CachTinh,
                        DonGia = l.DonGia,
                        DonViTinh = l.DonViTinh,
                        LaPhiDinhKy = l.LaPhiDinhKy,
                        TrangThaiHoatDong = l.TrangThaiHoatDong,
                        SoHoaDonDungToi = l.ChiTietHoaDons.Count()
                    })
                    .ToListAsync();

                return Ok(new { success = true, data = list });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách loại phí");
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        // GET /api/loaiphi/{id}
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetChiTiet(int id)
        {
            try
            {
                var item = await _context.LoaiPhis
                    .Where(l => l.Id == id)
                    .Select(l => new LoaiPhiDTO
                    {
                        Id = l.Id,
                        MaPhi = l.MaPhi,
                        TenPhi = l.TenPhi,
                        CachTinh = l.CachTinh,
                        DonGia = l.DonGia,
                        DonViTinh = l.DonViTinh,
                        LaPhiDinhKy = l.LaPhiDinhKy,
                        TrangThaiHoatDong = l.TrangThaiHoatDong,
                        SoHoaDonDungToi = l.ChiTietHoaDons.Count()
                    })
                    .FirstOrDefaultAsync();

                if (item == null)
                    return NotFound(new { success = false, message = "Không tìm thấy loại phí" });

                return Ok(new { success = true, data = item });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy chi tiết loại phí {Id}", id);
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        // POST /api/loaiphi
        [HttpPost]
        public async Task<IActionResult> TaoMoi([FromBody] LoaiPhiCreateDTO request)
        {
            try
            {
                // Tự động sinh mã phí nếu để trống
                string maPhi = request.MaPhi?.Trim().ToUpper() ?? "";
                if (string.IsNullOrWhiteSpace(maPhi))
                {
                    var slug = string.Concat(request.TenPhi.Normalize(System.Text.NormalizationForm.FormD)
                        .Where(c => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark))
                        .Replace("đ", "d").Replace("Đ", "D");
                    maPhi = System.Text.RegularExpressions.Regex.Replace(slug, @"[^a-zA-Z0-9]+", "_").Trim('_').ToUpper();
                    if (string.IsNullOrWhiteSpace(maPhi)) maPhi = $"LP_{VnTime.Now.Ticks % 10000}";
                }

                // Kiểm tra trùng mã
                var trungMa = await _context.LoaiPhis
                    .AnyAsync(l => l.MaPhi.ToUpper() == maPhi);
                if (trungMa)
                    return BadRequest(new { success = false, message = $"Mã phí '{maPhi}' đã tồn tại" });

                // Lấy IdToaNha đầu tiên
                var idToaNha = await _context.ToaNhas.Select(t => t.Id).FirstOrDefaultAsync();

                var loaiPhi = new Models.LoaiPhi
                {
                    IdToaNha = idToaNha == 0 ? null : idToaNha,
                    MaPhi = maPhi,
                    TenPhi = request.TenPhi.Trim(),
                    CachTinh = request.CachTinh,
                    DonGia = request.DonGia,
                    DonViTinh = request.DonViTinh?.Trim(),
                    LaPhiDinhKy = request.LaPhiDinhKy,
                    TrangThaiHoatDong = request.TrangThaiHoatDong
                };

                _context.LoaiPhis.Add(loaiPhi);

                // Ghi nhật ký
                var idNguoiDung = await User.LayIdNguoiDungAsync(_context);
                if (idNguoiDung.HasValue)
                    _context.NhatKyHeThongs.Add(new NhatKyHeThong
                    {
                        IdNguoiDung = idNguoiDung.Value,
                        HanhDong = "Thêm",
                        TenDoiTuong = "LoaiPhi",
                        IdDoiTuong = 0,
                        MoTa = $"Thêm loại phí: {loaiPhi.TenPhi} ({loaiPhi.MaPhi})",
                        NgayTao = VnTime.Now
                    });

                await _context.SaveChangesAsync();

                return Ok(new
                {
                    success = true,
                    message = "Thêm loại phí thành công",
                    data = new LoaiPhiDTO
                    {
                        Id = loaiPhi.Id,
                        MaPhi = loaiPhi.MaPhi,
                        TenPhi = loaiPhi.TenPhi,
                        CachTinh = loaiPhi.CachTinh,
                        DonGia = loaiPhi.DonGia,
                        DonViTinh = loaiPhi.DonViTinh,
                        LaPhiDinhKy = loaiPhi.LaPhiDinhKy,
                        TrangThaiHoatDong = loaiPhi.TrangThaiHoatDong,
                        SoHoaDonDungToi = 0
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tạo loại phí");
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        // PUT /api/loaiphi/{id}
        [HttpPut("{id:int}")]
        public async Task<IActionResult> CapNhat(int id, [FromBody] LoaiPhiUpdateDTO request)
        {
            try
            {
                var loaiPhi = await _context.LoaiPhis.FirstOrDefaultAsync(l => l.Id == id);
                if (loaiPhi == null)
                    return NotFound(new { success = false, message = "Không tìm thấy loại phí" });

                loaiPhi.TenPhi = request.TenPhi.Trim();
                loaiPhi.CachTinh = request.CachTinh;
                loaiPhi.DonGia = request.DonGia;
                loaiPhi.DonViTinh = request.DonViTinh?.Trim();
                loaiPhi.LaPhiDinhKy = request.LaPhiDinhKy;
                loaiPhi.TrangThaiHoatDong = request.TrangThaiHoatDong;

                // Ghi nhật ký
                var idNguoiDung = await User.LayIdNguoiDungAsync(_context);
                if (idNguoiDung.HasValue)
                    _context.NhatKyHeThongs.Add(new NhatKyHeThong
                    {
                        IdNguoiDung = idNguoiDung.Value,
                        HanhDong = "Sửa",
                        TenDoiTuong = "LoaiPhi",
                        IdDoiTuong = id,
                        MoTa = $"Cập nhật loại phí: {loaiPhi.TenPhi} ({loaiPhi.MaPhi})",
                        NgayTao = VnTime.Now
                    });

                await _context.SaveChangesAsync();

                return Ok(new { success = true, message = "Cập nhật loại phí thành công" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi cập nhật loại phí {Id}", id);
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        // PATCH /api/loaiphi/{id}/trang-thai  — bật/tắt hoạt động
        [HttpPatch("{id:int}/trang-thai")]
        public async Task<IActionResult> DoiTrangThai(int id)
        {
            try
            {
                var loaiPhi = await _context.LoaiPhis.FirstOrDefaultAsync(l => l.Id == id);
                if (loaiPhi == null)
                    return NotFound(new { success = false, message = "Không tìm thấy loại phí" });

                loaiPhi.TrangThaiHoatDong = !loaiPhi.TrangThaiHoatDong;

                var idNguoiDung = await User.LayIdNguoiDungAsync(_context);
                if (idNguoiDung.HasValue)
                {
                    _context.NhatKyHeThongs.Add(new NhatKyHeThong
                    {
                        IdNguoiDung = idNguoiDung.Value,
                        HanhDong = "Cập nhật",
                        TenDoiTuong = "LoaiPhi",
                        IdDoiTuong = id,
                        MoTa = $"{(loaiPhi.TrangThaiHoatDong ? "Kích hoạt" : "Tắt")} loại phí: {loaiPhi.TenPhi}",
                        NgayTao = VnTime.Now
                    });
                }

                await _context.SaveChangesAsync();

                return Ok(new
                {
                    success = true,
                    message = loaiPhi.TrangThaiHoatDong ? "Đã kích hoạt loại phí" : "Đã tắt loại phí",
                    trangThaiMoi = loaiPhi.TrangThaiHoatDong
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi đổi trạng thái loại phí {Id}", id);
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        // DELETE /api/loaiphi/{id}
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Xoa(int id)
        {
            try
            {
                var loaiPhi = await _context.LoaiPhis
                    .Include(l => l.ChiTietHoaDons)
                    .Include(l => l.ChiSoDienNuocs)
                    .FirstOrDefaultAsync(l => l.Id == id);

                if (loaiPhi == null)
                    return NotFound(new { success = false, message = "Không tìm thấy loại phí" });

                if (loaiPhi.ChiTietHoaDons.Count > 0)
                    return BadRequest(new
                    {
                        success = false,
                        message = $"Không thể xóa vì loại phí đang được dùng trong {loaiPhi.ChiTietHoaDons.Count} hóa đơn. Hãy dùng nút Tắt hoạt động thay vì xóa."
                    });

                if (loaiPhi.ChiSoDienNuocs.Count > 0)
                    return BadRequest(new
                    {
                        success = false,
                        message = $"Không thể xóa vì đang có {loaiPhi.ChiSoDienNuocs.Count} bản ghi chỉ số điện/nước liên kết."
                    });

                var tenPhi = loaiPhi.TenPhi;
                _context.LoaiPhis.Remove(loaiPhi);

                var idNguoiDung = await User.LayIdNguoiDungAsync(_context);
                if (idNguoiDung.HasValue)
                    _context.NhatKyHeThongs.Add(new NhatKyHeThong
                    {
                        IdNguoiDung = idNguoiDung.Value,
                        HanhDong = "Xóa",
                        TenDoiTuong = "LoaiPhi",
                        IdDoiTuong = id,
                        MoTa = $"Xóa loại phí: {tenPhi}",
                        NgayTao = VnTime.Now
                    });

                await _context.SaveChangesAsync();
                return Ok(new { success = true, message = "Xóa loại phí thành công" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xóa loại phí {Id}", id);
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }
    }
}
