using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.DTOs.PhanQuyen;
using WebApplication1.Extensions;
using WebApplication1.Models;
using WebApplication1.Services;

namespace WebApplication1.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PhanQuyenController : ControllerBase
    {
        private readonly QuanLyChungCuContext _context;
        private readonly ILogger<PhanQuyenController> _logger;

        public PhanQuyenController(QuanLyChungCuContext context, ILogger<PhanQuyenController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // 1. Lấy danh mục tất cả chức năng và hành động
        [HttpGet("danh-muc")]
        public async Task<IActionResult> LayDanhMucChucNang()
        {
            try
            {
                var chucNangs = await _context.ChucNangs
                    .Include(c => c.HanhDongs)
                    .OrderBy(c => c.Id)
                    .Select(c => new ChucNangDTO
                    {
                        Id = c.Id,
                        MaChucNang = c.MaChucNang,
                        TenChucNang = c.TenChucNang,
                        MoTa = c.MoTa,
                        HanhDongs = c.HanhDongs
                            .OrderBy(h => h.ThuTu)
                            .Select(h => new HanhDongDTO
                            {
                                Id = h.Id,
                                IdChucNang = h.IdChucNang,
                                MaHanhDong = h.MaHanhDong,
                                TenHanhDong = h.TenHanhDong,
                                LoaiHanhDong = h.LoaiHanhDong,
                                ThuTu = h.ThuTu,
                                MoTa = h.MoTa
                            }).ToList()
                    })
                    .ToListAsync();

                return Ok(new
                {
                    success = true,
                    data = chucNangs
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh mục chức năng");
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi khi lấy danh mục chức năng." });
            }
        }

        // 2. Lấy danh sách tài khoản kèm số quyền đã cấp (phục vụ giao diện chọn tài khoản)
        // Chỉ lấy tài khoản Quản trị viên (Admin) và Ban Quản Lý (BQL), loại trừ Cư Dân
        [HttpGet("danh-sach-tai-khoan")]
        public async Task<IActionResult> LayDanhSachTaiKhoan()
        {
            try
            {
                var totalActionsCount = await _context.HanhDongs.CountAsync();
                var adminActionsCount = await _context.HanhDongs
                    .CountAsync(h => h.IdChucNangNavigation.MaChucNang == "TAI_KHOAN");

                var accounts = await _context.TaiKhoans
                    .Include(t => t.IdNguoiDungNavigation)
                    .Include(t => t.IdPhanLoaiNguoiDungNavigation)
                    .Include(t => t.PhanQuyenTaiKhoans)
                    .Where(t => t.IdPhanLoaiNguoiDung != 2)
                    .OrderBy(t => t.IdPhanLoaiNguoiDung)
                    .ThenBy(t => t.Id)
                    .Select(t => new TaiKhoanPhanQuyenItemDTO
                    {
                        Id = t.Id,
                        Email = t.Email,
                        HoVaTen = t.IdNguoiDungNavigation != null ? t.IdNguoiDungNavigation.HoVaTen : null,
                        AnhDaiDien = t.IdNguoiDungNavigation != null ? t.IdNguoiDungNavigation.AnhDaiDien : null,
                        IdPhanLoaiNguoiDung = t.IdPhanLoaiNguoiDung,
                        TenPhanLoai = t.IdPhanLoaiNguoiDungNavigation != null ? t.IdPhanLoaiNguoiDungNavigation.TenPhanLoai : null,
                        IsAdmin = t.IdPhanLoaiNguoiDung != 3 && (t.IdPhanLoaiNguoiDung == 1 || t.IsAdmin),
                        CoToanQuyen = t.IdPhanLoaiNguoiDung == 3,
                        TrangThaiHoatDong = t.TrangThaiHoatDong,
                        SoLuongQuyen = t.IdPhanLoaiNguoiDung == 3
                            ? totalActionsCount
                            : (t.IdPhanLoaiNguoiDung == 1 || t.IsAdmin)
                                ? adminActionsCount
                                : t.PhanQuyenTaiKhoans.Count()
                    })
                    .ToListAsync();

                foreach (var acc in accounts)
                    acc.AnhDaiDien = FileUrlHelper.NormalizeUploadUrl(Request, acc.AnhDaiDien);

                return Ok(new
                {
                    success = true,
                    data = accounts
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách tài khoản phân quyền");
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi khi tải danh sách tài khoản." });
            }
        }

        // 3. Lấy quyền của một tài khoản cụ thể
        [HttpGet("tai-khoan/{id:int}")]
        public async Task<IActionResult> LayQuyenTaiKhoan(int id)
        {
            try
            {
                var user = await _context.TaiKhoans
                    .Include(t => t.IdNguoiDungNavigation)
                    .Include(t => t.IdPhanLoaiNguoiDungNavigation)
                    .FirstOrDefaultAsync(t => t.Id == id);

                if (user == null)
                {
                    return NotFound(new { success = false, message = "Không tìm thấy tài khoản." });
                }

                var (coToanQuyen, laAdminHeThong, actionIds, actionCodes) = await _context.LayQuyenHieuLucAsync(user);

                var response = new PhanQuyenTaiKhoanResponse
                {
                    IdTaiKhoan = user.Id,
                    Email = user.Email,
                    HoVaTen = user.IdNguoiDungNavigation?.HoVaTen,
                    AnhDaiDien = FileUrlHelper.NormalizeUploadUrl(Request, user.IdNguoiDungNavigation?.AnhDaiDien),
                    IsAdmin = laAdminHeThong,
                    CoToanQuyen = coToanQuyen,
                    IdPhanLoaiNguoiDung = user.IdPhanLoaiNguoiDung,
                    TenPhanLoai = user.IdPhanLoaiNguoiDungNavigation?.TenPhanLoai,
                    ActionIds = actionIds,
                    ActionCodes = actionCodes
                };

                return Ok(new
                {
                    success = true,
                    data = response
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy quyền tài khoản {Id}", id);
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi khi lấy quyền tài khoản." });
            }
        }

        // 4. Cập nhật phân quyền cho một tài khoản
        [HttpPut("tai-khoan/{id:int}")]
        public async Task<IActionResult> CapNhatQuyenTaiKhoan(int id, [FromBody] CapNhatPhanQuyenRequest request)
        {
            if (request == null)
            {
                return BadRequest(new { success = false, message = "Dữ liệu yêu cầu không hợp lệ." });
            }

            var user = await _context.TaiKhoans
                .Include(t => t.IdNguoiDungNavigation)
                .Include(t => t.IdPhanLoaiNguoiDungNavigation)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (user == null)
            {
                return NotFound(new { success = false, message = "Không tìm thấy tài khoản cần phân quyền." });
            }

            if (RolePermissionHelper.IsBanQuanLy(user))
            {
                return BadRequest(new { success = false, message = "Tài khoản Ban Quản Lý mặc định nắm toàn quyền hệ thống, không cần gán phân quyền thủ công." });
            }

            if (RolePermissionHelper.IsAdminOnlyAccount(user))
            {
                return BadRequest(new { success = false, message = "Tài khoản Admin mặc định chỉ thực hiện quản lý tài khoản và phân quyền, không cần gán phân quyền thủ công." });
            }

            if (user.IdPhanLoaiNguoiDung == 2)
            {
                return BadRequest(new { success = false, message = "Tài khoản Cư Dân không thuộc phạm vi phân quyền quản trị." });
            }

            using var tran = await _context.Database.BeginTransactionAsync();
            try
            {
                // Lấy danh sách ID hành động hợp lệ từ DB
                var validActionIds = await _context.HanhDongs
                    .Where(h => request.ActionIds.Contains(h.Id))
                    .Select(h => h.Id)
                    .ToListAsync();

                // Xóa toàn bộ quyền cũ của tài khoản
                var oldPermissions = await _context.PhanQuyenTaiKhoans
                    .Where(p => p.IdTaiKhoan == id)
                    .ToListAsync();
                _context.PhanQuyenTaiKhoans.RemoveRange(oldPermissions);

                // Lấy thông tin người thực hiện
                var currentAdminName = User.Identity?.Name ?? "Quản trị viên";

                // Thêm các quyền mới
                var now = VnTime.Now;
                foreach (var actionId in validActionIds)
                {
                    _context.PhanQuyenTaiKhoans.Add(new PhanQuyenTaiKhoan
                    {
                        IdTaiKhoan = id,
                        IdHanhDong = actionId,
                        NgayCap = now,
                        NguoiCap = currentAdminName
                    });
                }

                // Ghi nhật ký hệ thống
                var idAdmin = await User.LayIdNguoiDungAsync(_context);
                if (idAdmin.HasValue)
                {
                    _context.NhatKyHeThongs.Add(new NhatKyHeThong
                    {
                        IdNguoiDung = idAdmin.Value,
                        HanhDong = "Phân quyền",
                        TenDoiTuong = "TaiKhoan",
                        IdDoiTuong = id,
                        MoTa = $"Cập nhật phân quyền cho tài khoản: {user.Email} ({validActionIds.Count} quyền)",
                        NgayTao = VnTime.Now
                    });
                }

                await _context.SaveChangesAsync();
                await tran.CommitAsync();

                return Ok(new
                {
                    success = true,
                    message = $"Đã cập nhật thành công {validActionIds.Count} quyền cho tài khoản {user.Email}."
                });
            }
            catch (Exception ex)
            {
                await tran.RollbackAsync();
                _logger.LogError(ex, "Lỗi khi cập nhật quyền tài khoản {Id}", id);
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi khi lưu thông tin phân quyền." });
            }
        }
    }
}
