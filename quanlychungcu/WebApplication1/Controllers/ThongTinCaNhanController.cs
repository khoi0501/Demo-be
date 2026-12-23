using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Models;
using WebApplication1.Services;

namespace WebApplication1.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize] // Mọi tài khoản đã đăng nhập (cư dân hoặc admin)
    public class ThongTinCaNhanController : ControllerBase
    {
        private readonly QuanLyChungCuContext _context;
        private readonly ILogger<ThongTinCaNhanController> _logger;

        public ThongTinCaNhanController(QuanLyChungCuContext context, ILogger<ThongTinCaNhanController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET /api/thongtincanhan
        // Trả về hồ sơ + các căn hộ ĐANG ở của tài khoản đang đăng nhập
        [HttpGet]
        public async Task<IActionResult> GetThongTinCaNhan()
        {
            try
            {
                var claim = User.FindFirst("TaiKhoanId")?.Value;
                if (!int.TryParse(claim, out var taiKhoanId))
                {
                    return Unauthorized(new { success = false, message = "Token không hợp lệ" });
                }

                var idNguoiDung = await _context.TaiKhoans
                    .Where(t => t.Id == taiKhoanId)
                    .Select(t => (int?)t.IdNguoiDung)
                    .FirstOrDefaultAsync();

                if (idNguoiDung == null)
                {
                    return NotFound(new { success = false, message = "Không tìm thấy tài khoản" });
                }

                var nguoiDung = await _context.NguoiDungs
                    .AsNoTracking()
                    .FirstOrDefaultAsync(nd => nd.Id == idNguoiDung.Value);

                if (nguoiDung == null)
                {
                    return NotFound(new { success = false, message = "Không tìm thấy thông tin người dùng" });
                }

                var danhSachCanHo = await _context.CanHoCuDans
                    .AsNoTracking()
                    .Where(c => c.IdNguoiDung == nguoiDung.Id && c.TrangThaiHoatDong)
                    .OrderByDescending(c => c.LaNguoiDaiDien)
                    .ThenBy(c => c.NgayChuyenDen)
                    .Select(c => new
                    {
                        idCanHo = c.IdCanHo,
                        maCanHo = c.IdCanHoNavigation.MaCanHo,
                        soTang = c.IdCanHoNavigation.SoTang,
                        dienTich = c.IdCanHoNavigation.DienTich,
                        loaiQuanHe = (int)c.LoaiQuanHe,
                        tenLoaiQuanHe = c.LoaiQuanHe == 0 ? "Chủ hộ" : (c.LoaiQuanHe == 1 ? "Người thuê" : "Thành viên"),
                        laNguoiDaiDien = c.LaNguoiDaiDien,
                        ngayChuyenDen = c.NgayChuyenDen
                    })
                    .ToListAsync();

                return Ok(new
                {
                    success = true,
                    message = "Lấy thông tin cá nhân thành công",
                    data = new
                    {
                        id = nguoiDung.Id,
                        hoVaTen = nguoiDung.HoVaTen,
                        soDienThoai = nguoiDung.SoDienThoai,
                        anhDaiDien = FileUrlHelper.NormalizeUploadUrl(Request, nguoiDung.AnhDaiDien),
                        gioiTinh = nguoiDung.GioiTinh,
                        ngaySinh = nguoiDung.NgaySinh,
                        soCccd = nguoiDung.SoCccd,
                        diaChi = nguoiDung.DiaChi,
                        queQuan = nguoiDung.QueQuan,
                        quocTich = nguoiDung.QuocTich,
                        trangThai = nguoiDung.TrangThai,
                        danhSachCanHo
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy thông tin cá nhân");
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }
    }
}
