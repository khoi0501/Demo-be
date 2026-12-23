using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using WebApplication1.DTOs.ToaNha;
using WebApplication1.Models;
using WebApplication1.Services;

namespace WebApplication1.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ToaNhaController : ControllerBase
    {
        private readonly QuanLyChungCuContext _context;
        private readonly ILogger<ToaNhaController> _logger;

        public ToaNhaController(QuanLyChungCuContext context, ILogger<ToaNhaController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // 1. GET /api/toanha
        // Cho phép: Admin và User (cư dân) đều xem được
        [HttpGet]
        [Authorize] // Bắt buộc đăng nhập, nhưng không giới hạn role
        public async Task<IActionResult> GetThongTinToaNha()
        {
            try
            {
                // Lấy dòng dữ liệu ToaNha duy nhất (FirstOrDefault vì chỉ có tối đa 1 dòng)
                var toaNha = await _context.ToaNhas.FirstOrDefaultAsync();

                if (toaNha == null)
                {
                    // Bảng trống: trả về daKhoiTao = false, data = null
                    var responseEmpty = new ToaNhaResponse
                    {
                        DaKhoiTao = false,
                        Data = null
                    };
                    return Ok(new { success = true, message = "Chưa khởi tạo thông tin tòa nhà", data = responseEmpty });
                }

                // Đã có dữ liệu: map sang DTO
                var dto = new ToaNhaDTO
                {
                    Id = toaNha.Id,
                    MaToaNha = toaNha.MaToaNha,
                    TenToaNha = toaNha.TenToaNha,
                    DiaChi = toaNha.DiaChi,
                    Phuong = toaNha.Phuong,
                    Quan = toaNha.Quan,
                    TinhThanh = toaNha.TinhThanh,
                    TongSoTang = toaNha.TongSoTang,
                    SoTangHam = toaNha.SoTangHam,
                    SoHotline = toaNha.SoHotline,
                    AnhDaiDien = FileUrlHelper.NormalizeUploadUrl(Request, toaNha.AnhDaiDien),
                    MoTa = toaNha.MoTa,
                    TrangThaiHoatDong = toaNha.TrangThaiHoatDong,
                    NgayTao = toaNha.NgayTao,
                    NgayCapNhat = toaNha.NgayCapNhat
                };

                var response = new ToaNhaResponse
                {
                    DaKhoiTao = true,
                    Data = dto
                };

                return Ok(new { success = true, message = "Lấy thông tin tòa nhà thành công", data = response });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy thông tin tòa nhà");
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống khi lấy dữ liệu" });
            }
        }

        // 2. POST /api/toanha/khoi-tao
        // Chỉ cho phép Admin, kiểm tra bảng chưa có dòng nào
        [HttpPost("khoi-tao")]
        [Authorize(Roles = "Admin")] // Chỉ Admin mới được khởi tạo
        public async Task<IActionResult> KhoiTaoToaNha([FromBody] ToaNhaKhoiTaoRequestDTO request)
        {
            try
            {
                // KIỂM TRA QUAN TRỌNG: Chỉ cho phép 1 dòng duy nhất trong toàn bộ vòng đời hệ thống
                // Nếu bảng ToaNha đã có bất kỳ dòng nào -> trả lỗi 400, không cho khởi tạo lại
                var daCoDuLieu = await _context.ToaNhas.AnyAsync();
                if (daCoDuLieu)
                {
                    return BadRequest(new { success = false, message = "Hệ thống đã được khởi tạo thông tin tòa nhà, không thể khởi tạo lại. Vui lòng dùng chức năng Sửa." });
                }

                // Validate TongSoTang, SoTangHam không âm (DataAnnotations đã xử lý Range, nhưng kiểm tra thêm để chắc chắn)
                if (request.TongSoTang.HasValue && request.TongSoTang.Value < 0)
                {
                    return BadRequest(new { success = false, message = "Tổng số tầng phải là số nguyên không âm" });
                }
                if (request.SoTangHam.HasValue && request.SoTangHam.Value < 0)
                {
                    return BadRequest(new { success = false, message = "Số tầng hầm phải là số nguyên không âm" });
                }

                // Tạo mới dòng dữ liệu tòa nhà
                var toaNha = new ToaNha
                {
                    MaToaNha = request.MaToaNha,
                    TenToaNha = request.TenToaNha,
                    DiaChi = request.DiaChi,
                    Phuong = request.Phuong,
                    Quan = request.Quan,
                    TinhThanh = request.TinhThanh,
                    TongSoTang = request.TongSoTang,
                    SoTangHam = request.SoTangHam,
                    SoHotline = request.SoHotline,
                    AnhDaiDien = request.AnhDaiDien,
                    MoTa = request.MoTa,
                    TrangThaiHoatDong = true, // Mặc định true khi khởi tạo
                    NgayTao = VnTime.Now
                };

                _context.ToaNhas.Add(toaNha);
                await _context.SaveChangesAsync();

                // Map sang DTO trả về
                var dto = new ToaNhaDTO
                {
                    Id = toaNha.Id,
                    MaToaNha = toaNha.MaToaNha,
                    TenToaNha = toaNha.TenToaNha,
                    DiaChi = toaNha.DiaChi,
                    Phuong = toaNha.Phuong,
                    Quan = toaNha.Quan,
                    TinhThanh = toaNha.TinhThanh,
                    TongSoTang = toaNha.TongSoTang,
                    SoTangHam = toaNha.SoTangHam,
                    SoHotline = toaNha.SoHotline,
                    AnhDaiDien = FileUrlHelper.NormalizeUploadUrl(Request, toaNha.AnhDaiDien),
                    MoTa = toaNha.MoTa,
                    TrangThaiHoatDong = toaNha.TrangThaiHoatDong,
                    NgayTao = toaNha.NgayTao,
                    NgayCapNhat = toaNha.NgayCapNhat
                };

                return Ok(new { success = true, message = "Khởi tạo thông tin tòa nhà thành công", data = dto });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi khởi tạo thông tin tòa nhà");
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống khi khởi tạo" });
            }
        }

        // 3. PUT /api/toanha/{id}
        // Chỉ cho phép Admin, cập nhật thông tin tòa nhà đã tồn tại
        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")] // Chỉ Admin mới được sửa
        public async Task<IActionResult> CapNhatToaNha(int id, [FromBody] ToaNhaCapNhatRequestDTO request)
        {
            try
            {
                // Kiểm tra tòa nhà có tồn tại không
                var toaNha = await _context.ToaNhas.FirstOrDefaultAsync(t => t.Id == id);
                if (toaNha == null)
                {
                    return NotFound(new { success = false, message = "Không tìm thấy tòa nhà" });
                }

                // Validate TongSoTang, SoTangHam không âm
                if (request.TongSoTang.HasValue && request.TongSoTang.Value < 0)
                {
                    return BadRequest(new { success = false, message = "Tổng số tầng phải là số nguyên không âm" });
                }
                if (request.SoTangHam.HasValue && request.SoTangHam.Value < 0)
                {
                    return BadRequest(new { success = false, message = "Số tầng hầm phải là số nguyên không âm" });
                }

                // Cập nhật các trường
                toaNha.MaToaNha = request.MaToaNha;
                toaNha.TenToaNha = request.TenToaNha;
                toaNha.DiaChi = request.DiaChi;
                toaNha.Phuong = request.Phuong;
                toaNha.Quan = request.Quan;
                toaNha.TinhThanh = request.TinhThanh;
                toaNha.TongSoTang = request.TongSoTang;
                toaNha.SoTangHam = request.SoTangHam;
                toaNha.SoHotline = request.SoHotline;
                toaNha.AnhDaiDien = request.AnhDaiDien;
                toaNha.MoTa = request.MoTa;
                toaNha.TrangThaiHoatDong = request.TrangThaiHoatDong;
                toaNha.NgayCapNhat = VnTime.Now;

                await _context.SaveChangesAsync();

                // Map sang DTO trả về
                var dto = new ToaNhaDTO
                {
                    Id = toaNha.Id,
                    MaToaNha = toaNha.MaToaNha,
                    TenToaNha = toaNha.TenToaNha,
                    DiaChi = toaNha.DiaChi,
                    Phuong = toaNha.Phuong,
                    Quan = toaNha.Quan,
                    TinhThanh = toaNha.TinhThanh,
                    TongSoTang = toaNha.TongSoTang,
                    SoTangHam = toaNha.SoTangHam,
                    SoHotline = toaNha.SoHotline,
                    AnhDaiDien = FileUrlHelper.NormalizeUploadUrl(Request, toaNha.AnhDaiDien),
                    MoTa = toaNha.MoTa,
                    TrangThaiHoatDong = toaNha.TrangThaiHoatDong,
                    NgayTao = toaNha.NgayTao,
                    NgayCapNhat = toaNha.NgayCapNhat
                };

                return Ok(new { success = true, message = "Cập nhật thông tin tòa nhà thành công", data = dto });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi cập nhật thông tin tòa nhà {Id}", id);
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống khi cập nhật" });
            }
        }
    }
}