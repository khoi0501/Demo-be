using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using WebApplication1.DTOs.CanHoCuDan;
using WebApplication1.Extensions;
using WebApplication1.Models;
using WebApplication1.Services;

namespace WebApplication1.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Admin")]
    public class CanHoCuDanController : ControllerBase
    {
        private readonly QuanLyChungCuContext _context;
        private readonly ILogger<CanHoCuDanController> _logger;

        public CanHoCuDanController(QuanLyChungCuContext context, ILogger<CanHoCuDanController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // 1. GET /api/canhocudan?idCanHo={id}
        // Danh sách cư dân ĐANG HOẠT ĐỘNG của 1 căn hộ
        [HttpGet]
        public async Task<IActionResult> GetDanhSachCuDanDangHoatDong([FromQuery] int idCanHo)
        {
            try
            {
                if (idCanHo <= 0)
                {
                    return BadRequest(new { success = false, message = "IdCanHo không hợp lệ" });
                }

                var canHo = await _context.CanHos.FirstOrDefaultAsync(c => c.Id == idCanHo);
                if (canHo == null)
                {
                    return NotFound(new { success = false, message = "Không tìm thấy căn hộ" });
                }

                var danhSachCuDan = await _context.CanHoCuDans
                    .Where(c => c.IdCanHo == idCanHo && c.TrangThaiHoatDong)
                    .Include(c => c.IdNguoiDungNavigation)
                    .OrderBy(c => c.IdNguoiDungNavigation.HoVaTen)
                    .ThenByDescending(c => c.LaNguoiDaiDien)
                    .Select(c => new CanHoCuDanDTO
                    {
                        Id = c.Id,
                        IdCanHo = c.IdCanHo,
                        MaCanHo = canHo.MaCanHo,
                        IdNguoiDung = c.IdNguoiDung,
                        HoVaTen = c.IdNguoiDungNavigation.HoVaTen,
                        SoDienThoai = c.IdNguoiDungNavigation.SoDienThoai,
                        AnhDaiDien = c.IdNguoiDungNavigation.AnhDaiDien,
                        GioiTinh = c.IdNguoiDungNavigation.GioiTinh,
                        NgaySinh = c.IdNguoiDungNavigation.NgaySinh,
                        LoaiQuanHe = c.LoaiQuanHe,
                        TenLoaiQuanHe = c.LoaiQuanHe == 0 ? "Chủ hộ" : (c.LoaiQuanHe == 1 ? "Người thuê" : "Thành viên"),
                        LaNguoiDaiDien = c.LaNguoiDaiDien,
                        NgayChuyenDen = c.NgayChuyenDen,
                        NgayChuyenDi = c.NgayChuyenDi,
                        TrangThaiHoatDong = c.TrangThaiHoatDong
                    })
                    .ToListAsync();

                foreach (var c in danhSachCuDan)
                    c.AnhDaiDien = FileUrlHelper.NormalizeUploadUrl(Request, c.AnhDaiDien);

                return Ok(new { success = true, message = "Lấy danh sách cư dân thành công", data = danhSachCuDan });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách cư dân đang hoạt động của căn hộ {IdCanHo}", idCanHo);
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        // 2. GET /api/canhocudan/lich-su?idCanHo={id}
        [HttpGet("lich-su")]
        public async Task<IActionResult> GetLichSuCuDan([FromQuery] int idCanHo)
        {
            try
            {
                if (idCanHo <= 0)
                {
                    return BadRequest(new { success = false, message = "IdCanHo không hợp lệ" });
                }

                var canHo = await _context.CanHos.FirstOrDefaultAsync(c => c.Id == idCanHo);
                if (canHo == null)
                {
                    return NotFound(new { success = false, message = "Không tìm thấy căn hộ" });
                }

                var lichSu = await _context.CanHoCuDans
                    .Where(c => c.IdCanHo == idCanHo)
                    .Include(c => c.IdNguoiDungNavigation)
                    .OrderByDescending(c => c.NgayChuyenDen)
                    .Select(c => new CanHoCuDanDTO
                    {
                        Id = c.Id,
                        IdCanHo = c.IdCanHo,
                        MaCanHo = canHo.MaCanHo,
                        IdNguoiDung = c.IdNguoiDung,
                        HoVaTen = c.IdNguoiDungNavigation.HoVaTen,
                        SoDienThoai = c.IdNguoiDungNavigation.SoDienThoai,
                        AnhDaiDien = c.IdNguoiDungNavigation.AnhDaiDien,
                        GioiTinh = c.IdNguoiDungNavigation.GioiTinh,
                        NgaySinh = c.IdNguoiDungNavigation.NgaySinh,
                        LoaiQuanHe = c.LoaiQuanHe,
                        TenLoaiQuanHe = c.LoaiQuanHe == 0 ? "Chủ hộ" : (c.LoaiQuanHe == 1 ? "Người thuê" : "Thành viên"),
                        LaNguoiDaiDien = c.LaNguoiDaiDien,
                        NgayChuyenDen = c.NgayChuyenDen,
                        NgayChuyenDi = c.NgayChuyenDi,
                        TrangThaiHoatDong = c.TrangThaiHoatDong
                    })
                    .ToListAsync();

                foreach (var c in lichSu)
                    c.AnhDaiDien = FileUrlHelper.NormalizeUploadUrl(Request, c.AnhDaiDien);

                return Ok(new { success = true, message = "Lấy lịch sử cư dân thành công", data = lichSu });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy lịch sử cư dân của căn hộ {IdCanHo}", idCanHo);
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        // 3. GET /api/canhocudan/nguoi-dung-kha-dung?idCanHo={id}
        // Danh sách người dùng CHƯA active ở CHÍNH căn hộ này và KHÔNG phải admin
        [HttpGet("nguoi-dung-kha-dung")]
        public async Task<IActionResult> GetNguoiDungKhaDung([FromQuery] int idCanHo)
        {
            try
            {
                if (idCanHo <= 0)
                {
                    return BadRequest(new { success = false, message = "IdCanHo không hợp lệ" });
                }

                var idNguoiDungDangO = await _context.CanHoCuDans
                    .Where(c => c.IdCanHo == idCanHo && c.TrangThaiHoatDong)
                    .Select(c => c.IdNguoiDung)
                    .ToListAsync();

                // [MỚI] Loại những người có tài khoản IsAdmin = true
                var nguoiDungKhaDung = (await _context.NguoiDungs
                    .Where(n => !idNguoiDungDangO.Contains(n.Id)
                                && n.TrangThai != "Đã chuyển đi"
                                && !_context.TaiKhoans.Any(t => t.IdNguoiDung == n.Id && t.IsAdmin == true))
                    .OrderBy(n => n.HoVaTen)
                    .Select(n => new
                    {
                        n.Id,
                        n.HoVaTen,
                        n.SoDienThoai,
                        n.AnhDaiDien
                    })
                    .ToListAsync())
                    .Select(n => new
                    {
                        n.Id,
                        n.HoVaTen,
                        n.SoDienThoai,
                        AnhDaiDien = FileUrlHelper.NormalizeUploadUrl(Request, n.AnhDaiDien)
                    })
                    .ToList();

                return Ok(new { success = true, message = "Lấy danh sách người dùng khả dụng thành công", data = nguoiDungKhaDung });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy người dùng khả dụng cho căn hộ {IdCanHo}", idCanHo);
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        // 4. POST /api/canhocudan
        // Thêm cư dân mới vào căn hộ
        [HttpPost]
        public async Task<IActionResult> ThemCuDan([FromBody] CanHoCuDanCreateDTO request)
        {
            try
            {
                var nguoiDung = await _context.NguoiDungs.FirstOrDefaultAsync(n => n.Id == request.IdNguoiDung);
                if (nguoiDung == null)
                {
                    return NotFound(new { success = false, message = "Không tìm thấy người dùng" });
                }

                var idAdminThem = await User.LayIdNguoiDungAsync(_context);
                await using var transaction = await ScopedDbTransaction.BeginAsync(_context);

                try
                {
                    var ganRes = await _context.GanCuDanVaoCanHoAsync(
                        request.IdCanHo,
                        nguoiDung,
                        request.LoaiQuanHe,
                        request.LaNguoiDaiDien,
                        request.NgayChuyenDen,
                        idAdminThem);

                    if (!ganRes.Success)
                    {
                        await transaction.RollbackAsync();
                        return StatusCode(ganRes.StatusCode, new { success = false, message = ganRes.ErrorMessage });
                    }

                    await transaction.CommitAsync();

                    var dongMoi = ganRes.Record!;
                    var canHo = ganRes.CanHo!;

                    var dto = new CanHoCuDanResponseDTO
                    {
                        Id = dongMoi.Id,
                        IdCanHo = dongMoi.IdCanHo,
                        MaCanHo = canHo.MaCanHo,
                        IdNguoiDung = dongMoi.IdNguoiDung,
                        HoVaTen = nguoiDung.HoVaTen,
                        SoDienThoai = nguoiDung.SoDienThoai,
                        AnhDaiDien = nguoiDung.AnhDaiDien,
                        GioiTinh = nguoiDung.GioiTinh,
                        NgaySinh = nguoiDung.NgaySinh,
                        LoaiQuanHe = dongMoi.LoaiQuanHe,
                        TenLoaiQuanHe = dongMoi.LoaiQuanHe == 0 ? "Chủ hộ" : (dongMoi.LoaiQuanHe == 1 ? "Người thuê" : "Thành viên"),
                        LaNguoiDaiDien = dongMoi.LaNguoiDaiDien,
                        NgayChuyenDen = dongMoi.NgayChuyenDen,
                        NgayChuyenDi = dongMoi.NgayChuyenDi,
                        TrangThaiHoatDong = dongMoi.TrangThaiHoatDong
                    };

                    return Ok(new { success = true, message = "Thêm cư dân thành công", data = dto });
                }
                catch (Exception)
                {
                    await transaction.RollbackAsync();
                    throw;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi thêm cư dân vào căn hộ {IdCanHo}", request.IdCanHo);
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống khi thêm" });
            }
        }

        // 5. PUT /api/canhocudan/{id}
        [HttpPut("{id}")]
        public async Task<IActionResult> CapNhatCuDan(int id, [FromBody] CanHoCuDanUpdateDTO request)
        {
            try
            {
                var dongCuDan = await _context.CanHoCuDans
                    .FirstOrDefaultAsync(c => c.Id == id && c.TrangThaiHoatDong);

                if (dongCuDan == null)
                {
                    return NotFound(new { success = false, message = "Không tìm thấy cư dân đang hoạt động với Id này" });
                }

                // Kiểm tra nếu đổi sang Chủ hộ (0) mà căn hộ đã có chủ hộ khác đang hoạt động
                if (request.LoaiQuanHe == 0 && dongCuDan.LoaiQuanHe != 0)
                {
                    var daCoChuHoKhac = await _context.CanHoCuDans
                        .AnyAsync(c => c.IdCanHo == dongCuDan.IdCanHo && c.Id != id && c.TrangThaiHoatDong && c.LoaiQuanHe == 0);
                    if (daCoChuHoKhac)
                    {
                        return BadRequest(new { success = false, message = "Căn hộ này đã có chủ hộ đang sinh sống. Vui lòng chuyển vai trò chủ hộ hiện tại trước khi chỉ định chủ hộ mới." });
                    }
                }

                if (request.LaNguoiDaiDien && !dongCuDan.LaNguoiDaiDien)
                {
                    await using var transaction = await ScopedDbTransaction.BeginAsync(_context);

                    try
                    {
                        var cacDongKhac = await _context.CanHoCuDans
                            .Where(c => c.IdCanHo == dongCuDan.IdCanHo && c.Id != id && c.TrangThaiHoatDong && c.LaNguoiDaiDien)
                            .ToListAsync();

                        foreach (var dong in cacDongKhac)
                        {
                            dong.LaNguoiDaiDien = false;
                        }

                        dongCuDan.LoaiQuanHe = request.LoaiQuanHe;
                        dongCuDan.LaNguoiDaiDien = request.LaNguoiDaiDien;

                        await _context.SaveChangesAsync();
                        await _context.DongBoTrangThaiCanHoAsync(dongCuDan.IdCanHo);
                        await transaction.CommitAsync();
                    }
                    catch
                    {
                        await transaction.RollbackAsync();
                        throw;
                    }
                }
                else
                {
                    dongCuDan.LoaiQuanHe = request.LoaiQuanHe;
                    dongCuDan.LaNguoiDaiDien = request.LaNguoiDaiDien;
                    await _context.SaveChangesAsync();
                    await _context.DongBoTrangThaiCanHoAsync(dongCuDan.IdCanHo);
                }

                var canHo = await _context.CanHos.FirstOrDefaultAsync(c => c.Id == dongCuDan.IdCanHo);
                var nguoiDung = await _context.NguoiDungs.FirstOrDefaultAsync(n => n.Id == dongCuDan.IdNguoiDung);

                // Ghi log NhatKyHeThong
                var idAdminCapNhat = await User.LayIdNguoiDungAsync(_context);
                if (idAdminCapNhat.HasValue)
                {
                    var tenVaiTro = dongCuDan.LoaiQuanHe == 0 ? "Chủ hộ" : (dongCuDan.LoaiQuanHe == 1 ? "Người thuê" : "Thành viên");
                    _context.NhatKyHeThongs.Add(new NhatKyHeThong
                    {
                        IdNguoiDung = idAdminCapNhat.Value,
                        HanhDong = "Sửa",
                        TenDoiTuong = "CanHoCuDan",
                        IdDoiTuong = dongCuDan.Id,
                        MoTa = $"Cập nhật cư dân '{nguoiDung?.HoVaTen}' tại căn hộ '{canHo?.MaCanHo}' (vai trò: {tenVaiTro})",
                        NgayTao = VnTime.Now
                    });
                    await _context.SaveChangesAsync();
                }

                var dto = new CanHoCuDanResponseDTO
                {
                    Id = dongCuDan.Id,
                    IdCanHo = dongCuDan.IdCanHo,
                    MaCanHo = canHo?.MaCanHo ?? "",
                    IdNguoiDung = dongCuDan.IdNguoiDung,
                    HoVaTen = nguoiDung?.HoVaTen ?? "",
                    SoDienThoai = nguoiDung?.SoDienThoai,
                    AnhDaiDien = nguoiDung?.AnhDaiDien,
                    GioiTinh = nguoiDung?.GioiTinh,
                    NgaySinh = nguoiDung?.NgaySinh,
                    LoaiQuanHe = dongCuDan.LoaiQuanHe,
                    TenLoaiQuanHe = dongCuDan.LoaiQuanHe == 0 ? "Chủ hộ" : (dongCuDan.LoaiQuanHe == 1 ? "Người thuê" : "Thành viên"),
                    LaNguoiDaiDien = dongCuDan.LaNguoiDaiDien,
                    NgayChuyenDen = dongCuDan.NgayChuyenDen,
                    NgayChuyenDi = dongCuDan.NgayChuyenDi,
                    TrangThaiHoatDong = dongCuDan.TrangThaiHoatDong
                };

                return Ok(new { success = true, message = "Cập nhật cư dân thành công", data = dto });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi cập nhật cư dân {Id}", id);
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống khi cập nhật" });
            }
        }

        // 6. POST /api/canhocudan/{id}/chuyen-di
        [HttpPost("{id}/chuyen-di")]
        public async Task<IActionResult> ChuyenDi(int id)
        {
            try
            {
                var dongCuDan = await _context.CanHoCuDans
                    .FirstOrDefaultAsync(c => c.Id == id && c.TrangThaiHoatDong);

                if (dongCuDan == null)
                {
                    return NotFound(new { success = false, message = "Không tìm thấy cư dân đang hoạt động với Id này" });
                }

                dongCuDan.NgayChuyenDi = DateOnly.FromDateTime(VnTime.Now);
                dongCuDan.TrangThaiHoatDong = false;

                // Nếu cư dân không còn ở bất kỳ căn hộ nào khác, chuyển trạng thái thành "Đã chuyển đi"
                var conOcanHoKhac = await _context.CanHoCuDans
                    .AnyAsync(c => c.IdNguoiDung == dongCuDan.IdNguoiDung && c.Id != id && c.TrangThaiHoatDong);
                if (!conOcanHoKhac)
                {
                    var nguoiDungChuyenDi = await _context.NguoiDungs.FirstOrDefaultAsync(n => n.Id == dongCuDan.IdNguoiDung);
                    if (nguoiDungChuyenDi != null && nguoiDungChuyenDi.TrangThai == "Đang cư trú")
                    {
                        nguoiDungChuyenDi.TrangThai = "Đã chuyển đi";
                        nguoiDungChuyenDi.NgayCapNhat = VnTime.Now;
                    }
                }

                // Ghi log NhatKyHeThong
                var idAdminChuyenDi = await User.LayIdNguoiDungAsync(_context);
                if (idAdminChuyenDi.HasValue)
                {
                    var canHoCd = await _context.CanHos.FirstOrDefaultAsync(c => c.Id == dongCuDan.IdCanHo);
                    var nguoiDungCd = await _context.NguoiDungs.FirstOrDefaultAsync(n => n.Id == dongCuDan.IdNguoiDung);
                    _context.NhatKyHeThongs.Add(new NhatKyHeThong
                    {
                        IdNguoiDung = idAdminChuyenDi.Value,
                        HanhDong = "Cập nhật",
                        TenDoiTuong = "CanHoCuDan",
                        IdDoiTuong = id,
                        MoTa = $"Ghi nhận cư dân '{nguoiDungCd?.HoVaTen}' đã chuyển đi khỏi căn hộ '{canHoCd?.MaCanHo}'",
                        NgayTao = VnTime.Now
                    });
                }

                await _context.SaveChangesAsync();
                await _context.DongBoTrangThaiCanHoAsync(dongCuDan.IdCanHo);

                return Ok(new { success = true, message = "Đã cập nhật chuyển đi thành công" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi chuyển đi cư dân {Id}", id);
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        // 7. DELETE /api/canhocudan/{id}
        // Xóa cứng (chỉ dùng khi thêm nhầm)
        [HttpDelete("{id}")]
        public async Task<IActionResult> XoaCuDan(int id)
        {
            try
            {
                var dongCuDan = await _context.CanHoCuDans
                    .FirstOrDefaultAsync(c => c.Id == id);

                if (dongCuDan == null)
                {
                    return NotFound(new { success = false, message = "Không tìm thấy liên kết cư dân - căn hộ" });
                }

                var canHo = await _context.CanHos.FirstOrDefaultAsync(c => c.Id == dongCuDan.IdCanHo);
                var nguoiDung = await _context.NguoiDungs.FirstOrDefaultAsync(n => n.Id == dongCuDan.IdNguoiDung);
                var maCanHo = canHo?.MaCanHo ?? "";
                var hoVaTen = nguoiDung?.HoVaTen ?? "";

                _context.CanHoCuDans.Remove(dongCuDan);

                // Nếu cư dân bị xóa đang hoạt động, cập nhật trạng thái người dùng nếu không còn ở căn hộ nào khác
                if (dongCuDan.TrangThaiHoatDong)
                {
                    var conOcanHoKhac = await _context.CanHoCuDans
                        .AnyAsync(c => c.IdNguoiDung == dongCuDan.IdNguoiDung && c.Id != id && c.TrangThaiHoatDong);
                    if (!conOcanHoKhac && nguoiDung != null && nguoiDung.TrangThai == "Đang cư trú")
                    {
                        nguoiDung.TrangThai = "Đã chuyển đi";
                        nguoiDung.NgayCapNhat = VnTime.Now;
                    }
                }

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
                            TenDoiTuong = "CanHoCuDan",
                            IdDoiTuong = id,
                            MoTa = $"Xóa liên kết cư dân '{hoVaTen}' khỏi căn hộ '{maCanHo}' (xóa nhầm, xóa cứng)",
                            NgayTao = VnTime.Now
                        };
                        _context.NhatKyHeThongs.Add(nhatKy);
                    }
                }

                await _context.SaveChangesAsync();
                await _context.DongBoTrangThaiCanHoAsync(dongCuDan.IdCanHo);

                return Ok(new { success = true, message = "Xóa liên kết cư dân - căn hộ thành công" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xóa liên kết cư dân - căn hộ {Id}", id);
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống khi xóa" });
            }
        }
    }
}