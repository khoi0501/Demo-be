using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.DTOs.PhanLoaiNguoiDung;
using WebApplication1.Models;

namespace WebApplication1.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Admin")] // Chỉ Admin được quản lý phân loại
    public class PhanLoaiNguoiDungController : ControllerBase
    {
        private readonly QuanLyChungCuContext _context;
        private readonly ILogger<PhanLoaiNguoiDungController> _logger;

        public PhanLoaiNguoiDungController(QuanLyChungCuContext context, ILogger<PhanLoaiNguoiDungController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET /api/phanloainguoidung
        // Lấy danh sách tất cả phân loại, kèm số lượng tài khoản đang sử dụng
        [HttpGet]
        public async Task<IActionResult> GetDanhSach()
        {
            try
            {
                var list = await _context.PhanLoaiNguoiDungs
                    .Select(pl => new PhanLoaiNguoiDungDTO
                    {
                        Id = pl.Id,
                        TenPhanLoai = pl.TenPhanLoai,
                        SoLuongTaiKhoan = pl.TaiKhoans.Count(tk => tk.TrangThaiHoatDong)
                    })
                    .OrderBy(pl => pl.TenPhanLoai)
                    .ToListAsync();

                return Ok(new { success = true, message = "Lấy danh sách phân loại thành công", data = list });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách phân loại người dùng");
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        // GET /api/phanloainguoidung/{id}
        [HttpGet("{id}")]
        public async Task<IActionResult> GetChiTiet(int id)
        {
            try
            {
                var phanLoai = await _context.PhanLoaiNguoiDungs
                    .Where(pl => pl.Id == id)
                    .Select(pl => new PhanLoaiNguoiDungDTO
                    {
                        Id = pl.Id,
                        TenPhanLoai = pl.TenPhanLoai,
                        SoLuongTaiKhoan = pl.TaiKhoans.Count(tk => tk.TrangThaiHoatDong)
                    })
                    .FirstOrDefaultAsync();

                if (phanLoai == null)
                {
                    return NotFound(new { success = false, message = "Không tìm thấy phân loại" });
                }

                return Ok(new { success = true, message = "Lấy chi tiết thành công", data = phanLoai });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy chi tiết phân loại {Id}", id);
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        // POST /api/phanloainguoidung
        // Tạo phân loại mới
        [HttpPost]
        public async Task<IActionResult> TaoMoi([FromBody] PhanLoaiNguoiDungCreateDTO request)
        {
            try
            {
                // Kiểm tra trùng tên
                var daTonTai = await _context.PhanLoaiNguoiDungs
                    .AnyAsync(pl => pl.TenPhanLoai.ToLower() == request.TenPhanLoai.ToLower());

                if (daTonTai)
                {
                    return BadRequest(new { success = false, message = "Tên phân loại đã tồn tại" });
                }

                var phanLoai = new PhanLoaiNguoiDung
                {
                    TenPhanLoai = request.TenPhanLoai
                };

                _context.PhanLoaiNguoiDungs.Add(phanLoai);
                await _context.SaveChangesAsync();

                var dto = new PhanLoaiNguoiDungDTO
                {
                    Id = phanLoai.Id,
                    TenPhanLoai = phanLoai.TenPhanLoai,
                    SoLuongTaiKhoan = 0
                };

                return Ok(new { success = true, message = "Tạo phân loại thành công", data = dto });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tạo phân loại người dùng");
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống khi tạo" });
            }
        }

        // PUT /api/phanloainguoidung/{id}
        // Cập nhật phân loại
        [HttpPut("{id}")]
        public async Task<IActionResult> CapNhat(int id, [FromBody] PhanLoaiNguoiDungUpdateDTO request)
        {
            try
            {
                var phanLoai = await _context.PhanLoaiNguoiDungs.FirstOrDefaultAsync(pl => pl.Id == id);
                if (phanLoai == null)
                {
                    return NotFound(new { success = false, message = "Không tìm thấy phân loại" });
                }

                // Kiểm tra trùng tên (trừ chính nó)
                var daTonTai = await _context.PhanLoaiNguoiDungs
                    .AnyAsync(pl => pl.Id != id && pl.TenPhanLoai.ToLower() == request.TenPhanLoai.ToLower());

                if (daTonTai)
                {
                    return BadRequest(new { success = false, message = "Tên phân loại đã tồn tại" });
                }

                phanLoai.TenPhanLoai = request.TenPhanLoai;
                await _context.SaveChangesAsync();

                var dto = new PhanLoaiNguoiDungDTO
                {
                    Id = phanLoai.Id,
                    TenPhanLoai = phanLoai.TenPhanLoai,
                    SoLuongTaiKhoan = await _context.TaiKhoans.CountAsync(tk => tk.IdPhanLoaiNguoiDung == id && tk.TrangThaiHoatDong)
                };

                return Ok(new { success = true, message = "Cập nhật phân loại thành công", data = dto });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi cập nhật phân loại {Id}", id);
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống khi cập nhật" });
            }
        }

        // DELETE /api/phanloainguoidung/{id}
        // Xóa phân loại - chỉ cho phép nếu không có tài khoản nào đang dùng
        [HttpDelete("{id}")]
        public async Task<IActionResult> Xoa(int id)
        {
            try
            {
                var phanLoai = await _context.PhanLoaiNguoiDungs
                    .Include(pl => pl.TaiKhoans)
                    .FirstOrDefaultAsync(pl => pl.Id == id);

                if (phanLoai == null)
                {
                    return NotFound(new { success = false, message = "Không tìm thấy phân loại" });
                }

                // Kiểm tra ràng buộc: không được xóa nếu đang có tài khoản sử dụng
                var soTaiKhoanDangDung = phanLoai.TaiKhoans.Count(tk => tk.TrangThaiHoatDong);
                if (soTaiKhoanDangDung > 0)
                {
                    return BadRequest(new { success = false, message = $"Không thể xóa vì đang có {soTaiKhoanDangDung} tài khoản đang sử dụng phân loại này. Vui lòng chuyển tài khoản sang phân loại khác trước khi xóa." });
                }

                _context.PhanLoaiNguoiDungs.Remove(phanLoai);
                await _context.SaveChangesAsync();

                return Ok(new { success = true, message = "Xóa phân loại thành công" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xóa phân loại {Id}", id);
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống khi xóa" });
            }
        }
    }
}