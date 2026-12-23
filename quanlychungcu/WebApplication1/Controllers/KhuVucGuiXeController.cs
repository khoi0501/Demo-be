using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.DTOs.QuanLyPhuongTien;
using WebApplication1.Extensions;
using WebApplication1.Models;

namespace WebApplication1.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class KhuVucGuiXeController : ControllerBase
    {
        private readonly QuanLyChungCuContext _context;
        private readonly ILogger<KhuVucGuiXeController> _logger;

        public KhuVucGuiXeController(QuanLyChungCuContext context, ILogger<KhuVucGuiXeController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: api/khuvucguixe/con-cho?idLoaiPhuongTien=&idToaNha=
        // Dành cho cư dân tra cứu và hiển thị khi đăng ký xe
        [HttpGet("con-cho")]
        public async Task<IActionResult> GetKhuVucConCho([FromQuery] int? idLoaiPhuongTien, [FromQuery] int? idToaNha)
        {
            try
            {
                var query = _context.KhuVucGuiXes
                    .Include(k => k.IdToaNhaNavigation)
                    .Include(k => k.IdLoaiPhuongTienNavigation)
                    .AsNoTracking()
                    .Where(k => k.TrangThaiHoatDong);

                // Nếu cư dân đăng nhập và không truyền idToaNha cụ thể, ưu tiên lọc theo các toà nhà mà cư dân đang cư trú
                if (!idToaNha.HasValue)
                {
                    var idNguoiDung = await User.LayIdNguoiDungAsync(_context);
                    if (idNguoiDung.HasValue)
                    {
                        var toaNhaCuaCuDan = await _context.CanHoCuDans
                            .Where(c => c.IdNguoiDung == idNguoiDung.Value && c.TrangThaiHoatDong)
                            .Select(c => c.IdCanHoNavigation.IdToaNha)
                            .Distinct()
                            .ToListAsync();

                        if (toaNhaCuaCuDan.Any())
                        {
                            query = query.Where(k => toaNhaCuaCuDan.Contains(k.IdToaNha));
                        }
                    }
                }
                else
                {
                    query = query.Where(k => k.IdToaNha == idToaNha.Value);
                }

                if (idLoaiPhuongTien.HasValue)
                {
                    query = query.Where(k => k.IdLoaiPhuongTien == null || k.IdLoaiPhuongTien == idLoaiPhuongTien.Value);
                }

                var list = await query
                    .OrderBy(k => k.IdToaNha)
                    .ThenBy(k => k.TenKhuVuc)
                    .Select(k => new KhuVucGuiXeDTO
                    {
                        Id = k.Id,
                        IdToaNha = k.IdToaNha,
                        TenToaNha = k.IdToaNhaNavigation.TenToaNha,
                        TenKhuVuc = k.TenKhuVuc,
                        IdLoaiPhuongTien = k.IdLoaiPhuongTien,
                        TenLoaiPhuongTien = k.IdLoaiPhuongTienNavigation != null ? k.IdLoaiPhuongTienNavigation.TenLoai : "Tất cả các loại xe",
                        SucChua = k.SucChua,
                        SoChoDaDung = k.SoChoDaDung,
                        TrangThaiHoatDong = k.TrangThaiHoatDong
                    })
                    .ToListAsync();

                return Ok(new { success = true, data = list });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy khu vực gửi xe còn chỗ");
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        // GET: api/khuvucguixe
        // Dành cho admin xem danh sách tất cả khu vực
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetDanhSach([FromQuery] int? idToaNha, [FromQuery] int? idLoaiPhuongTien)
        {
            try
            {
                var query = _context.KhuVucGuiXes
                    .Include(k => k.IdToaNhaNavigation)
                    .Include(k => k.IdLoaiPhuongTienNavigation)
                    .AsNoTracking()
                    .AsQueryable();

                if (idToaNha.HasValue)
                    query = query.Where(k => k.IdToaNha == idToaNha.Value);

                if (idLoaiPhuongTien.HasValue)
                    query = query.Where(k => k.IdLoaiPhuongTien == idLoaiPhuongTien.Value);

                var list = await query
                    .OrderBy(k => k.IdToaNha)
                    .ThenBy(k => k.TenKhuVuc)
                    .Select(k => new KhuVucGuiXeDTO
                    {
                        Id = k.Id,
                        IdToaNha = k.IdToaNha,
                        TenToaNha = k.IdToaNhaNavigation.TenToaNha,
                        TenKhuVuc = k.TenKhuVuc,
                        IdLoaiPhuongTien = k.IdLoaiPhuongTien,
                        TenLoaiPhuongTien = k.IdLoaiPhuongTienNavigation != null ? k.IdLoaiPhuongTienNavigation.TenLoai : "Tất cả các loại xe",
                        SucChua = k.SucChua,
                        SoChoDaDung = k.SoChoDaDung,
                        TrangThaiHoatDong = k.TrangThaiHoatDong
                    })
                    .ToListAsync();

                return Ok(new { success = true, data = list });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách khu vực gửi xe");
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        // POST: api/khuvucguixe
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Tao([FromBody] KhuVucGuiXeRequestDTO request)
        {
            if (!ModelState.IsValid)
                return BadRequest(new { success = false, message = "Dữ liệu không hợp lệ", errors = ModelState });

            try
            {
                if (!request.IdToaNha.HasValue)
                    return BadRequest(new { success = false, message = "Vui lòng chọn toà nhà" });

                var toaNhaExists = await _context.ToaNhas.AnyAsync(t => t.Id == request.IdToaNha.Value);
                if (!toaNhaExists)
                    return BadRequest(new { success = false, message = "Toà nhà không tồn tại" });

                if (request.IdLoaiPhuongTien.HasValue)
                {
                    var loaiExists = await _context.LoaiPhuongTiens.AnyAsync(l => l.Id == request.IdLoaiPhuongTien.Value);
                    if (!loaiExists)
                        return BadRequest(new { success = false, message = "Loại phương tiện không tồn tại" });
                }

                if (request.SucChua < request.SoChoDaDung)
                    return BadRequest(new { success = false, message = "Sức chứa không được nhỏ hơn số chỗ đã dùng" });

                var entity = new KhuVucGuiXe
                {
                    IdToaNha = request.IdToaNha.Value,
                    TenKhuVuc = request.TenKhuVuc.Trim(),
                    IdLoaiPhuongTien = request.IdLoaiPhuongTien,
                    SucChua = request.SucChua,
                    SoChoDaDung = request.SoChoDaDung,
                    TrangThaiHoatDong = request.TrangThaiHoatDong
                };

                _context.KhuVucGuiXes.Add(entity);
                await _context.SaveChangesAsync();

                // Lấy lại kèm navigation
                var created = await _context.KhuVucGuiXes
                    .Include(k => k.IdToaNhaNavigation)
                    .Include(k => k.IdLoaiPhuongTienNavigation)
                    .FirstAsync(k => k.Id == entity.Id);

                return Ok(new
                {
                    success = true,
                    message = "Thêm khu vực gửi xe thành công",
                    data = new KhuVucGuiXeDTO
                    {
                        Id = created.Id,
                        IdToaNha = created.IdToaNha,
                        TenToaNha = created.IdToaNhaNavigation.TenToaNha,
                        TenKhuVuc = created.TenKhuVuc,
                        IdLoaiPhuongTien = created.IdLoaiPhuongTien,
                        TenLoaiPhuongTien = created.IdLoaiPhuongTienNavigation?.TenLoai ?? "Tất cả các loại xe",
                        SucChua = created.SucChua,
                        SoChoDaDung = created.SoChoDaDung,
                        TrangThaiHoatDong = created.TrangThaiHoatDong
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tạo khu vực gửi xe");
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        // PUT: api/khuvucguixe/{id}
        [HttpPut("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CapNhat(int id, [FromBody] KhuVucGuiXeRequestDTO request)
        {
            if (!ModelState.IsValid)
                return BadRequest(new { success = false, message = "Dữ liệu không hợp lệ", errors = ModelState });

            try
            {
                var entity = await _context.KhuVucGuiXes.FindAsync(id);
                if (entity == null)
                    return NotFound(new { success = false, message = "Không tìm thấy khu vực gửi xe" });

                if (request.IdToaNha.HasValue)
                {
                    var toaNhaExists = await _context.ToaNhas.AnyAsync(t => t.Id == request.IdToaNha.Value);
                    if (!toaNhaExists)
                        return BadRequest(new { success = false, message = "Toà nhà không tồn tại" });
                    entity.IdToaNha = request.IdToaNha.Value;
                }

                if (request.IdLoaiPhuongTien.HasValue)
                {
                    var loaiExists = await _context.LoaiPhuongTiens.AnyAsync(l => l.Id == request.IdLoaiPhuongTien.Value);
                    if (!loaiExists)
                        return BadRequest(new { success = false, message = "Loại phương tiện không tồn tại" });
                }

                if (request.SucChua < request.SoChoDaDung)
                    return BadRequest(new { success = false, message = "Sức chứa không được nhỏ hơn số chỗ đã dùng" });

                entity.TenKhuVuc = request.TenKhuVuc.Trim();
                entity.IdLoaiPhuongTien = request.IdLoaiPhuongTien;
                entity.SucChua = request.SucChua;
                entity.SoChoDaDung = request.SoChoDaDung; // Cho phép sửa thủ công để chỉnh lệch
                entity.TrangThaiHoatDong = request.TrangThaiHoatDong;

                await _context.SaveChangesAsync();

                var updated = await _context.KhuVucGuiXes
                    .Include(k => k.IdToaNhaNavigation)
                    .Include(k => k.IdLoaiPhuongTienNavigation)
                    .FirstAsync(k => k.Id == entity.Id);

                return Ok(new
                {
                    success = true,
                    message = "Cập nhật khu vực gửi xe thành công",
                    data = new KhuVucGuiXeDTO
                    {
                        Id = updated.Id,
                        IdToaNha = updated.IdToaNha,
                        TenToaNha = updated.IdToaNhaNavigation.TenToaNha,
                        TenKhuVuc = updated.TenKhuVuc,
                        IdLoaiPhuongTien = updated.IdLoaiPhuongTien,
                        TenLoaiPhuongTien = updated.IdLoaiPhuongTienNavigation?.TenLoai ?? "Tất cả các loại xe",
                        SucChua = updated.SucChua,
                        SoChoDaDung = updated.SoChoDaDung,
                        TrangThaiHoatDong = updated.TrangThaiHoatDong
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi cập nhật khu vực gửi xe {Id}", id);
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        // DELETE: api/khuvucguixe/{id}
        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Xoa(int id)
        {
            try
            {
                var entity = await _context.KhuVucGuiXes.FindAsync(id);
                if (entity == null)
                    return NotFound(new { success = false, message = "Không tìm thấy khu vực gửi xe" });

                if (entity.SoChoDaDung > 0)
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = $"Không thể xoá khu vực đang có {entity.SoChoDaDung} phương tiện sử dụng. Hãy điều chuyển xe hoặc giảm số chỗ đã dùng về 0 trước."
                    });
                }

                _context.KhuVucGuiXes.Remove(entity);
                await _context.SaveChangesAsync();

                return Ok(new { success = true, message = "Xoá khu vực gửi xe thành công" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xóa khu vực gửi xe {Id}", id);
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }
    }
}
