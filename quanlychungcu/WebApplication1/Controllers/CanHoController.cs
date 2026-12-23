using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using WebApplication1.DTOs.CanHo;
using WebApplication1.Extensions;
using WebApplication1.Models;
using WebApplication1.Services;

namespace WebApplication1.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Admin")]
    public class CanHoController : ControllerBase
    {
        private readonly QuanLyChungCuContext _context;
        private readonly ILogger<CanHoController> _logger;

        public CanHoController(QuanLyChungCuContext context, ILogger<CanHoController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // Helper: Lấy IdToaNha đầu tiên (hệ thống chỉ có 1 tòa nhà duy nhất)
        private async Task<int?> GetFirstToaNhaIdAsync()
        {
            return await _context.ToaNhas
                .OrderBy(t => t.Id)
                .Select(t => t.Id)
                .FirstOrDefaultAsync();
        }

        // 1. GET /api/canho
        // Danh sách căn hộ có phân trang, tìm kiếm, lọc
        [HttpGet]
        public async Task<IActionResult> GetDanhSach(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string? keyword = null,
            [FromQuery] byte? trangThai = null)
        {
            try
            {
                var query = _context.CanHos
                    .AsQueryable();

                // Tìm kiếm theo mã căn hộ
                if (!string.IsNullOrEmpty(keyword))
                {
                    query = query.Where(c => c.MaCanHo.Contains(keyword));
                }

                // Lọc theo trạng thái (0-3)
                if (trangThai.HasValue)
                {
                    query = query.Where(c => c.TrangThai == trangThai.Value);
                }

                // Sắp xếp mặc định theo MaCanHo tăng dần
                query = query.OrderBy(c => c.MaCanHo);

                // Tính tổng số bản ghi
                int totalRecords = await query.CountAsync();

                // Phân trang và lấy dữ liệu
                var listCanHo = await query
                    .Skip((pageNumber - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                // Map sang DTO - tính số cư dân đang ở
                var items = new List<CanHoDTO>();
                foreach (var canHo in listCanHo)
                {
                    var soCuDanDangO = await _context.CanHoCuDans
                        .CountAsync(c => c.IdCanHo == canHo.Id && c.TrangThaiHoatDong);
                    var daCoChuHo = await _context.CanHoCuDans
                        .AnyAsync(c => c.IdCanHo == canHo.Id && c.TrangThaiHoatDong && c.LoaiQuanHe == 0);

                    items.Add(new CanHoDTO
                    {
                        Id = canHo.Id,
                        IdToaNha = canHo.IdToaNha,
                        MaCanHo = canHo.MaCanHo,
                        SoTang = canHo.SoTang,
                        DienTich = canHo.DienTich,
                        PhongNgu = canHo.PhongNgu,
                        NhaVeSinh = canHo.NhaVeSinh,
                        TrangThai = canHo.TrangThai,
                        GhiChu = canHo.GhiChu,
                        NgayBanGiao = canHo.NgayBanGiao,
                        NgayTao = canHo.NgayTao,
                        NgayCapNhat = canHo.NgayCapNhat,
                        SoCuDanDangO = soCuDanDangO,
                        DaCoChuHo = daCoChuHo
                    });
                }

                var responseData = new CanHoDanhSachResponse
                {
                    TotalRecords = totalRecords,
                    Items = items
                };

                return Ok(new { success = true, message = "Lấy danh sách căn hộ thành công", data = responseData });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách căn hộ");
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống khi lấy dữ liệu" });
            }
        }

        // 2. GET /api/canho/{id}
        // Chi tiết căn hộ kèm danh sách cư dân đang ở
        [HttpGet("{id}")]
        public async Task<IActionResult> GetChiTiet(int id)
        {
            try
            {
                var canHo = await _context.CanHos
                    .FirstOrDefaultAsync(c => c.Id == id);

                if (canHo == null)
                {
                    return NotFound(new { success = false, message = "Không tìm thấy căn hộ" });
                }

                // Lấy danh sách cư dân đang ở (TrangThaiHoatDong = true)
                var danhSachCuDan = await _context.CanHoCuDans
                    .Where(c => c.IdCanHo == id && c.TrangThaiHoatDong)
                    .Include(c => c.IdNguoiDungNavigation)
                    .Select(c => new CuDanDTO
                    {
                        IdNguoiDung = c.IdNguoiDung,
                        HoVaTen = c.IdNguoiDungNavigation.HoVaTen,
                        AnhDaiDien = c.IdNguoiDungNavigation.AnhDaiDien,
                        LoaiQuanHe = c.LoaiQuanHe,
                        LaNguoiDaiDien = c.LaNguoiDaiDien,
                        NgayChuyenDen = c.NgayChuyenDen
                    })
                    .ToListAsync();

                foreach (var c in danhSachCuDan)
                    c.AnhDaiDien = FileUrlHelper.NormalizeUploadUrl(Request, c.AnhDaiDien);

                // Tính số cư dân đang ở
                var soCuDanDangO = danhSachCuDan.Count;

                var dto = new CanHoChiTietDTO
                {
                    Id = canHo.Id,
                    IdToaNha = canHo.IdToaNha,
                    MaCanHo = canHo.MaCanHo,
                    SoTang = canHo.SoTang,
                    DienTich = canHo.DienTich,
                    PhongNgu = canHo.PhongNgu,
                    NhaVeSinh = canHo.NhaVeSinh,
                    TrangThai = canHo.TrangThai,
                    GhiChu = canHo.GhiChu,
                    NgayBanGiao = canHo.NgayBanGiao,
                    NgayTao = canHo.NgayTao,
                    NgayCapNhat = canHo.NgayCapNhat,
                    SoCuDanDangO = soCuDanDangO,
                    DanhSachCuDan = danhSachCuDan
                };

                return Ok(new { success = true, message = "Lấy chi tiết căn hộ thành công", data = dto });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy chi tiết căn hộ {Id}", id);
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        // 3. POST /api/canho
        // Tạo mới căn hộ
        [HttpPost]
        public async Task<IActionResult> TaoMoi([FromBody] CanHoCreateDTO request)
        {
            try
            {
                // Validate MaCanHo duy nhất
                var maCanHoExists = await _context.CanHos
                    .AnyAsync(c => c.MaCanHo == request.MaCanHo);
                if (maCanHoExists)
                {
                    return BadRequest(new { success = false, message = "Mã căn hộ đã tồn tại" });
                }

                // Validate SoTang
                if (request.SoTang <= 0)
                {
                    return BadRequest(new { success = false, message = "Số tầng phải là số nguyên dương" });
                }

                // Validate DienTich
                if (request.DienTich.HasValue && request.DienTich.Value <= 0)
                {
                    return BadRequest(new { success = false, message = "Diện tích phải lớn hơn 0" });
                }

                // Lấy IdToaNha đầu tiên (hệ thống chỉ có 1 tòa nhà duy nhất)
                var idToaNha = await GetFirstToaNhaIdAsync();
                if (!idToaNha.HasValue)
                {
                    return BadRequest(new { success = false, message = "Chưa có dữ liệu tòa nhà, vui lòng khởi tạo tòa nhà trước" });
                }

                // Tạo mới căn hộ
                var canHo = new CanHo
                {
                    IdToaNha = idToaNha.Value,
                    MaCanHo = request.MaCanHo,
                    SoTang = request.SoTang,
                    DienTich = request.DienTich,
                    PhongNgu = request.PhongNgu,
                    NhaVeSinh = request.NhaVeSinh,
                    TrangThai = 0, // Mặc định 0 = Trống
                    GhiChu = request.GhiChu,
                    NgayBanGiao = request.NgayBanGiao,
                    NgayTao = VnTime.Now
                };

                _context.CanHos.Add(canHo);
                await _context.SaveChangesAsync();

                // Map sang DTO trả về
                var dto = new CanHoDTO
                {
                    Id = canHo.Id,
                    IdToaNha = canHo.IdToaNha,
                    MaCanHo = canHo.MaCanHo,
                    SoTang = canHo.SoTang,
                    DienTich = canHo.DienTich,
                    PhongNgu = canHo.PhongNgu,
                    NhaVeSinh = canHo.NhaVeSinh,
                    TrangThai = canHo.TrangThai,
                    GhiChu = canHo.GhiChu,
                    NgayBanGiao = canHo.NgayBanGiao,
                    NgayTao = canHo.NgayTao,
                    NgayCapNhat = canHo.NgayCapNhat,
                    SoCuDanDangO = 0
                };

                return Ok(new { success = true, message = "Tạo mới căn hộ thành công", data = dto });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tạo mới căn hộ");
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống khi tạo mới" });
            }
        }

        // 4. PUT /api/canho/{id}
        // Cập nhật căn hộ
        [HttpPut("{id}")]
        public async Task<IActionResult> CapNhat(int id, [FromBody] CanHoUpdateDTO request)
        {
            try
            {
                // Kiểm tra căn hộ có tồn tại
                var canHo = await _context.CanHos.FirstOrDefaultAsync(c => c.Id == id);
                if (canHo == null)
                {
                    return NotFound(new { success = false, message = "Không tìm thấy căn hộ" });
                }

                // Validate MaCanHo duy nhất (trừ chính nó)
                if (!string.Equals(canHo.MaCanHo, request.MaCanHo, StringComparison.OrdinalIgnoreCase))
                {
                    var maCanHoExists = await _context.CanHos
                        .AnyAsync(c => c.MaCanHo == request.MaCanHo && c.Id != id);
                    if (maCanHoExists)
                    {
                        return BadRequest(new { success = false, message = "Mã căn hộ đã tồn tại" });
                    }
                }

                // Validate SoTang
                if (request.SoTang <= 0)
                {
                    return BadRequest(new { success = false, message = "Số tầng phải là số nguyên dương" });
                }

                // Validate DienTich
                if (request.DienTich.HasValue && request.DienTich.Value <= 0)
                {
                    return BadRequest(new { success = false, message = "Diện tích phải lớn hơn 0" });
                }

                // Validate TrangThai
                if (request.TrangThai > 3)
                {
                    return BadRequest(new { success = false, message = "Trạng thái không hợp lệ (0-3)" });
                }

                // Cập nhật các trường
                canHo.MaCanHo = request.MaCanHo;
                canHo.SoTang = request.SoTang;
                canHo.DienTich = request.DienTich;
                canHo.PhongNgu = request.PhongNgu;
                canHo.NhaVeSinh = request.NhaVeSinh;
                canHo.TrangThai = request.TrangThai;
                canHo.GhiChu = request.GhiChu;
                canHo.NgayBanGiao = request.NgayBanGiao;
                canHo.NgayCapNhat = VnTime.Now;

                await _context.SaveChangesAsync();

                // Map sang DTO trả về
                var dto = new CanHoDTO
                {
                    Id = canHo.Id,
                    IdToaNha = canHo.IdToaNha,
                    MaCanHo = canHo.MaCanHo,
                    SoTang = canHo.SoTang,
                    DienTich = canHo.DienTich,
                    PhongNgu = canHo.PhongNgu,
                    NhaVeSinh = canHo.NhaVeSinh,
                    TrangThai = canHo.TrangThai,
                    GhiChu = canHo.GhiChu,
                    NgayBanGiao = canHo.NgayBanGiao,
                    NgayTao = canHo.NgayTao,
                    NgayCapNhat = canHo.NgayCapNhat,
                    SoCuDanDangO = await _context.CanHoCuDans.CountAsync(c => c.IdCanHo == canHo.Id && c.TrangThaiHoatDong)
                };

                return Ok(new { success = true, message = "Cập nhật căn hộ thành công", data = dto });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi cập nhật căn hộ {Id}", id);
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống khi cập nhật" });
            }
        }

        // 5. DELETE /api/canho/{id}
        // Xóa căn hộ (chỉ cho phép nếu không có cư dân đang ở)
        [HttpDelete("{id}")]
        public async Task<IActionResult> Xoa(int id)
        {
            try
            {
                // Kiểm tra căn hộ có tồn tại
                var canHo = await _context.CanHos
                    .Include(c => c.CanHoCuDans)
                    .FirstOrDefaultAsync(c => c.Id == id);

                if (canHo == null)
                {
                    return NotFound(new { success = false, message = "Không tìm thấy căn hộ" });
                }

                // 1. Kiểm tra có cư dân đang ở không
                var soCuDanDangO = canHo.CanHoCuDans.Count(c => c.TrangThaiHoatDong);
                if (soCuDanDangO > 0)
                {
                    return BadRequest(new { success = false, message = "Không thể xóa vì căn hộ đang có cư dân sinh sống" });
                }

                // 2. Kiểm tra các dữ liệu ràng buộc tài chính và dịch vụ quan trọng
                var coHoaDon = await _context.HoaDons.AnyAsync(h => h.IdCanHo == id);
                if (coHoaDon)
                {
                    return BadRequest(new { success = false, message = "Không thể xóa căn hộ đã phát sinh hóa đơn tài chính" });
                }

                var coChiSo = await _context.ChiSoDienNuocs.AnyAsync(cs => cs.IdCanHo == id);
                if (coChiSo)
                {
                    return BadRequest(new { success = false, message = "Không thể xóa căn hộ đã có dữ liệu chỉ số điện nước" });
                }

                var coPhuongTien = await _context.PhuongTiens.AnyAsync(pt => pt.IdCanHo == id)
                                || await _context.DonDangKyGuiXes.AnyAsync(dk => dk.IdCanHo == id);
                if (coPhuongTien)
                {
                    return BadRequest(new { success = false, message = "Không thể xóa căn hộ đang có phương tiện đăng ký gửi xe" });
                }

                await using var transaction = await _context.Database.BeginTransactionAsync();

                try
                {
                    // 3. Xử lý các liên kết nullable (tránh lỗi FK NO_ACTION)
                    var khaoSats = await _context.LuotTraLoiKhaoSats.Where(k => k.IdCanHo == id).ToListAsync();
                    foreach (var ks in khaoSats) ks.IdCanHo = null;

                    var phanAnhs = await _context.PhanAnhs.Where(p => p.IdCanHo == id).ToListAsync();
                    foreach (var pa in phanAnhs) pa.IdCanHo = null;

                    // 4. Xóa đối tượng nhận thông báo gắn với căn hộ
                    var thongBaos = await _context.DoiTuongNhanThongBaos.Where(tb => tb.IdCanHo == id).ToListAsync();
                    if (thongBaos.Count > 0)
                    {
                        _context.DoiTuongNhanThongBaos.RemoveRange(thongBaos);
                    }

                    // 5. Xóa lịch sử cư dân của căn hộ (những người đã chuyển đi)
                    if (canHo.CanHoCuDans.Count > 0)
                    {
                        _context.CanHoCuDans.RemoveRange(canHo.CanHoCuDans);
                    }

                    var maCanHo = canHo.MaCanHo;

                    _context.CanHos.Remove(canHo);

                    // Ghi log vào NhatKyHeThong
                    var taiKhoanId = User.GetTaiKhoanId();
                    if (taiKhoanId.HasValue)
                    {
                        var taiKhoanDangNhap = await _context.TaiKhoans.FirstOrDefaultAsync(tk => tk.Id == taiKhoanId.Value);
                        if (taiKhoanDangNhap != null)
                        {
                            var nhatKy = new NhatKyHeThong
                            {
                                IdNguoiDung = taiKhoanDangNhap.IdNguoiDung,
                                HanhDong = "Xóa",
                                TenDoiTuong = "CanHo",
                                IdDoiTuong = id,
                                MoTa = $"Xóa căn hộ: {maCanHo}",
                                NgayTao = VnTime.Now
                            };
                            _context.NhatKyHeThongs.Add(nhatKy);
                        }
                    }

                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();

                    return Ok(new { success = true, message = "Xóa căn hộ thành công" });
                }
                catch (Exception)
                {
                    await transaction.RollbackAsync();
                    throw;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xóa căn hộ {Id}", id);
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống khi xóa" });
            }
        }
    }
}