using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using WebApplication1.DTOs.QuanLyThongTin;
using WebApplication1.Extensions;
using WebApplication1.Models;
using WebApplication1.Services;

namespace WebApplication1.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Admin")]
    public class QuanLyTaiKhoanController : ControllerBase
    {
        private readonly QuanLyChungCuContext _context;
        private readonly ILogger<QuanLyTaiKhoanController> _logger;

        public QuanLyTaiKhoanController(QuanLyChungCuContext context, ILogger<QuanLyTaiKhoanController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // Helper: Kiểm tra tên phân loại có phải "Cư Dân" không
        private static bool LaCuDan(string? ten) =>
            !string.IsNullOrWhiteSpace(ten) &&
            string.Equals(ten.Normalize(System.Text.NormalizationForm.FormC).Trim(), "cư dân", StringComparison.OrdinalIgnoreCase);

        // Helper: Kiểm tra tên phân loại có phải "Admin" không
        private static bool LaAdmin(string? ten) =>
            !string.IsNullOrWhiteSpace(ten) &&
            string.Equals(ten.Normalize(System.Text.NormalizationForm.FormC).Trim(), "admin", StringComparison.OrdinalIgnoreCase);

        // GET: api/quanlytaikhoan
        [HttpGet]
        public async Task<IActionResult> GetDanhSach(int pageNumber = 1, int pageSize = 10, string? keyword = "", string? type = "", string? status = "")
        {
            var query = _context.TaiKhoans
                .Include(t => t.IdNguoiDungNavigation)
                .Include(t => t.IdPhanLoaiNguoiDungNavigation)
                .Include(t => t.IdToaNhaNavigation)
                .AsQueryable();

            if (!string.IsNullOrEmpty(keyword))
            {
                query = query.Where(t => t.Email.Contains(keyword) || (t.IdNguoiDungNavigation != null && t.IdNguoiDungNavigation.HoVaTen.Contains(keyword)));
            }

            if (!string.IsNullOrEmpty(type))
            {
                if (type == "Admin") query = query.Where(t => t.IsAdmin == true);
                else if (type == "Cư dân") query = query.Where(t => t.IsAdmin == false);
            }

            if (!string.IsNullOrEmpty(status))
            {
                if (status == "Hoạt động") query = query.Where(t => t.TrangThaiHoatDong == true);
                else if (status == "Đã khóa") query = query.Where(t => t.TrangThaiHoatDong == false);
            }

            int totalRecords = await query.CountAsync();
            var rawItems = await query
                .OrderByDescending(t => t.NgayTao)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Select(t => new
                {
                    id = t.Id,
                    email = t.Email,
                    isAdmin = t.IsAdmin,
                    idPhanLoaiNguoiDung = t.IdPhanLoaiNguoiDung,
                    tenPhanLoai = t.IdPhanLoaiNguoiDungNavigation != null ? t.IdPhanLoaiNguoiDungNavigation.TenPhanLoai : null,
                    lanDangNhapCuoi = t.LanDangNhapCuoi,
                    ngayTao = t.NgayTao,
                    ngayCapNhat = t.NgayCapNhat,
                    trangThaiHoatDong = t.TrangThaiHoatDong,
                    thoiGianKhoaMatKhau = t.ThoiGianKhoaMatKhau,
                    hoVaTen = t.IdNguoiDungNavigation != null ? t.IdNguoiDungNavigation.HoVaTen : null,
                    anhDaiDien = t.IdNguoiDungNavigation != null ? t.IdNguoiDungNavigation.AnhDaiDien : null,
                    idNguoiDung = t.IdNguoiDung,
                    idToaNha = t.IdToaNha,
                    tenToaNha = t.IdToaNhaNavigation != null ? t.IdToaNhaNavigation.TenToaNha : null
                })
                .ToListAsync();

            var userIds = rawItems.Select(x => x.idNguoiDung).Distinct().ToList();
            var canHoByUser = (await _context.CanHoCuDans
                .Where(c => userIds.Contains(c.IdNguoiDung) && c.TrangThaiHoatDong)
                .OrderByDescending(c => c.LaNguoiDaiDien)
                .Select(c => new
                {
                    c.IdNguoiDung,
                    c.IdCanHo,
                    MaCanHo = c.IdCanHoNavigation.MaCanHo,
                    c.LoaiQuanHe,
                    TenLoaiQuanHe = c.LoaiQuanHe == 0 ? "Chủ hộ" : (c.LoaiQuanHe == 1 ? "Người thuê" : "Thành viên"),
                    c.LaNguoiDaiDien
                })
                .ToListAsync())
                .GroupBy(x => x.IdNguoiDung)
                .ToDictionary(g => g.Key, g => g.ToList());

            var items = rawItems.Select(t => new
            {
                t.id,
                t.email,
                t.isAdmin,
                t.idPhanLoaiNguoiDung,
                t.tenPhanLoai,
                t.lanDangNhapCuoi,
                t.ngayTao,
                t.ngayCapNhat,
                t.trangThaiHoatDong,
                t.thoiGianKhoaMatKhau,
                t.hoVaTen,
                anhDaiDien = FileUrlHelper.NormalizeUploadUrl(Request, t.anhDaiDien),
                t.idNguoiDung,
                t.idToaNha,
                t.tenToaNha,
                danhSachCanHo = canHoByUser.TryGetValue(t.idNguoiDung, out var chs)
                    ? chs.Select(c => new { c.IdCanHo, c.MaCanHo, c.LoaiQuanHe, c.TenLoaiQuanHe, c.LaNguoiDaiDien }).ToList()
                    : []
            }).ToList();

            return Ok(new { success = true, data = new { items, totalRecords } });
        }

        // GET: api/quanlytaikhoan/nguoi-dung-chua-co-tai-khoan
        [HttpGet("nguoi-dung-chua-co-tai-khoan")]
        public async Task<IActionResult> GetNguoiDungChuaCoTaiKhoan()
        {
            var nguoiDungCoTaiKhoan = await _context.TaiKhoans
                .Where(t => t.IdNguoiDung > 0)
                .Select(t => t.IdNguoiDung)
                .ToListAsync();

            var rawUsers = await _context.NguoiDungs
                .Where(nd => !nguoiDungCoTaiKhoan.Contains(nd.Id))
                .OrderBy(nd => nd.HoVaTen)
                .Select(nd => new
                {
                    id = nd.Id,
                    hoVaTen = nd.HoVaTen,
                    soDienThoai = nd.SoDienThoai,
                    trangThai = nd.TrangThai
                })
                .ToListAsync();

            var uids = rawUsers.Select(u => u.id).ToList();
            var canHoByUser = (await _context.CanHoCuDans
                .Where(c => uids.Contains(c.IdNguoiDung) && c.TrangThaiHoatDong)
                .Select(c => new
                {
                    c.IdNguoiDung,
                    idCanHo = c.IdCanHo,
                    maCanHo = c.IdCanHoNavigation.MaCanHo,
                    tenLoaiQuanHe = c.LoaiQuanHe == 0 ? "Chủ hộ" : (c.LoaiQuanHe == 1 ? "Người thuê" : "Thành viên")
                })
                .ToListAsync())
                .GroupBy(x => x.IdNguoiDung)
                .ToDictionary(g => g.Key, g => g.ToList());

            var usersWithoutAcc = rawUsers.Select(nd => new
            {
                nd.id,
                nd.hoVaTen,
                nd.soDienThoai,
                nd.trangThai,
                danhSachCanHo = canHoByUser.TryGetValue(nd.id, out var chs)
                    ? chs.Select(c => new { c.idCanHo, c.maCanHo, c.tenLoaiQuanHe }).ToList()
                    : []
            }).ToList();

            return Ok(new { success = true, data = usersWithoutAcc });
        }

        // POST: api/quanlytaikhoan
        [HttpPost]
        public async Task<IActionResult> TaoTaiKhoan([FromBody] TaiKhoanRequest request)
        {
            try
            {
                // Validate email unique
                var emailExists = await _context.TaiKhoans.AnyAsync(t => t.Email == request.Email);
                if (emailExists)
                {
                    return BadRequest(new { success = false, message = "Email đã tồn tại" });
                }

                // Validate user exists
                var nguoiDung = await _context.NguoiDungs.FirstOrDefaultAsync(n => n.Id == request.IdNguoiDung);
                if (nguoiDung == null)
                {
                    return BadRequest(new { success = false, message = "Người dùng không tồn tại" });
                }

                // Validate user doesn't already have account
                var taiKhoanExists = await _context.TaiKhoans.AnyAsync(t => t.IdNguoiDung == request.IdNguoiDung);
                if (taiKhoanExists)
                {
                    return BadRequest(new { success = false, message = "Người dùng này đã có tài khoản" });
                }

                // BƯỚC 2: Backend tự quyết định IsAdmin, IdToaNha dựa trên phân loại
                if (!request.IdPhanLoaiNguoiDung.HasValue)
                {
                    return BadRequest(new { success = false, message = "Vui lòng chọn phân loại người dùng" });
                }

                var phanLoai = await _context.PhanLoaiNguoiDungs.FirstOrDefaultAsync(p => p.Id == request.IdPhanLoaiNguoiDung.Value);
                if (phanLoai == null)
                {
                    return BadRequest(new { success = false, message = "Phân loại người dùng không tồn tại" });
                }

                bool cuDan = LaCuDan(phanLoai.TenPhanLoai);
                bool laAdmin = phanLoai.Id == 1 || LaAdmin(phanLoai.TenPhanLoai);

                if (laAdmin && request.GanCanHo != null)
                {
                    return BadRequest(new { success = false, message = "Không thể gắn tài khoản quản trị viên vào căn hộ làm cư dân" });
                }

                if (laAdmin)
                {
                    var dangOCanHo = await _context.CanHoCuDans.AnyAsync(c => c.IdNguoiDung == nguoiDung.Id && c.TrangThaiHoatDong);
                    if (dangOCanHo)
                    {
                        return BadRequest(new { success = false, message = "Người dùng này đang là cư dân tại căn hộ, không thể cấp tài khoản quản trị viên" });
                    }
                }

                int? idToaNhaLuu = request.IdToaNha;
                if (!laAdmin && request.GanCanHo != null)
                {
                    var canHoGan = await _context.CanHos.FirstOrDefaultAsync(c => c.Id == request.GanCanHo.IdCanHo);
                    if (canHoGan == null)
                    {
                        return NotFound(new { success = false, message = "Không tìm thấy căn hộ cần gắn" });
                    }
                    if (idToaNhaLuu.HasValue && idToaNhaLuu.Value != canHoGan.IdToaNha)
                    {
                        return BadRequest(new { success = false, message = "Tòa nhà của tài khoản không khớp với tòa nhà của căn hộ đã chọn" });
                    }
                    idToaNhaLuu = canHoGan.IdToaNha;
                }

                if (!idToaNhaLuu.HasValue || idToaNhaLuu.Value <= 0)
                {
                    return BadRequest(new { success = false, message = "Vui lòng chọn tòa nhà" });
                }

                if (cuDan && !laAdmin && request.GanCanHo == null)
                {
                    var daOCanHo = await _context.CanHoCuDans
                        .AnyAsync(c => c.IdNguoiDung == nguoiDung.Id && c.TrangThaiHoatDong);
                    if (!daOCanHo)
                    {
                        return BadRequest(new { success = false, message = "Tài khoản Cư dân bắt buộc phải gắn với ít nhất 1 căn hộ" });
                    }
                }

                // Hash password
                var hashedPassword = BCrypt.Net.BCrypt.HashPassword(request.MatKhau);

                await using var transaction = await ScopedDbTransaction.BeginAsync(_context);

                var taiKhoan = new TaiKhoan
                {
                    IdNguoiDung = request.IdNguoiDung,
                    Email = request.Email,
                    MatKhau = hashedPassword,
                    IsAdmin = laAdmin,
                    IdPhanLoaiNguoiDung = phanLoai.Id,
                    IdToaNha = idToaNhaLuu,
                    TrangThaiHoatDong = true,
                    NgayTao = VnTime.Now
                };

                _context.TaiKhoans.Add(taiKhoan);
                await _context.SaveChangesAsync();

                var idAdminThucHien = await User.LayIdNguoiDungAsync(_context);
                if (idAdminThucHien.HasValue)
                {
                    _context.NhatKyHeThongs.Add(new NhatKyHeThong
                    {
                        IdNguoiDung = idAdminThucHien.Value,
                        HanhDong = "Thêm mới",
                        TenDoiTuong = "TaiKhoan",
                        IdDoiTuong = taiKhoan.Id,
                        MoTa = $"Cấp tài khoản '{taiKhoan.Email}' ({phanLoai.TenPhanLoai}) cho '{nguoiDung.HoVaTen}'",
                        NgayTao = VnTime.Now
                    });
                    await _context.SaveChangesAsync();
                }

                if (request.GanCanHo != null)
                {
                    var ganRes = await _context.GanCuDanVaoCanHoAsync(
                        request.GanCanHo.IdCanHo,
                        nguoiDung,
                        request.GanCanHo.LoaiQuanHe,
                        request.GanCanHo.LaNguoiDaiDien,
                        request.GanCanHo.NgayChuyenDen,
                        idAdminThucHien);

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
                        ? "Tạo tài khoản và xếp cư dân vào căn hộ thành công"
                        : "Tạo tài khoản thành công",
                    data = new { id = taiKhoan.Id }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tạo tài khoản mới");
                return StatusCode(500, new { success = false, message = "Lỗi hệ thống" });
            }
        }

        // PUT: api/quanlytaikhoan/{id}
        [HttpPut("{id}")]
        public async Task<IActionResult> CapNhatTaiKhoan(int id, [FromBody] TaiKhoanUpdateRequest request)
        {
            try
            {
                var taiKhoan = await _context.TaiKhoans.FirstOrDefaultAsync(t => t.Id == id);
                if (taiKhoan == null)
                {
                    return NotFound(new { success = false, message = "Tài khoản không tồn tại" });
                }

                // Validate email unique (trừ chính nó)
                if (!string.IsNullOrEmpty(request.Email) && request.Email != taiKhoan.Email)
                {
                    var emailExists = await _context.TaiKhoans.AnyAsync(t => t.Email == request.Email);
                    if (emailExists)
                    {
                        return BadRequest(new { success = false, message = "Email đã tồn tại" });
                    }
                }

                if (!string.IsNullOrEmpty(request.Email))
                    taiKhoan.Email = request.Email;

                if (!string.IsNullOrEmpty(request.MatKhau))
                    taiKhoan.MatKhau = BCrypt.Net.BCrypt.HashPassword(request.MatKhau);

                // BƯỚC 2: Backend tự quyết định IsAdmin, IdToaNha dựa trên phân loại
                if (!request.IdPhanLoaiNguoiDung.HasValue)
                {
                    return BadRequest(new { success = false, message = "Vui lòng chọn phân loại người dùng" });
                }

                var phanLoai = await _context.PhanLoaiNguoiDungs.FirstOrDefaultAsync(p => p.Id == request.IdPhanLoaiNguoiDung.Value);
                if (phanLoai == null)
                {
                    return BadRequest(new { success = false, message = "Phân loại người dùng không tồn tại" });
                }

                bool cuDan = LaCuDan(phanLoai.TenPhanLoai);
                bool laAdmin = phanLoai.Id == 1 || LaAdmin(phanLoai.TenPhanLoai);

                if (laAdmin)
                {
                    var dangOCanHo = await _context.CanHoCuDans.AnyAsync(c => c.IdNguoiDung == taiKhoan.IdNguoiDung && c.TrangThaiHoatDong);
                    if (dangOCanHo)
                    {
                        return BadRequest(new { success = false, message = "Người dùng này đang là cư dân tại căn hộ, vui lòng chuyển đi khỏi căn hộ trước khi đổi sang tài khoản quản trị" });
                    }
                }

                int? idToaNhaLuu = request.IdToaNha;
                if (!idToaNhaLuu.HasValue)
                {
                    if (!cuDan)
                    {
                        return BadRequest(new { success = false, message = "Vui lòng chọn tòa nhà quản lý" });
                    }
                    idToaNhaLuu = taiKhoan.IdToaNha ?? await _context.ToaNhas.OrderBy(t => t.Id).Select(t => (int?)t.Id).FirstOrDefaultAsync();
                }

                taiKhoan.IsAdmin = laAdmin;
                taiKhoan.IdPhanLoaiNguoiDung = phanLoai.Id;
                taiKhoan.IdToaNha = idToaNhaLuu;
                taiKhoan.TrangThaiHoatDong = request.TrangThaiHoatDong;
                taiKhoan.NgayCapNhat = VnTime.Now;

                await _context.SaveChangesAsync();

                return Ok(new { success = true, message = "Cập nhật tài khoản thành công" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi cập nhật tài khoản");
                return StatusCode(500, new { success = false, message = "Lỗi hệ thống" });
            }
        }

        // DELETE: api/quanlytaikhoan/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> XoaTaiKhoan(int id)
        {
            try
            {
                var taiKhoan = await _context.TaiKhoans.FirstOrDefaultAsync(t => t.Id == id);
                if (taiKhoan == null)
                {
                    return NotFound(new { success = false, message = "Tài khoản không tồn tại" });
                }

                _context.TaiKhoans.Remove(taiKhoan);
                await _context.SaveChangesAsync();

                return Ok(new { success = true, message = "Xóa tài khoản thành công" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xóa tài khoản");
                return StatusCode(500, new { success = false, message = "Lỗi hệ thống" });
            }
        }

        // PUT: api/quanlytaikhoan/{id}/mo-khoa
        [HttpPut("{id}/mo-khoa")]
        public async Task<IActionResult> MoKhoaTaiKhoan(int id)
        {
            try
            {
                var taiKhoan = await _context.TaiKhoans.FirstOrDefaultAsync(t => t.Id == id);
                if (taiKhoan == null)
                {
                    return NotFound(new { success = false, message = "Tài khoản không tồn tại" });
                }

                taiKhoan.TrangThaiHoatDong = true;
                taiKhoan.SoLanNhapSaiMatKhau = 0;
                taiKhoan.ThoiGianKhoaMatKhau = null;
                taiKhoan.NgayCapNhat = VnTime.Now;

                await _context.SaveChangesAsync();

                return Ok(new { success = true, message = "Mở khóa tài khoản thành công" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi mở khóa tài khoản");
                return StatusCode(500, new { success = false, message = "Lỗi hệ thống" });
            }
        }

        // GET: api/quanlytaikhoan/phan-loai-nguoi-dung
        [HttpGet("phan-loai-nguoi-dung")]
        public async Task<IActionResult> GetPhanLoaiNguoiDung()
        {
            var list = await _context.PhanLoaiNguoiDungs
                .Select(p => new { id = p.Id, tenPhanLoai = p.TenPhanLoai })
                .ToListAsync();
            return Ok(new { success = true, data = list });
        }

        // GET: api/quanlytaikhoan/toa-nha
        [HttpGet("toa-nha")]
        public async Task<IActionResult> GetToaNha()
        {
            var list = await _context.ToaNhas
                .Where(t => t.TrangThaiHoatDong)
                .Select(t => new { id = t.Id, tenToaNha = t.TenToaNha })
                .ToListAsync();
            return Ok(new { success = true, data = list });
        }
    }

    public class TaiKhoanRequest
    {
        [System.ComponentModel.DataAnnotations.Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn người dùng")]
        public int IdNguoiDung { get; set; }

        [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Email đăng nhập là bắt buộc")]
        [System.ComponentModel.DataAnnotations.EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string Email { get; set; } = null!;

        [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Mật khẩu là bắt buộc")]
        [System.ComponentModel.DataAnnotations.MinLength(8, ErrorMessage = "Mật khẩu phải từ 8 ký tự")]
        public string MatKhau { get; set; } = null!;

        public bool IsAdmin { get; set; }

        [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Vui lòng chọn phân loại người dùng")]
        public int? IdPhanLoaiNguoiDung { get; set; }

        [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Vui lòng chọn tòa nhà")]
        public int? IdToaNha { get; set; }

        public GanCanHoDTO? GanCanHo { get; set; }
    }

    public class TaiKhoanUpdateRequest
    {
        public string? Email { get; set; }
        public string? MatKhau { get; set; }
        public bool IsAdmin { get; set; }
        public int? IdPhanLoaiNguoiDung { get; set; }
        public int? IdToaNha { get; set; }
        public bool TrangThaiHoatDong { get; set; }
    }
}