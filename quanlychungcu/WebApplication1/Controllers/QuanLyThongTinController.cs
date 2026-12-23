using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using WebApplication1.DTOs.QuanLyThongTin;
using WebApplication1.Extensions;
using WebApplication1.Models;
using WebApplication1.Services;

namespace WebApplication1.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Admin")] // Bắt buộc đăng nhập và phải có role Admin
    public class QuanLyThongTinController : ControllerBase
    {
        private readonly QuanLyChungCuContext _context;
        private readonly ILogger<QuanLyThongTinController> _logger;

        public QuanLyThongTinController(QuanLyChungCuContext context, ILogger<QuanLyThongTinController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // 1. GET /api/quanlythongtin/danh-sach
        [HttpGet("danh-sach")]
        public async Task<IActionResult> GetDanhSach([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 10, [FromQuery] string? keyword = null, [FromQuery] string? trangThai = null)
        {
            try
            {
                var query = _context.NguoiDungs
                    .Include(nd => nd.TaiKhoan)
                    .ThenInclude(tk => tk!.IdPhanLoaiNguoiDungNavigation) // Lấy thêm PhanLoaiNguoiDung nếu có
                    .AsQueryable();

                // Tìm kiếm theo từ khóa (HoVaTen hoặc SoDienThoai)
                if (!string.IsNullOrEmpty(keyword))
                {
                    query = query.Where(nd => nd.HoVaTen.Contains(keyword) || (nd.SoDienThoai != null && nd.SoDienThoai.Contains(keyword)));
                }

                // Lọc theo trạng thái
                if (!string.IsNullOrEmpty(trangThai))
                {
                    query = query.Where(nd => nd.TrangThai == trangThai);
                }

                // Tính tổng số bản ghi
                int totalRecords = await query.CountAsync();

                // Phân trang và lấy dữ liệu
                var listNguoiDung = await query
                    .OrderByDescending(nd => nd.NgayTao) // Sắp xếp mới nhất lên trước
                    .Skip((pageNumber - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                var userIds = listNguoiDung.Select(nd => nd.Id).ToList();
                var canHoMap = (await _context.CanHoCuDans
                    .Where(c => userIds.Contains(c.IdNguoiDung) && c.TrangThaiHoatDong)
                    .OrderByDescending(c => c.LaNguoiDaiDien)
                    .ThenBy(c => c.NgayChuyenDen)
                    .Select(c => new
                    {
                        c.IdNguoiDung,
                        Dto = new CanHoCuTruDTO
                        {
                            IdCanHo = c.IdCanHo,
                            MaCanHo = c.IdCanHoNavigation.MaCanHo,
                            SoTang = c.IdCanHoNavigation.SoTang,
                            LoaiQuanHe = c.LoaiQuanHe,
                            TenLoaiQuanHe = c.LoaiQuanHe == 0 ? "Chủ hộ" : (c.LoaiQuanHe == 1 ? "Người thuê" : "Thành viên"),
                            LaNguoiDaiDien = c.LaNguoiDaiDien,
                            NgayChuyenDen = c.NgayChuyenDen
                        }
                    })
                    .ToListAsync())
                    .GroupBy(x => x.IdNguoiDung)
                    .ToDictionary(g => g.Key, g => g.Select(x => x.Dto).ToList());

                // Map sang DTO
                var items = listNguoiDung.Select(nd => new NguoiDungDTO
                {
                    Id = nd.Id,
                    HoVaTen = nd.HoVaTen,
                    SoDienThoai = nd.SoDienThoai,
                    AnhDaiDien = FileUrlHelper.NormalizeUploadUrl(Request, nd.AnhDaiDien),
                    GioiTinh = nd.GioiTinh,
                    NgaySinh = nd.NgaySinh,
                    SoCccd = nd.SoCccd,
                    DiaChi = nd.DiaChi,
                    QueQuan = nd.QueQuan,
                    QuocTich = nd.QuocTich,
                    TrangThai = nd.TrangThai,
                    GhiChu = nd.GhiChu,
                    NgayTao = nd.NgayTao,
                    NgayCapNhat = nd.NgayCapNhat,
                    TaiKhoan = nd.TaiKhoan != null ? new TaiKhoanRutGonDTO
                    {
                        Email = nd.TaiKhoan.Email,
                        IsAdmin = nd.TaiKhoan.IsAdmin,
                        TenPhanLoai = nd.TaiKhoan.IdPhanLoaiNguoiDungNavigation?.TenPhanLoai
                    } : null,
                    DanhSachCanHo = canHoMap.TryGetValue(nd.Id, out var chList) ? chList : new List<CanHoCuTruDTO>()
                }).ToList();

                var responseData = new DanhSachNguoiDungResponse
                {
                    TotalRecords = totalRecords,
                    Items = items
                };

                return Ok(new { success = true, message = "Lấy danh sách thành công", data = responseData });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách người dùng");
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống khi lấy dữ liệu" });
            }
        }

        // 2. GET /api/quanlythongtin/{id}
        // Chi tiết người dùng kèm danh sách căn hộ đang ở
        [HttpGet("{id}")]
        public async Task<IActionResult> GetChiTiet(int id)
        {
            try
            {
                var nguoiDung = await _context.NguoiDungs
                    .Include(nd => nd.TaiKhoan)
                    .ThenInclude(tk => tk!.IdPhanLoaiNguoiDungNavigation)
                    .FirstOrDefaultAsync(nd => nd.Id == id);

                if (nguoiDung == null)
                {
                    return NotFound(new { success = false, message = "Không tìm thấy người dùng" });
                }

                // [MỚI] Lấy các căn hộ người này ĐANG ở (TrangThaiHoatDong = true)
                var danhSachCanHo = await _context.CanHoCuDans
                    .Where(c => c.IdNguoiDung == id && c.TrangThaiHoatDong)
                    .OrderByDescending(c => c.LaNguoiDaiDien)
                    .ThenBy(c => c.NgayChuyenDen)
                    .Select(c => new CanHoCuTruDTO
                    {
                        IdCanHo = c.IdCanHo,
                        MaCanHo = c.IdCanHoNavigation.MaCanHo,
                        SoTang = c.IdCanHoNavigation.SoTang,
                        LoaiQuanHe = c.LoaiQuanHe,
                        TenLoaiQuanHe = c.LoaiQuanHe == 0 ? "Chủ hộ" : (c.LoaiQuanHe == 1 ? "Người thuê" : "Thành viên"),
                        LaNguoiDaiDien = c.LaNguoiDaiDien,
                        NgayChuyenDen = c.NgayChuyenDen
                    })
                    .ToListAsync();

                var dto = new NguoiDungDTO
                {
                    Id = nguoiDung.Id,
                    HoVaTen = nguoiDung.HoVaTen,
                    SoDienThoai = nguoiDung.SoDienThoai,
                    AnhDaiDien = FileUrlHelper.NormalizeUploadUrl(Request, nguoiDung.AnhDaiDien),
                    GioiTinh = nguoiDung.GioiTinh,
                    NgaySinh = nguoiDung.NgaySinh,
                    SoCccd = nguoiDung.SoCccd,
                    DiaChi = nguoiDung.DiaChi,
                    QueQuan = nguoiDung.QueQuan,
                    QuocTich = nguoiDung.QuocTich,
                    TrangThai = nguoiDung.TrangThai,
                    GhiChu = nguoiDung.GhiChu,
                    NgayTao = nguoiDung.NgayTao,
                    NgayCapNhat = nguoiDung.NgayCapNhat,
                    TaiKhoan = nguoiDung.TaiKhoan != null ? new TaiKhoanRutGonDTO
                    {
                        Email = nguoiDung.TaiKhoan.Email,
                        IsAdmin = nguoiDung.TaiKhoan.IsAdmin,
                        TenPhanLoai = nguoiDung.TaiKhoan.IdPhanLoaiNguoiDungNavigation?.TenPhanLoai
                    } : null,
                    DanhSachCanHo = danhSachCanHo // [MỚI]
                };

                return Ok(new { success = true, message = "Lấy chi tiết thành công", data = dto });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy chi tiết người dùng {Id}", id);
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        private static string? ValidateNguoiDungRequest(NguoiDungRequestDTO request)
        {
            if (string.IsNullOrWhiteSpace(request.HoVaTen))
                return "Họ và tên là bắt buộc";
            if (string.IsNullOrWhiteSpace(request.SoDienThoai))
                return "Số điện thoại là bắt buộc";
            if (!request.GioiTinh.HasValue || (request.GioiTinh.Value != 0 && request.GioiTinh.Value != 1))
                return "Vui lòng chọn giới tính";
            if (!request.NgaySinh.HasValue)
                return "Ngày sinh là bắt buộc";
            if (request.NgaySinh.Value > DateOnly.FromDateTime(VnTime.Now))
                return "Ngày sinh không được là ngày trong tương lai";
            if (string.IsNullOrWhiteSpace(request.SoCccd))
                return "Số CCCD là bắt buộc";
            if (!System.Text.RegularExpressions.Regex.IsMatch(request.SoCccd.Trim(), @"^\d{12}$"))
                return "Số CCCD phải có đủ 12 chữ số";
            if (string.IsNullOrWhiteSpace(request.QueQuan))
                return "Vui lòng chọn quê quán";
            if (string.IsNullOrWhiteSpace(request.QuocTich))
                return "Vui lòng chọn quốc tịch";
            if (string.IsNullOrWhiteSpace(request.DiaChi))
                return "Địa chỉ là bắt buộc";
            return null;
        }

        // 3. POST /api/quanlythongtin
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] NguoiDungRequestDTO request)
        {
            try
            {
                var validationError = ValidateNguoiDungRequest(request);
                if (validationError != null)
                {
                    return BadRequest(new { success = false, message = validationError });
                }

                var nguoiDung = new NguoiDung
                {
                    HoVaTen = request.HoVaTen,
                    SoDienThoai = request.SoDienThoai,
                    AnhDaiDien = request.AnhDaiDien,
                    GioiTinh = request.GioiTinh,
                    NgaySinh = request.NgaySinh,
                    SoCccd = request.SoCccd,
                    DiaChi = request.DiaChi,
                    QueQuan = request.QueQuan,
                    QuocTich = request.QuocTich,
                    TrangThai = request.TrangThai,
                    GhiChu = request.GhiChu,
                    NgayTao = VnTime.Now
                };

                await using var transaction = await ScopedDbTransaction.BeginAsync(_context);

                _context.NguoiDungs.Add(nguoiDung);
                await _context.SaveChangesAsync();

                // Ghi log NhatKyHeThong
                var idAdmin = await User.LayIdNguoiDungAsync(_context);
                if (idAdmin.HasValue)
                {
                    _context.NhatKyHeThongs.Add(new NhatKyHeThong
                    {
                        IdNguoiDung = idAdmin.Value,
                        HanhDong = "Thêm mới",
                        TenDoiTuong = "NguoiDung",
                        IdDoiTuong = nguoiDung.Id,
                        MoTa = $"Thêm mới người dùng: {nguoiDung.HoVaTen}",
                        NgayTao = VnTime.Now
                    });
                    await _context.SaveChangesAsync();
                }

                // Nếu có chọn gắn ngay vào căn hộ, thực hiện đồng bộ chặt chẽ trong cùng transaction
                if (request.GanCanHo != null)
                {
                    var ganRes = await _context.GanCuDanVaoCanHoAsync(
                        request.GanCanHo.IdCanHo,
                        nguoiDung,
                        request.GanCanHo.LoaiQuanHe,
                        request.GanCanHo.LaNguoiDaiDien,
                        request.GanCanHo.NgayChuyenDen,
                        idAdmin);

                    if (!ganRes.Success)
                    {
                        await transaction.RollbackAsync();
                        return StatusCode(ganRes.StatusCode, new { success = false, message = ganRes.ErrorMessage });
                    }
                }

                await transaction.CommitAsync();

                return Ok(new
                {
                    success = true,
                    message = request.GanCanHo != null
                        ? "Thêm mới người dùng và xếp vào căn hộ thành công"
                        : "Thêm mới người dùng thành công",
                    data = new { id = nguoiDung.Id }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi thêm mới người dùng");
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống khi thêm mới" });
            }
        }

        // 4. PUT /api/quanlythongtin/{id}
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] NguoiDungRequestDTO request)
        {
            try
            {
                var validationError = ValidateNguoiDungRequest(request);
                if (validationError != null)
                {
                    return BadRequest(new { success = false, message = validationError });
                }

                var nguoiDung = await _context.NguoiDungs.FirstOrDefaultAsync(nd => nd.Id == id);
                if (nguoiDung == null)
                {
                    return NotFound(new { success = false, message = "Người dùng không tồn tại" });
                }

                await using var transaction = await ScopedDbTransaction.BeginAsync(_context);

                // Cập nhật thông tin
                nguoiDung.HoVaTen = request.HoVaTen;
                nguoiDung.SoDienThoai = request.SoDienThoai;
                nguoiDung.AnhDaiDien = request.AnhDaiDien;
                nguoiDung.GioiTinh = request.GioiTinh;
                nguoiDung.NgaySinh = request.NgaySinh;
                nguoiDung.SoCccd = request.SoCccd;
                nguoiDung.DiaChi = request.DiaChi;
                nguoiDung.QueQuan = request.QueQuan;
                nguoiDung.QuocTich = request.QuocTich;
                if (request.CapNhatCanHo == null && !string.IsNullOrWhiteSpace(request.TrangThai))
                {
                    nguoiDung.TrangThai = request.TrangThai;
                }
                nguoiDung.GhiChu = request.GhiChu;
                nguoiDung.NgayCapNhat = VnTime.Now;

                // Ghi log NhatKyHeThong
                var idAdmin = await User.LayIdNguoiDungAsync(_context);
                if (idAdmin.HasValue)
                {
                    _context.NhatKyHeThongs.Add(new NhatKyHeThong
                    {
                        IdNguoiDung = idAdmin.Value,
                        HanhDong = "Sửa",
                        TenDoiTuong = "NguoiDung",
                        IdDoiTuong = nguoiDung.Id,
                        MoTa = $"Cập nhật thông tin người dùng: {nguoiDung.HoVaTen}",
                        NgayTao = VnTime.Now
                    });
                }

                await _context.SaveChangesAsync();

                if (request.CapNhatCanHo != null)
                {
                    var canHoRes = await _context.CapNhatHoacChuyenCanHoAsync(
                        nguoiDung,
                        request.CapNhatCanHo.IdCanHoCu,
                        request.CapNhatCanHo.IdCanHoMoi,
                        request.CapNhatCanHo.LoaiQuanHe,
                        request.CapNhatCanHo.LaNguoiDaiDien,
                        request.CapNhatCanHo.NgayChuyenDen,
                        idAdmin);

                    if (!canHoRes.Success)
                    {
                        await transaction.RollbackAsync();
                        return StatusCode(canHoRes.StatusCode, new { success = false, message = canHoRes.ErrorMessage });
                    }
                }

                await transaction.CommitAsync();

                return Ok(new { success = true, message = "Cập nhật người dùng thành công", data = new { id = nguoiDung.Id } });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi cập nhật người dùng {Id}", id);
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống khi cập nhật" });
            }
        }

        // 5. DELETE /api/quanlythongtin/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var nguoiDung = await _context.NguoiDungs
                    .Include(nd => nd.TaiKhoan)
                    .Include(nd => nd.CanHoCuDans)
                    .FirstOrDefaultAsync(nd => nd.Id == id);

                if (nguoiDung == null)
                {
                    return NotFound(new { success = false, message = "Người dùng không tồn tại" });
                }

                // Ràng buộc 1: Nếu người dùng có tài khoản
                if (nguoiDung.TaiKhoan != null)
                {
                    return BadRequest(new { success = false, message = "Không thể xóa vì người này đang có tài khoản đăng nhập, vui lòng xóa tài khoản trước" });
                }

                // Ràng buộc 2: Nếu người dùng thuộc về căn hộ
                if (nguoiDung.CanHoCuDans.Any())
                {
                    return BadRequest(new { success = false, message = "Không thể xóa vì người này đang thuộc về 1 căn hộ" });
                }

                _context.NguoiDungs.Remove(nguoiDung);

                // Xử lý ghi log vào NhatKyHeThong
                var taiKhoanIdClaim = User.FindFirst("TaiKhoanId")?.Value;
                if (int.TryParse(taiKhoanIdClaim, out int taiKhoanId))
                {
                    // Lấy IdNguoiDung của tài khoản đang thao tác (Admin)
                    var taiKhoanDangNhap = await _context.TaiKhoans.FirstOrDefaultAsync(tk => tk.Id == taiKhoanId);
                    if (taiKhoanDangNhap != null)
                    {
                        var nhatKy = new NhatKyHeThong
                        {
                            IdNguoiDung = taiKhoanDangNhap.IdNguoiDung,
                            HanhDong = "Xóa",
                            TenDoiTuong = "NguoiDung",
                            IdDoiTuong = id,
                            MoTa = $"Xóa người dùng: {nguoiDung.HoVaTen}",
                            NgayTao = VnTime.Now
                        };
                        _context.NhatKyHeThongs.Add(nhatKy);
                    }
                }

                await _context.SaveChangesAsync();

                return Ok(new { success = true, message = "Xóa người dùng thành công" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xóa người dùng {Id}", id);
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống khi xóa" });
            }
        }
    }
}