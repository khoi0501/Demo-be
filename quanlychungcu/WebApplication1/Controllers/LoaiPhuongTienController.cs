using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.DTOs.QuanLyPhuongTien;
using WebApplication1.Models;

namespace WebApplication1.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class LoaiPhuongTienController : ControllerBase
    {
        private readonly QuanLyChungCuContext _context;
        private readonly ILogger<LoaiPhuongTienController> _logger;

        public LoaiPhuongTienController(QuanLyChungCuContext context, ILogger<LoaiPhuongTienController> logger)
        {
            _context = context;
            _logger = logger;
        }

        private async Task KiemTraVaSeedLoaiPhuongTienMacDinhAsync()
        {
            if (!await _context.LoaiPhuongTiens.AnyAsync())
            {
                var macDinh = new List<LoaiPhuongTien>
                {
                    new() { TenLoai = "Xe đạp", PhiHangThang = 50000m, TrangThaiHoatDong = true },
                    new() { TenLoai = "Xe máy", PhiHangThang = 120000m, TrangThaiHoatDong = true },
                    new() { TenLoai = "Ô tô", PhiHangThang = 1200000m, TrangThaiHoatDong = true }
                };
                _context.LoaiPhuongTiens.AddRange(macDinh);
                await _context.SaveChangesAsync();
                _logger.LogInformation("Đã khởi tạo các loại phương tiện mặc định.");
            }
        }

        // GET: api/loaiphuongtien (Dành cho cư dân & chọn loại khi đăng ký)
        [HttpGet]
        public async Task<IActionResult> GetDanhSachHoatDong()
        {
            try
            {
                await KiemTraVaSeedLoaiPhuongTienMacDinhAsync();

                var list = await _context.LoaiPhuongTiens
                    .AsNoTracking()
                    .Where(l => l.TrangThaiHoatDong)
                    .OrderBy(l => l.PhiHangThang)
                    .Select(l => new LoaiPhuongTienDTO
                    {
                        Id = l.Id,
                        TenLoai = l.TenLoai,
                        PhiHangThang = l.PhiHangThang,
                        TrangThaiHoatDong = l.TrangThaiHoatDong,
                        SoLuongXe = l.PhuongTiens.Count(p => p.TrangThai == 1)
                    })
                    .ToListAsync();

                return Ok(new { success = true, data = list });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách loại phương tiện hoạt động");
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        // GET: api/loaiphuongtien/quan-ly (Dành cho admin)
        [HttpGet("quan-ly")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetDanhSachQuanLy()
        {
            try
            {
                await KiemTraVaSeedLoaiPhuongTienMacDinhAsync();

                var list = await _context.LoaiPhuongTiens
                    .AsNoTracking()
                    .OrderByDescending(l => l.TrangThaiHoatDong)
                    .ThenBy(l => l.Id)
                    .Select(l => new LoaiPhuongTienDTO
                    {
                        Id = l.Id,
                        TenLoai = l.TenLoai,
                        PhiHangThang = l.PhiHangThang,
                        TrangThaiHoatDong = l.TrangThaiHoatDong,
                        SoLuongXe = l.PhuongTiens.Count(p => p.TrangThai == 1)
                    })
                    .ToListAsync();

                return Ok(new { success = true, data = list });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách quản lý loại phương tiện");
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        // POST: api/loaiphuongtien/quan-ly
        [HttpPost("quan-ly")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Tao([FromBody] LoaiPhuongTienRequestDTO request)
        {
            if (!ModelState.IsValid)
                return BadRequest(new { success = false, message = "Dữ liệu không hợp lệ", errors = ModelState });

            try
            {
                var tenLoai = request.TenLoai.Trim();
                var exists = await _context.LoaiPhuongTiens.AnyAsync(l => l.TenLoai.ToLower() == tenLoai.ToLower());
                if (exists)
                    return BadRequest(new { success = false, message = "Tên loại phương tiện đã tồn tại" });

                var entity = new LoaiPhuongTien
                {
                    TenLoai = tenLoai,
                    PhiHangThang = request.PhiHangThang,
                    TrangThaiHoatDong = request.TrangThaiHoatDong
                };

                _context.LoaiPhuongTiens.Add(entity);
                await _context.SaveChangesAsync();

                return Ok(new
                {
                    success = true,
                    message = "Thêm loại phương tiện thành công",
                    data = new LoaiPhuongTienDTO
                    {
                        Id = entity.Id,
                        TenLoai = entity.TenLoai,
                        PhiHangThang = entity.PhiHangThang,
                        TrangThaiHoatDong = entity.TrangThaiHoatDong,
                        SoLuongXe = 0
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tạo loại phương tiện");
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        // PUT: api/loaiphuongtien/quan-ly/{id}
        [HttpPut("quan-ly/{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CapNhat(int id, [FromBody] LoaiPhuongTienRequestDTO request)
        {
            if (!ModelState.IsValid)
                return BadRequest(new { success = false, message = "Dữ liệu không hợp lệ", errors = ModelState });

            try
            {
                var entity = await _context.LoaiPhuongTiens.FindAsync(id);
                if (entity == null)
                    return NotFound(new { success = false, message = "Không tìm thấy loại phương tiện" });

                var tenLoai = request.TenLoai.Trim();
                var exists = await _context.LoaiPhuongTiens.AnyAsync(l => l.Id != id && l.TenLoai.ToLower() == tenLoai.ToLower());
                if (exists)
                    return BadRequest(new { success = false, message = "Tên loại phương tiện đã tồn tại" });

                entity.TenLoai = tenLoai;
                entity.PhiHangThang = request.PhiHangThang;
                entity.TrangThaiHoatDong = request.TrangThaiHoatDong;

                await _context.SaveChangesAsync();

                return Ok(new
                {
                    success = true,
                    message = "Cập nhật loại phương tiện thành công",
                    data = new LoaiPhuongTienDTO
                    {
                        Id = entity.Id,
                        TenLoai = entity.TenLoai,
                        PhiHangThang = entity.PhiHangThang,
                        TrangThaiHoatDong = entity.TrangThaiHoatDong
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi cập nhật loại phương tiện {Id}", id);
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        // DELETE: api/loaiphuongtien/quan-ly/{id}
        [HttpDelete("quan-ly/{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Xoa(int id)
        {
            try
            {
                var entity = await _context.LoaiPhuongTiens.FindAsync(id);
                if (entity == null)
                    return NotFound(new { success = false, message = "Không tìm thấy loại phương tiện" });

                var dangSuDung = await _context.PhuongTiens.AnyAsync(p => p.IdLoaiPhuongTien == id)
                    || await _context.DonDangKyGuiXes.AnyAsync(d => d.IdLoaiPhuongTien == id)
                    || await _context.KhuVucGuiXes.AnyAsync(k => k.IdLoaiPhuongTien == id);

                if (dangSuDung)
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "Loại phương tiện đang được sử dụng bởi xe, đơn đăng ký hoặc khu vực gửi xe. Vui lòng tắt trạng thái hoạt động thay vì xoá."
                    });
                }

                _context.LoaiPhuongTiens.Remove(entity);
                await _context.SaveChangesAsync();

                return Ok(new { success = true, message = "Xoá loại phương tiện thành công" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xóa loại phương tiện {Id}", id);
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }
    }
}
