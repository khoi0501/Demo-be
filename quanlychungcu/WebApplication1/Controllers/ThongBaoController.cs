using WebApplication1.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;
using WebApplication1.DTOs.QuanLyThongBao;
using WebApplication1.Models;
using WebApplication1.Services;

namespace WebApplication1.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Admin")]
    public class ThongBaoController : ControllerBase
    {
        private readonly QuanLyChungCuContext _context;
        private readonly ILogger<ThongBaoController> _logger;
        private readonly IWebHostEnvironment _env;

        private static readonly string[] DuoiTepChoPhep =
            [".jpg", ".jpeg", ".png", ".webp", ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx", ".txt"];
        private const long DungLuongToiDa = 10 * 1024 * 1024; // 10MB / tệp
        private const int SoTepToiDa = 10;                    // tối đa 10 tệp / thông báo

        public ThongBaoController(QuanLyChungCuContext context, ILogger<ThongBaoController> logger, IWebHostEnvironment env)
        {
            _context = context;
            _logger = logger;
            _env = env;
        }

        // ---------- Helpers ----------

        // Lấy IdNguoiDung của tài khoản đang đăng nhập (dùng làm NguoiTao)
        private Task<int?> LayIdNguoiDungDangNhapAsync() => User.LayIdNguoiDungAsync(_context);

        // Ngày hết hạn tính đến cuối ngày được chọn
        private static DateTime? ChuanHoaHetHan(DateTime? ngay)
        {
            return ngay.HasValue ? ngay.Value.Date.AddDays(1).AddSeconds(-1) : null;
        }

        private async Task<string?> KiemTraRequestAsync(ThongBaoRequestDTO r, bool kiemTraNgayHetHan)
        {
            if (string.IsNullOrWhiteSpace(r.TieuDe)) return "Tiêu đề là bắt buộc";
            if (string.IsNullOrWhiteSpace(r.NoiDung)) return "Nội dung là bắt buộc";

            if (kiemTraNgayHetHan && r.NgayHetHan.HasValue && r.NgayHetHan.Value.Date < VnTime.Today)
                return "Ngày hết hạn không được ở quá khứ";

            if (r.IdLoaiThongBao.HasValue &&
                !await _context.LoaiThongBaos.AnyAsync(l => l.Id == r.IdLoaiThongBao.Value))
                return "Loại thông báo không tồn tại";

            if (r.DoiTuongNhan == 1)
            {
                var ids = (r.DanhSachIdCanHo ?? new List<int>()).Distinct().ToList();
                if (ids.Count == 0) return "Vui lòng chọn ít nhất một căn hộ nhận thông báo";
                var dem = await _context.CanHos.CountAsync(c => ids.Contains(c.Id));
                if (dem != ids.Count) return "Có căn hộ được chọn không tồn tại";
            }
            else if (r.DoiTuongNhan == 2)
            {
                var ids = (r.DanhSachIdNguoiDung ?? new List<int>()).Distinct().ToList();
                if (ids.Count == 0) return "Vui lòng chọn ít nhất một cư dân nhận thông báo";
                var dem = await _context.NguoiDungs.CountAsync(n => ids.Contains(n.Id));
                if (dem != ids.Count) return "Có cư dân được chọn không tồn tại";
            }

            return null;
        }

        private static List<DoiTuongNhanThongBao> TaoDoiTuongNhan(ThongBaoRequestDTO r)
        {
            var list = new List<DoiTuongNhanThongBao>();
            if (r.DoiTuongNhan == 1)
            {
                foreach (var id in (r.DanhSachIdCanHo ?? new List<int>()).Distinct())
                    list.Add(new DoiTuongNhanThongBao { IdCanHo = id });
            }
            else if (r.DoiTuongNhan == 2)
            {
                foreach (var id in (r.DanhSachIdNguoiDung ?? new List<int>()).Distinct())
                    list.Add(new DoiTuongNhanThongBao { IdNguoiDung = id });
            }
            return list;
        }

        private string TaoUrlTep(string duongDan)
        {
            if (duongDan.StartsWith("http", StringComparison.OrdinalIgnoreCase)) return duongDan;
            return $"{Request.Scheme}://{Request.Host}{duongDan}";
        }

        private TepDinhKemDTO ToTepDto(TepDinhKemThongBao t) => new TepDinhKemDTO
        {
            Id = t.Id,
            TenTep = t.TenTep,
            DuongDanTep = TaoUrlTep(t.DuongDanTep),
            DungLuong = t.DungLuong,
            LoaiTep = t.LoaiTep
        };

        private string ThuMucTep() => Path.Combine(_env.ContentRootPath, "uploads", "thongbao");

        private void XoaFileVatLy(string duongDan)
        {
            try
            {
                var path = Path.Combine(ThuMucTep(), Path.GetFileName(duongDan));
                if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Không xóa được file vật lý {Path}", duongDan);
            }
        }

        private static readonly System.Text.RegularExpressions.Regex MauHex = new("^#[0-9a-fA-F]{6}$");

        private static readonly Expression<Func<ThongBao, ThongBaoDTO>> ChieuDto = t => new ThongBaoDTO
        {
            Id = t.Id,
            TieuDe = t.TieuDe,
            NoiDung = t.NoiDung,
            IdLoaiThongBao = t.IdLoaiThongBao,
            TenLoai = t.IdLoaiThongBaoNavigation != null ? t.IdLoaiThongBaoNavigation.TenLoai : null,
            MaMauLoai = t.IdLoaiThongBaoNavigation != null ? t.IdLoaiThongBaoNavigation.MaMau : null,
            MucDoUuTien = t.MucDoUuTien,
            DoiTuongNhan = t.DoiTuongNhan,
            GhimThongBao = t.GhimThongBao,
            NgayDang = t.NgayDang,
            NgayHetHan = t.NgayHetHan,
            TrangThai = t.TrangThai,
            DaHetHan = t.NgayHetHan != null && t.NgayHetHan < VnTime.Now,
            NguoiTao = t.NguoiTao,
            TenNguoiTao = t.NguoiTaoNavigation.HoVaTen,
            NgayTao = t.NgayTao,
            NgayCapNhat = t.NgayCapNhat,
            SoLuotXem = t.DaXemThongBaos.Count,
            SoNguoiNhan = t.DoiTuongNhanThongBaos.Count,
            SoTep = t.TepDinhKemThongBaos.Count
        };

        // ---------- Endpoints ----------

        // GET /api/thongbao/loai
        // Danh sách loại thông báo (tự thêm loại mặc định nếu bảng đang trống)
        [HttpGet("loai")]
        public async Task<IActionResult> GetLoai()
        {
            try
            {
                if (!await _context.LoaiThongBaos.AnyAsync())
                {
                    _context.LoaiThongBaos.AddRange(
                        new LoaiThongBao { TenLoai = "Thông báo chung", MaMau = "#f97316", TrangThaiHoatDong = true },
                        new LoaiThongBao { TenLoai = "Bảo trì & sửa chữa", MaMau = "#0ea5e9", TrangThaiHoatDong = true },
                        new LoaiThongBao { TenLoai = "Phí & thanh toán", MaMau = "#10b981", TrangThaiHoatDong = true },
                        new LoaiThongBao { TenLoai = "An ninh & PCCC", MaMau = "#ef4444", TrangThaiHoatDong = true },
                        new LoaiThongBao { TenLoai = "Sự kiện cộng đồng", MaMau = "#8b5cf6", TrangThaiHoatDong = true }
                    );
                    await _context.SaveChangesAsync();
                }

                var ds = await _context.LoaiThongBaos
                    .Where(l => l.TrangThaiHoatDong)
                    .OrderBy(l => l.Id)
                    .Select(l => new LoaiThongBaoDTO { Id = l.Id, TenLoai = l.TenLoai, MaMau = l.MaMau })
                    .ToListAsync();

                return Ok(new { success = true, message = "Lấy loại thông báo thành công", data = ds });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy loại thông báo");
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        // GET /api/thongbao/loai/quan-ly  (gồm cả loại đang tắt, kèm số thông báo đang dùng)
        [HttpGet("loai/quan-ly")]
        public async Task<IActionResult> GetLoaiQuanLy()
        {
            try
            {
                var ds = await _context.LoaiThongBaos
                    .OrderBy(l => l.Id)
                    .Select(l => new LoaiThongBaoQuanLyDTO
                    {
                        Id = l.Id,
                        TenLoai = l.TenLoai,
                        MaMau = l.MaMau,
                        TrangThaiHoatDong = l.TrangThaiHoatDong,
                        SoThongBao = l.ThongBaos.Count
                    })
                    .ToListAsync();

                return Ok(new { success = true, message = "Lấy danh sách loại thành công", data = ds });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách loại thông báo (quản lý)");
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        // POST /api/thongbao/loai
        [HttpPost("loai")]
        public async Task<IActionResult> TaoLoai([FromBody] LoaiThongBaoRequestDTO request)
        {
            try
            {
                var ten = request.TenLoai?.Trim() ?? "";
                if (ten.Length == 0) return BadRequest(new { success = false, message = "Tên loại là bắt buộc" });
                if (!string.IsNullOrWhiteSpace(request.MaMau) && !MauHex.IsMatch(request.MaMau))
                    return BadRequest(new { success = false, message = "Mã màu phải có dạng #RRGGBB" });
                if (await _context.LoaiThongBaos.AnyAsync(l => l.TenLoai == ten))
                    return BadRequest(new { success = false, message = "Tên loại đã tồn tại" });

                var loai = new LoaiThongBao
                {
                    TenLoai = ten,
                    MaMau = string.IsNullOrWhiteSpace(request.MaMau) ? "#f97316" : request.MaMau,
                    TrangThaiHoatDong = request.TrangThaiHoatDong
                };
                _context.LoaiThongBaos.Add(loai);
                await _context.SaveChangesAsync();

                return Ok(new { success = true, message = "Thêm loại thông báo thành công", data = new { id = loai.Id } });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi thêm loại thông báo");
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        // PUT /api/thongbao/loai/{id}
        [HttpPut("loai/{id:int}")]
        public async Task<IActionResult> CapNhatLoai(int id, [FromBody] LoaiThongBaoRequestDTO request)
        {
            try
            {
                var loai = await _context.LoaiThongBaos.FirstOrDefaultAsync(l => l.Id == id);
                if (loai == null) return NotFound(new { success = false, message = "Không tìm thấy loại thông báo" });

                var ten = request.TenLoai?.Trim() ?? "";
                if (ten.Length == 0) return BadRequest(new { success = false, message = "Tên loại là bắt buộc" });
                if (!string.IsNullOrWhiteSpace(request.MaMau) && !MauHex.IsMatch(request.MaMau))
                    return BadRequest(new { success = false, message = "Mã màu phải có dạng #RRGGBB" });
                if (await _context.LoaiThongBaos.AnyAsync(l => l.TenLoai == ten && l.Id != id))
                    return BadRequest(new { success = false, message = "Tên loại đã tồn tại" });

                loai.TenLoai = ten;
                loai.MaMau = string.IsNullOrWhiteSpace(request.MaMau) ? loai.MaMau : request.MaMau;
                loai.TrangThaiHoatDong = request.TrangThaiHoatDong;
                await _context.SaveChangesAsync();

                return Ok(new { success = true, message = "Cập nhật loại thông báo thành công" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi cập nhật loại thông báo {Id}", id);
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        // DELETE /api/thongbao/loai/{id}
        [HttpDelete("loai/{id:int}")]
        public async Task<IActionResult> XoaLoai(int id)
        {
            try
            {
                var loai = await _context.LoaiThongBaos.FirstOrDefaultAsync(l => l.Id == id);
                if (loai == null) return NotFound(new { success = false, message = "Không tìm thấy loại thông báo" });

                var dem = await _context.ThongBaos.CountAsync(t => t.IdLoaiThongBao == id);
                if (dem > 0)
                    return BadRequest(new { success = false, message = $"Loại này đang được dùng bởi {dem} thông báo. Hãy tắt hoạt động thay vì xóa." });

                _context.LoaiThongBaos.Remove(loai);
                await _context.SaveChangesAsync();

                return Ok(new { success = true, message = "Xóa loại thông báo thành công" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xóa loại thông báo {Id}", id);
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        // GET /api/thongbao?pageNumber=1&pageSize=10&keyword=&trangThai=&idLoai=
        [HttpGet]
        public async Task<IActionResult> GetDanhSach(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string? keyword = null,
            [FromQuery] byte? trangThai = null,
            [FromQuery] int? idLoai = null)
        {
            try
            {
                if (pageNumber < 1) pageNumber = 1;
                if (pageSize < 1 || pageSize > 100) pageSize = 10;

                var query = _context.ThongBaos.AsQueryable();

                if (!string.IsNullOrWhiteSpace(keyword))
                    query = query.Where(t => t.TieuDe.Contains(keyword) || t.NoiDung.Contains(keyword));

                if (trangThai.HasValue)
                    query = query.Where(t => t.TrangThai == trangThai.Value);

                if (idLoai.HasValue)
                    query = query.Where(t => t.IdLoaiThongBao == idLoai.Value);

                var total = await query.CountAsync();

                var items = await query
                    .OrderByDescending(t => t.GhimThongBao)
                    .ThenByDescending(t => t.NgayTao)
                    .Skip((pageNumber - 1) * pageSize)
                    .Take(pageSize)
                    .Select(ChieuDto)
                    .ToListAsync();

                return Ok(new
                {
                    success = true,
                    message = "Lấy danh sách thông báo thành công",
                    data = new DanhSachThongBaoResponse { TotalRecords = total, Items = items }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách thông báo");
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống khi lấy dữ liệu" });
            }
        }

        // GET /api/thongbao/{id}
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetChiTiet(int id)
        {
            try
            {
                var t = await _context.ThongBaos
                    .Include(x => x.IdLoaiThongBaoNavigation)
                    .Include(x => x.NguoiTaoNavigation)
                    .FirstOrDefaultAsync(x => x.Id == id);

                if (t == null)
                    return NotFound(new { success = false, message = "Không tìm thấy thông báo" });

                var soLuotXem = await _context.DaXemThongBaos.CountAsync(d => d.IdThongBao == id);

                var canHoNhan = await _context.DoiTuongNhanThongBaos
                    .Where(d => d.IdThongBao == id && d.IdCanHo != null)
                    .Select(d => new NguoiNhanDTO { Id = d.IdCanHo!.Value, Ten = d.IdCanHoNavigation!.MaCanHo })
                    .ToListAsync();

                var nguoiDungNhan = await _context.DoiTuongNhanThongBaos
                    .Where(d => d.IdThongBao == id && d.IdNguoiDung != null)
                    .Select(d => new NguoiNhanDTO
                    {
                        Id = d.IdNguoiDung!.Value,
                        Ten = d.IdNguoiDungNavigation!.HoVaTen,
                        Phu = d.IdNguoiDungNavigation!.SoDienThoai
                    })
                    .ToListAsync();

                var tepDinhKem = await _context.TepDinhKemThongBaos
                    .Where(x => x.IdThongBao == id)
                    .OrderBy(x => x.Id)
                    .ToListAsync();

                var dto = new ThongBaoChiTietDTO
                {
                    Id = t.Id,
                    TieuDe = t.TieuDe,
                    NoiDung = t.NoiDung,
                    IdLoaiThongBao = t.IdLoaiThongBao,
                    TenLoai = t.IdLoaiThongBaoNavigation?.TenLoai,
                    MaMauLoai = t.IdLoaiThongBaoNavigation?.MaMau,
                    MucDoUuTien = t.MucDoUuTien,
                    DoiTuongNhan = t.DoiTuongNhan,
                    GhimThongBao = t.GhimThongBao,
                    NgayDang = t.NgayDang,
                    NgayHetHan = t.NgayHetHan,
                    TrangThai = t.TrangThai,
                    DaHetHan = t.NgayHetHan.HasValue && t.NgayHetHan.Value < VnTime.Now,
                    NguoiTao = t.NguoiTao,
                    TenNguoiTao = t.NguoiTaoNavigation.HoVaTen,
                    NgayTao = t.NgayTao,
                    NgayCapNhat = t.NgayCapNhat,
                    SoLuotXem = soLuotXem,
                    SoNguoiNhan = canHoNhan.Count + nguoiDungNhan.Count,
                    SoTep = tepDinhKem.Count,
                    CanHoNhan = canHoNhan,
                    NguoiDungNhan = nguoiDungNhan,
                    TepDinhKem = tepDinhKem.Select(ToTepDto).ToList()
                };

                return Ok(new { success = true, message = "Lấy chi tiết thông báo thành công", data = dto });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy chi tiết thông báo {Id}", id);
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        // POST /api/thongbao
        [HttpPost]
        public async Task<IActionResult> Tao([FromBody] ThongBaoRequestDTO request)
        {
            try
            {
                var loi = await KiemTraRequestAsync(request, true);
                if (loi != null)
                    return BadRequest(new { success = false, message = loi });

                var toaNha = await _context.ToaNhas.FirstOrDefaultAsync();
                if (toaNha == null)
                    return BadRequest(new { success = false, message = "Chưa khởi tạo thông tin tòa nhà, vui lòng khởi tạo trước" });

                var idNguoiTao = await LayIdNguoiDungDangNhapAsync();
                if (idNguoiTao == null)
                    return Unauthorized(new { success = false, message = "Không xác định được người đăng nhập" });

                var now = VnTime.Now;
                var thongBao = new ThongBao
                {
                    IdToaNha = toaNha.Id,
                    IdLoaiThongBao = request.IdLoaiThongBao,
                    TieuDe = request.TieuDe.Trim(),
                    NoiDung = request.NoiDung.Trim(),
                    MucDoUuTien = request.MucDoUuTien,
                    DoiTuongNhan = request.DoiTuongNhan,
                    GhimThongBao = request.GhimThongBao,
                    NgayDang = request.TrangThai == 1 ? now : null,
                    NgayHetHan = ChuanHoaHetHan(request.NgayHetHan),
                    TrangThai = request.TrangThai,
                    NguoiTao = idNguoiTao.Value,
                    NgayTao = now
                };

                foreach (var dt in TaoDoiTuongNhan(request))
                    thongBao.DoiTuongNhanThongBaos.Add(dt);

                _context.ThongBaos.Add(thongBao);
                await _context.SaveChangesAsync();

                // Ghi nhật ký
                _context.NhatKyHeThongs.Add(new NhatKyHeThong
                {
                    IdNguoiDung = idNguoiTao.Value,
                    HanhDong = "Thêm mới",
                    TenDoiTuong = "ThongBao",
                    IdDoiTuong = thongBao.Id,
                    MoTa = $"Đăng thông báo mới: '{thongBao.TieuDe}'",
                    NgayTao = VnTime.Now
                });
                await _context.SaveChangesAsync();

                return Ok(new { success = true, message = "Tạo thông báo thành công", data = new { id = thongBao.Id } });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tạo thông báo");
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống khi tạo thông báo" });
            }
        }

        // PUT /api/thongbao/{id}
        [HttpPut("{id:int}")]
        public async Task<IActionResult> CapNhat(int id, [FromBody] ThongBaoRequestDTO request)
        {
            try
            {
                var thongBao = await _context.ThongBaos
                    .Include(t => t.DoiTuongNhanThongBaos)
                    .FirstOrDefaultAsync(t => t.Id == id);

                if (thongBao == null)
                    return NotFound(new { success = false, message = "Không tìm thấy thông báo" });

                // Chỉ kiểm tra ngày hết hạn khi người dùng đổi sang ngày khác
                var doiNgayHetHan = !(thongBao.NgayHetHan.HasValue && request.NgayHetHan.HasValue
                                      && thongBao.NgayHetHan.Value.Date == request.NgayHetHan.Value.Date);

                var loi = await KiemTraRequestAsync(request, doiNgayHetHan);
                if (loi != null)
                    return BadRequest(new { success = false, message = loi });

                var now = VnTime.Now;

                thongBao.IdLoaiThongBao = request.IdLoaiThongBao;
                thongBao.TieuDe = request.TieuDe.Trim();
                thongBao.NoiDung = request.NoiDung.Trim();
                thongBao.MucDoUuTien = request.MucDoUuTien;
                thongBao.DoiTuongNhan = request.DoiTuongNhan;
                thongBao.GhimThongBao = request.GhimThongBao;
                thongBao.NgayHetHan = ChuanHoaHetHan(request.NgayHetHan);
                thongBao.TrangThai = request.TrangThai;

                if (request.TrangThai == 0) thongBao.NgayDang = null;
                else if (request.TrangThai == 1 && thongBao.NgayDang == null) thongBao.NgayDang = now;

                thongBao.NgayCapNhat = now;

                // Thay toàn bộ danh sách đối tượng nhận
                _context.DoiTuongNhanThongBaos.RemoveRange(thongBao.DoiTuongNhanThongBaos.ToList());
                foreach (var dt in TaoDoiTuongNhan(request))
                {
                    dt.IdThongBao = thongBao.Id;
                    _context.DoiTuongNhanThongBaos.Add(dt);
                }

                await _context.SaveChangesAsync();

                // Ghi nhật ký
                var idAdminCn = await LayIdNguoiDungDangNhapAsync();
                if (idAdminCn.HasValue)
                {
                    _context.NhatKyHeThongs.Add(new NhatKyHeThong
                    {
                        IdNguoiDung = idAdminCn.Value,
                        HanhDong = "Cập nhật",
                        TenDoiTuong = "ThongBao",
                        IdDoiTuong = thongBao.Id,
                        MoTa = $"Cập nhật thông báo: '{thongBao.TieuDe}'",
                        NgayTao = VnTime.Now
                    });
                    await _context.SaveChangesAsync();
                }

                return Ok(new { success = true, message = "Cập nhật thông báo thành công", data = new { id = thongBao.Id } });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi cập nhật thông báo {Id}", id);
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống khi cập nhật" });
            }
        }

        // POST /api/thongbao/{id}/trang-thai   body: { "trangThai": 0|1|2 }
        [HttpPost("{id:int}/trang-thai")]
        public async Task<IActionResult> DoiTrangThai(int id, [FromBody] DoiTrangThaiThongBaoRequest request)
        {
            try
            {
                var thongBao = await _context.ThongBaos.FirstOrDefaultAsync(t => t.Id == id);
                if (thongBao == null)
                    return NotFound(new { success = false, message = "Không tìm thấy thông báo" });

                thongBao.TrangThai = request.TrangThai;
                if (request.TrangThai == 1 && thongBao.NgayDang == null) thongBao.NgayDang = VnTime.Now;
                if (request.TrangThai == 0) thongBao.NgayDang = null;
                thongBao.NgayCapNhat = VnTime.Now;

                await _context.SaveChangesAsync();
                return Ok(new { success = true, message = "Cập nhật trạng thái thành công" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi đổi trạng thái thông báo {Id}", id);
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        // POST /api/thongbao/{id}/ghim  (bật/tắt ghim)
        [HttpPost("{id:int}/ghim")]
        public async Task<IActionResult> Ghim(int id)
        {
            try
            {
                var thongBao = await _context.ThongBaos.FirstOrDefaultAsync(t => t.Id == id);
                if (thongBao == null)
                    return NotFound(new { success = false, message = "Không tìm thấy thông báo" });

                thongBao.GhimThongBao = !thongBao.GhimThongBao;
                thongBao.NgayCapNhat = VnTime.Now;

                await _context.SaveChangesAsync();

                return Ok(new
                {
                    success = true,
                    message = thongBao.GhimThongBao ? "Đã ghim thông báo" : "Đã bỏ ghim thông báo",
                    data = new { ghimThongBao = thongBao.GhimThongBao }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi ghim thông báo {Id}", id);
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        // POST /api/thongbao/{id}/tep   (multipart/form-data, field: files)
        [HttpPost("{id:int}/tep")]
        [RequestSizeLimit(110_000_000)]
        [RequestFormLimits(MultipartBodyLengthLimit = 110_000_000)]
        public async Task<IActionResult> UploadTep(int id, [FromForm] List<IFormFile> files)
        {
            try
            {
                var thongBao = await _context.ThongBaos.FirstOrDefaultAsync(t => t.Id == id);
                if (thongBao == null)
                    return NotFound(new { success = false, message = "Không tìm thấy thông báo" });

                if (files == null || files.Count == 0)
                    return BadRequest(new { success = false, message = "Vui lòng chọn tệp đính kèm" });

                var daCo = await _context.TepDinhKemThongBaos.CountAsync(x => x.IdThongBao == id);
                if (daCo + files.Count > SoTepToiDa)
                    return BadRequest(new { success = false, message = $"Mỗi thông báo chỉ được đính kèm tối đa {SoTepToiDa} tệp" });

                var daLuu = new List<TepDinhKemThongBao>();
                var physicalPaths = new List<string>();

                foreach (var f in files)
                {
                    var result = await FileSecurityHelper.LuuFileAnToanAsync(
                        f,
                        _env.ContentRootPath,
                        "thongbao",
                        FileSecurityHelper.AllowedOfficeAndMediaExtensions,
                        DungLuongToiDa);

                    if (!result.IsValid)
                    {
                        foreach (var path in physicalPaths)
                        {
                            try { if (System.IO.File.Exists(path)) System.IO.File.Delete(path); } catch { }
                        }
                        return BadRequest(new { success = false, message = $"Tệp \"{f.FileName}\": {result.ErrorMessage}" });
                    }

                    physicalPaths.Add(result.PhysicalPath!);

                    var tenGoc = Path.GetFileName(f.FileName);
                    if (tenGoc.Length > 250) tenGoc = tenGoc[^250..];

                    daLuu.Add(new TepDinhKemThongBao
                    {
                        IdThongBao = id,
                        TenTep = tenGoc,
                        DuongDanTep = result.RelativeUrl!,
                        DungLuong = f.Length,
                        LoaiTep = string.IsNullOrWhiteSpace(f.ContentType) ? null : (f.ContentType.Length > 100 ? f.ContentType[..100] : f.ContentType)
                    });
                }

                _context.TepDinhKemThongBaos.AddRange(daLuu);
                thongBao.NgayCapNhat = VnTime.Now;
                await _context.SaveChangesAsync();

                return Ok(new
                {
                    success = true,
                    message = "Tải tệp đính kèm thành công",
                    data = daLuu.Select(ToTepDto).ToList()
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tải tệp đính kèm cho thông báo {Id}", id);
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống khi tải tệp" });
            }
        }

        // DELETE /api/thongbao/tep/{tepId}
        [HttpDelete("tep/{tepId:int}")]
        public async Task<IActionResult> XoaTep(int tepId)
        {
            try
            {
                var tep = await _context.TepDinhKemThongBaos.FirstOrDefaultAsync(x => x.Id == tepId);
                if (tep == null)
                    return NotFound(new { success = false, message = "Không tìm thấy tệp đính kèm" });

                var duongDan = tep.DuongDanTep;
                _context.TepDinhKemThongBaos.Remove(tep);
                await _context.SaveChangesAsync();
                XoaFileVatLy(duongDan);

                return Ok(new { success = true, message = "Đã xóa tệp đính kèm" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xóa tệp đính kèm {Id}", tepId);
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        // DELETE /api/thongbao/{id}
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Xoa(int id)
        {
            try
            {
                var thongBao = await _context.ThongBaos
                    .Include(t => t.DaXemThongBaos)
                    .Include(t => t.DoiTuongNhanThongBaos)
                    .Include(t => t.TepDinhKemThongBaos)
                    .FirstOrDefaultAsync(t => t.Id == id);

                if (thongBao == null)
                    return NotFound(new { success = false, message = "Không tìm thấy thông báo" });

                var tieuDe = thongBao.TieuDe;
                var duongDanTep = thongBao.TepDinhKemThongBaos.Select(x => x.DuongDanTep).ToList();

                _context.DaXemThongBaos.RemoveRange(thongBao.DaXemThongBaos);
                _context.DoiTuongNhanThongBaos.RemoveRange(thongBao.DoiTuongNhanThongBaos);
                _context.TepDinhKemThongBaos.RemoveRange(thongBao.TepDinhKemThongBaos);
                _context.ThongBaos.Remove(thongBao);

                // Ghi nhật ký hệ thống
                var idNguoiDung = await LayIdNguoiDungDangNhapAsync();
                if (idNguoiDung.HasValue)
                {
                    _context.NhatKyHeThongs.Add(new NhatKyHeThong
                    {
                        IdNguoiDung = idNguoiDung.Value,
                        HanhDong = "Xóa",
                        TenDoiTuong = "ThongBao",
                        IdDoiTuong = id,
                        MoTa = $"Xóa thông báo: {tieuDe}",
                        NgayTao = VnTime.Now
                    });
                }

                await _context.SaveChangesAsync();
                foreach (var dd in duongDanTep) XoaFileVatLy(dd);

                return Ok(new { success = true, message = "Xóa thông báo thành công" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xóa thông báo {Id}", id);
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống khi xóa" });
            }
        }
    }
}