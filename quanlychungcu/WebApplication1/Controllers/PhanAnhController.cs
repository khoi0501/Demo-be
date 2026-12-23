using WebApplication1.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.DTOs.QuanLyPhanAnh;
using WebApplication1.Models;
using WebApplication1.Services;

namespace WebApplication1.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize] // Cư dân đã đăng nhập; các action của admin có thêm Roles = "Admin"
    public class PhanAnhController : ControllerBase
    {
        private readonly QuanLyChungCuContext _context;
        private readonly ILogger<PhanAnhController> _logger;
        private readonly IWebHostEnvironment _env;

        private static readonly string[] DuoiAnh = [".jpg", ".jpeg", ".png", ".webp"];
        private static readonly string[] DuoiTep = [".pdf", ".doc", ".docx", ".xls", ".xlsx", ".txt"];
        private const long DungLuongAnhToiDa = 5 * 1024 * 1024;   // 5MB / ảnh
        private const long DungLuongTepToiDa = 10 * 1024 * 1024;  // 10MB / tệp
        private const int SoAnhToiDa = 5;
        private const int SoTepToiDa = 5;

        private static readonly string[] LoaiMacDinh =
            ["Cơ sở vật chất", "An ninh trật tự", "Vệ sinh môi trường", "Tiếng ồn", "Khác"];

        private static readonly string[] NhanTrangThai =
            ["Mới", "Tiếp nhận", "Đang xử lý", "Hoàn thành", "Đã hủy"];

        public PhanAnhController(QuanLyChungCuContext context, ILogger<PhanAnhController> logger, IWebHostEnvironment env)
        {
            _context = context;
            _logger = logger;
            _env = env;
        }

        // ---------- Helpers ----------

        private Task<int?> LayIdNguoiDungAsync() => User.LayIdNguoiDungAsync(_context);

        private IQueryable<PhanAnh> TruyVan() => _context.PhanAnhs
            .Include(p => p.IdLoaiPhanAnhNavigation)
            .Include(p => p.IdNguoiDungNavigation)
                .ThenInclude(u => u.CanHoCuDans.Where(c => c.TrangThaiHoatDong))
                    .ThenInclude(c => c.IdCanHoNavigation)
            .Include(p => p.IdCanHoNavigation)
            .Include(p => p.TepDinhKemPhanAnhs)
            .Include(p => p.LichSuXuLyPhanAnhs).ThenInclude(l => l.IdNguoiDungNavigation)
            .AsSplitQuery();

        private PhanAnhDTO ToDto(PhanAnh p, bool anGhiChuNoiBo)
        {
            var baseUrl = $"{Request.Scheme}://{Request.Host}";

            TepDinhKemPhanAnhDTO MapTep(TepDinhKemPhanAnh t) => new()
            {
                Id = t.Id.ToString(),
                Name = t.TenTep,
                Url = t.DuongDanTep.StartsWith("http", StringComparison.OrdinalIgnoreCase)
                    ? t.DuongDanTep
                    : baseUrl + t.DuongDanTep,
                Size = 0,
                Type = t.LoaiTep ?? ""
            };

            var teps = p.TepDinhKemPhanAnhs.OrderBy(t => t.Id).ToList();
            var lichSu = p.LichSuXuLyPhanAnhs.OrderBy(l => l.NgayTao).ThenBy(l => l.Id).ToList();

            return new PhanAnhDTO
            {
                Id = p.Id.ToString(),
                Code = p.MaPhieu,
                Category = p.IdLoaiPhanAnhNavigation?.TenLoai ?? "Khác",
                Title = p.TieuDe,
                Content = p.NoiDung,
                Location = p.ViTri ?? "",
                Status = p.TrangThai,
                Images = teps.Where(t => (t.LoaiTep ?? "").StartsWith("image/")).Select(MapTep).ToList(),
                Attachments = teps.Where(t => !(t.LoaiTep ?? "").StartsWith("image/")).Select(MapTep).ToList(),
                StatusHistory = lichSu
                    .Where(l => !l.GhiChuNoiBo && l.TrangThaiMoi != null)
                    .Select(l => new TrangThaiPhanAnhDTO
                    {
                        Status = l.TrangThaiMoi!.Value,
                        Note = l.NoiDungGhiChu ?? "",
                        Person = l.IdNguoiDungNavigation?.HoVaTen ?? "",
                        Date = l.NgayTao
                    }).ToList(),
                AdminNotes = anGhiChuNoiBo
                    ? new List<GhiChuPhanAnhDTO>()
                    : lichSu.Where(l => l.GhiChuNoiBo).Select(l => new GhiChuPhanAnhDTO
                    {
                        Id = l.Id.ToString(),
                        Content = l.NoiDungGhiChu ?? "",
                        Author = l.IdNguoiDungNavigation?.HoVaTen ?? "",
                        AuthorId = l.IdNguoiDung.ToString(),
                        CreatedAt = l.NgayTao
                    }).ToList(),
                Pinned = p.MucDoUuTien >= 2, // Bảng không có cột ghim → dùng MucDoUuTien = 2 làm "ghim"
                ResidentId = p.IdNguoiDung.ToString(),
                ResidentName = p.IdNguoiDungNavigation?.HoVaTen ?? "",
                ResidentApartment = p.IdCanHoNavigation?.MaCanHo
                    ?? p.IdNguoiDungNavigation?.CanHoCuDans
                        .OrderByDescending(c => c.LaNguoiDaiDien)
                        .Select(c => c.IdCanHoNavigation?.MaCanHo)
                        .FirstOrDefault(m => !string.IsNullOrEmpty(m))
                    ?? "",
                CreatedAt = p.NgayTao,
                UpdatedAt = p.NgayCapNhat ?? p.NgayTao,
                CompletedAt = p.NgayHoanThanh
            };
        }

        private async Task<LoaiPhanAnh> TimHoacTaoLoaiAsync(string tenLoai)
        {
            var loai = await _context.LoaiPhanAnhs.FirstOrDefaultAsync(l => l.TenLoai == tenLoai);
            if (loai != null) return loai;

            loai = new LoaiPhanAnh { TenLoai = tenLoai, TrangThaiHoatDong = true };
            _context.LoaiPhanAnhs.Add(loai);
            await _context.SaveChangesAsync();
            return loai;
        }

        private async Task<(string ten, string duongDan)> LuuTepAsync(IFormFile file, List<string> daLuu, string[] allowedExts, long maxBytes)
        {
            var result = await FileSecurityHelper.LuuFileAnToanAsync(
                file,
                _env.ContentRootPath,
                "phananh",
                allowedExts,
                maxBytes);

            if (!result.IsValid)
                throw new InvalidOperationException(result.ErrorMessage);

            daLuu.Add(result.PhysicalPath!);
            return (result.SafeFileName!, result.RelativeUrl!);
        }

        private void XoaFileVatLy(string duongDan)
        {
            try
            {
                var ten = Path.GetFileName(duongDan); // chặn path traversal
                var full = Path.Combine(_env.ContentRootPath, "uploads", "phananh", ten);
                if (System.IO.File.Exists(full)) System.IO.File.Delete(full);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Không xóa được file phản ánh {DuongDan}", duongDan);
            }
        }

        private static bool ChuyenHopLe(byte tu, int den) => (tu, den) switch
        {
            (0, 1) or (1, 2) or (2, 3) => true,
            _ => false
        };

        // =====================================================================
        //                              CƯ DÂN
        // =====================================================================

        // GET /api/phananh/loai
        [HttpGet("loai")]
        public async Task<IActionResult> LayDanhSachLoai()
        {
            try
            {
                if (!await _context.LoaiPhanAnhs.AnyAsync())
                {
                    _context.LoaiPhanAnhs.AddRange(LoaiMacDinh.Select(t => new LoaiPhanAnh { TenLoai = t, TrangThaiHoatDong = true }));
                    await _context.SaveChangesAsync();
                }

                var data = await _context.LoaiPhanAnhs
                    .Where(l => l.TrangThaiHoatDong)
                    .OrderBy(l => l.Id)
                    .Select(l => l.TenLoai)
                    .ToListAsync();

                return Ok(new { success = true, data });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy loại phản ánh");
                return StatusCode(500, new { success = false, message = "Lỗi hệ thống khi lấy loại phản ánh." });
            }
        }

        // GET /api/phananh/cua-toi?status=all|active|done&pageNumber=1&pageSize=50
        [HttpGet("cua-toi")]
        public async Task<IActionResult> DanhSachCuaToi([FromQuery] string status = "all", [FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 50)
        {
            try
            {
                var me = await LayIdNguoiDungAsync();
                if (me == null)
                    return Unauthorized(new { success = false, message = "Không xác định được người đăng nhập" });

                if (pageNumber < 1) pageNumber = 1;
                if (pageSize < 1 || pageSize > 100) pageSize = 50;

                var q = TruyVan().Where(p => p.IdNguoiDung == me.Value);
                if (status == "active") q = q.Where(p => p.TrangThai < 3);
                else if (status == "done") q = q.Where(p => p.TrangThai >= 3);

                var total = await q.CountAsync();
                var items = await q.OrderByDescending(p => p.NgayTao)
                    .Skip((pageNumber - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                return Ok(new
                {
                    success = true,
                    items = items.Select(p => ToDto(p, anGhiChuNoiBo: true)),
                    total,
                    page = pageNumber,
                    pageSize
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách phản ánh của cư dân");
                return StatusCode(500, new { success = false, message = "Lỗi hệ thống khi lấy danh sách phản ánh." });
            }
        }

        // GET /api/phananh/cua-toi/5
        [HttpGet("cua-toi/{id:int}")]
        public async Task<IActionResult> ChiTietCuaToi(int id)
        {
            try
            {
                var me = await LayIdNguoiDungAsync();
                if (me == null)
                    return Unauthorized(new { success = false, message = "Không xác định được người đăng nhập" });

                var pa = await TruyVan().FirstOrDefaultAsync(p => p.Id == id && p.IdNguoiDung == me.Value);
                if (pa == null)
                    return NotFound(new { success = false, message = "Không tìm thấy phản ánh" });

                return Ok(new { success = true, data = ToDto(pa, anGhiChuNoiBo: true) });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy chi tiết phản ánh {Id}", id);
                return StatusCode(500, new { success = false, message = "Lỗi hệ thống khi lấy chi tiết phản ánh." });
            }
        }

        // POST /api/phananh  (multipart/form-data)
        [HttpPost]
        [RequestFormLimits(MultipartBodyLengthLimit = 60_000_000)]
        [RequestSizeLimit(60_000_000)]
        public async Task<IActionResult> Tao([FromForm] TaoPhanAnhForm form)
        {
            var daLuu = new List<string>(); // để xóa file nếu lỗi giữa chừng
            try
            {
                var me = await LayIdNguoiDungAsync();
                if (me == null)
                    return Unauthorized(new { success = false, message = "Không xác định được người đăng nhập" });

                var tenLoai = (form.Category ?? "").Trim();
                var tieuDe = (form.Title ?? "").Trim();
                var noiDung = (form.Content ?? "").Trim();
                var viTri = (form.Location ?? "").Trim();

                if (tenLoai == "" || tieuDe == "" || noiDung == "" || viTri == "")
                    return BadRequest(new { success = false, message = "Vui lòng điền đầy đủ thông tin bắt buộc." });
                if (tieuDe.Length > 250)
                    return BadRequest(new { success = false, message = "Tiêu đề tối đa 250 ký tự." });
                if (viTri.Length > 200)
                    return BadRequest(new { success = false, message = "Vị trí tối đa 200 ký tự." });
                if (tenLoai.Length > 100)
                    return BadRequest(new { success = false, message = "Loại phản ánh không hợp lệ." });

                var images = form.Images ?? new List<IFormFile>();
                var attachments = form.Attachments ?? new List<IFormFile>();

                if (images.Count > SoAnhToiDa)
                    return BadRequest(new { success = false, message = $"Chỉ được tải lên tối đa {SoAnhToiDa} ảnh." });
                if (attachments.Count > SoTepToiDa)
                    return BadRequest(new { success = false, message = $"Chỉ được đính kèm tối đa {SoTepToiDa} tệp." });

                foreach (var f in images)
                {
                    var ext = Path.GetExtension(f.FileName).ToLowerInvariant();
                    if (!DuoiAnh.Contains(ext))
                        return BadRequest(new { success = false, message = "Ảnh chỉ chấp nhận JPG, PNG, WEBP." });
                    if (f.Length == 0 || f.Length > DungLuongAnhToiDa)
                        return BadRequest(new { success = false, message = "Mỗi ảnh không được vượt quá 5MB." });
                }
                foreach (var f in attachments)
                {
                    var ext = Path.GetExtension(f.FileName).ToLowerInvariant();
                    if (!DuoiTep.Contains(ext))
                        return BadRequest(new { success = false, message = "Tệp đính kèm chỉ chấp nhận PDF, Word, Excel, TXT." });
                    if (f.Length == 0 || f.Length > DungLuongTepToiDa)
                        return BadRequest(new { success = false, message = "Mỗi tệp không được vượt quá 10MB." });
                }

                // Xác định căn hộ + tòa nhà của cư dân
                var canHoCuDan = await _context.CanHoCuDans
                    .Include(c => c.IdCanHoNavigation)
                    .Where(c => c.IdNguoiDung == me.Value && c.TrangThaiHoatDong)
                    .OrderByDescending(c => c.LaNguoiDaiDien).ThenBy(c => c.Id)
                    .FirstOrDefaultAsync();

                int idToaNha;
                int? idCanHo;
                if (canHoCuDan != null)
                {
                    idToaNha = canHoCuDan.IdCanHoNavigation.IdToaNha;
                    idCanHo = canHoCuDan.IdCanHo;
                }
                else
                {
                    var toaNha = await _context.ToaNhas.OrderBy(t => t.Id).FirstOrDefaultAsync();
                    if (toaNha == null)
                        return BadRequest(new { success = false, message = "Hệ thống chưa có thông tin tòa nhà." });
                    idToaNha = toaNha.Id;
                    idCanHo = null;
                }

                var loai = await TimHoacTaoLoaiAsync(tenLoai);

                await using var tran = await _context.Database.BeginTransactionAsync();
                var now = VnTime.Now;

                var pa = new PhanAnh
                {
                    MaPhieu = "TMP" + Guid.NewGuid().ToString("N")[..20], // mã tạm, đổi sau khi có Id
                    IdToaNha = idToaNha,
                    IdCanHo = idCanHo,
                    IdNguoiDung = me.Value,
                    IdLoaiPhanAnh = loai.Id,
                    LoaiPhieu = 0,
                    TieuDe = tieuDe,
                    NoiDung = noiDung,
                    ViTri = viTri,
                    MucDoUuTien = 0,
                    TrangThai = 0,
                    NgayTao = now,
                    NgayCapNhat = now
                };
                _context.PhanAnhs.Add(pa);
                await _context.SaveChangesAsync();

                pa.MaPhieu = $"PA-{now.Year}-{pa.Id:D6}";

                _context.LichSuXuLyPhanAnhs.Add(new LichSuXuLyPhanAnh
                {
                    IdPhanAnh = pa.Id,
                    IdNguoiDung = me.Value,
                    TrangThaiCu = null,
                    TrangThaiMoi = 0,
                    NoiDungGhiChu = "Tạo mới phản ánh",
                    GhiChuNoiBo = false,
                    NgayTao = now
                });

                foreach (var f in images)
                {
                    var (_, duongDan) = await LuuTepAsync(f, daLuu, FileSecurityHelper.AllowedImageExtensions, DungLuongAnhToiDa);
                    var ext = Path.GetExtension(f.FileName).ToLowerInvariant();
                    _context.TepDinhKemPhanAnhs.Add(new TepDinhKemPhanAnh
                    {
                        IdPhanAnh = pa.Id,
                        TenTep = Path.GetFileName(f.FileName).Length > 250 ? Path.GetFileName(f.FileName)[..250] : Path.GetFileName(f.FileName),
                        DuongDanTep = duongDan,
                        LoaiTep = "image/" + (ext == ".jpg" ? "jpeg" : ext.TrimStart('.')),
                        NgayTaiLen = now
                    });
                }
                foreach (var f in attachments)
                {
                    var (_, duongDan) = await LuuTepAsync(f, daLuu, FileSecurityHelper.AllowedOfficeAndMediaExtensions, DungLuongTepToiDa);
                    _context.TepDinhKemPhanAnhs.Add(new TepDinhKemPhanAnh
                    {
                        IdPhanAnh = pa.Id,
                        TenTep = Path.GetFileName(f.FileName).Length > 250 ? Path.GetFileName(f.FileName)[..250] : Path.GetFileName(f.FileName),
                        DuongDanTep = duongDan,
                        LoaiTep = string.IsNullOrWhiteSpace(f.ContentType) ? "application/octet-stream" : f.ContentType,
                        NgayTaiLen = now
                    });
                }

                await _context.SaveChangesAsync();
                await tran.CommitAsync();

                var saved = await TruyVan().FirstAsync(p => p.Id == pa.Id);
                return Ok(new { success = true, data = ToDto(saved, anGhiChuNoiBo: true) });
            }
            catch (InvalidOperationException ex)
            {
                foreach (var path in daLuu)
                {
                    try { if (System.IO.File.Exists(path)) System.IO.File.Delete(path); } catch { /* bỏ qua */ }
                }
                return BadRequest(new { success = false, message = ex.Message });
            }
            catch (Exception ex)
            {
                foreach (var path in daLuu)
                {
                    try { if (System.IO.File.Exists(path)) System.IO.File.Delete(path); } catch { /* bỏ qua */ }
                }
                _logger.LogError(ex, "Lỗi khi tạo phản ánh");
                return StatusCode(500, new { success = false, message = "Lỗi hệ thống khi tạo phản ánh." });
            }
        }

        // POST /api/phananh/5/huy
        [HttpPost("{id:int}/huy")]
        public async Task<IActionResult> Huy(int id)
        {
            try
            {
                var me = await LayIdNguoiDungAsync();
                if (me == null)
                    return Unauthorized(new { success = false, message = "Không xác định được người đăng nhập" });

                var pa = await _context.PhanAnhs.FirstOrDefaultAsync(p => p.Id == id && p.IdNguoiDung == me.Value);
                if (pa == null)
                    return NotFound(new { success = false, message = "Không tìm thấy phản ánh" });
                if (pa.TrangThai != 0)
                    return BadRequest(new { success = false, message = "Chỉ có thể hủy phản ánh ở trạng thái \"Mới\"" });

                var now = VnTime.Now;
                _context.LichSuXuLyPhanAnhs.Add(new LichSuXuLyPhanAnh
                {
                    IdPhanAnh = pa.Id,
                    IdNguoiDung = me.Value,
                    TrangThaiCu = pa.TrangThai,
                    TrangThaiMoi = 4,
                    NoiDungGhiChu = "Cư dân hủy phản ánh",
                    GhiChuNoiBo = false,
                    NgayTao = now
                });
                pa.TrangThai = 4;
                pa.NgayCapNhat = now;

                await _context.SaveChangesAsync();
                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi hủy phản ánh {Id}", id);
                return StatusCode(500, new { success = false, message = "Lỗi hệ thống khi hủy phản ánh." });
            }
        }

        // =====================================================================
        //                               ADMIN
        // =====================================================================

        // GET /api/phananh/quan-tri?keyword=&status=&category=&dateFrom=&dateTo=&pageNumber=1&pageSize=10
        [HttpGet("quan-tri")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DanhSachQuanTri(
            [FromQuery] string? keyword,
            [FromQuery] int? status,
            [FromQuery] string? category,
            [FromQuery] DateTime? dateFrom,
            [FromQuery] DateTime? dateTo,
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10)
        {
            try
            {
                if (pageNumber < 1) pageNumber = 1;
                if (pageSize < 1 || pageSize > 100) pageSize = 10;

                var q = TruyVan();

                if (!string.IsNullOrWhiteSpace(keyword))
                {
                    var kw = keyword.Trim();
                    q = q.Where(p => p.TieuDe.Contains(kw) || p.NoiDung.Contains(kw)
                        || p.MaPhieu.Contains(kw) || p.IdNguoiDungNavigation.HoVaTen.Contains(kw));
                }
                if (status.HasValue)
                {
                    var s = (byte)status.Value;
                    q = q.Where(p => p.TrangThai == s);
                }
                if (!string.IsNullOrWhiteSpace(category))
                    q = q.Where(p => p.IdLoaiPhanAnhNavigation != null && p.IdLoaiPhanAnhNavigation.TenLoai == category);
                if (dateFrom.HasValue)
                {
                    var tu = dateFrom.Value.Date;
                    q = q.Where(p => p.NgayTao >= tu);
                }
                if (dateTo.HasValue)
                {
                    var den = dateTo.Value.Date.AddDays(1); // gồm cả ngày kết thúc
                    q = q.Where(p => p.NgayTao < den);
                }

                var total = await q.CountAsync();
                var items = await q
                    .OrderByDescending(p => p.MucDoUuTien >= 2) // phản ánh ghim lên đầu
                    .ThenByDescending(p => p.NgayTao)
                    .Skip((pageNumber - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                return Ok(new
                {
                    success = true,
                    items = items.Select(p => ToDto(p, anGhiChuNoiBo: false)),
                    total,
                    page = pageNumber,
                    pageSize
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách phản ánh (admin)");
                return StatusCode(500, new { success = false, message = "Lỗi hệ thống khi lấy danh sách phản ánh." });
            }
        }

        // GET /api/phananh/quan-tri/5
        [HttpGet("quan-tri/{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ChiTietQuanTri(int id)
        {
            try
            {
                var pa = await TruyVan().FirstOrDefaultAsync(p => p.Id == id);
                if (pa == null)
                    return NotFound(new { success = false, message = "Không tìm thấy phản ánh" });

                return Ok(new { success = true, data = ToDto(pa, anGhiChuNoiBo: false) });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy chi tiết phản ánh {Id} (admin)", id);
                return StatusCode(500, new { success = false, message = "Lỗi hệ thống khi lấy chi tiết phản ánh." });
            }
        }

        // POST /api/phananh/quan-tri/5/trang-thai   { status, note }
        [HttpPost("quan-tri/{id:int}/trang-thai")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DoiTrangThai(int id, [FromBody] DoiTrangThaiPhanAnhRequest req)
        {
            try
            {
                var admin = await LayIdNguoiDungAsync();
                if (admin == null)
                    return Unauthorized(new { success = false, message = "Không xác định được người đăng nhập" });

                var pa = await _context.PhanAnhs.FirstOrDefaultAsync(p => p.Id == id);
                if (pa == null)
                    return NotFound(new { success = false, message = "Không tìm thấy phản ánh" });

                if (!ChuyenHopLe(pa.TrangThai, req.Status))
                {
                    var tu = pa.TrangThai < NhanTrangThai.Length ? NhanTrangThai[pa.TrangThai] : "Không rõ";
                    var den = req.Status >= 0 && req.Status < NhanTrangThai.Length ? NhanTrangThai[req.Status] : "Không rõ";
                    return BadRequest(new { success = false, message = $"Không thể chuyển từ {tu} sang {den}" });
                }

                var now = VnTime.Now;
                var ghiChu = string.IsNullOrWhiteSpace(req.Note) ? null : req.Note.Trim();

                _context.LichSuXuLyPhanAnhs.Add(new LichSuXuLyPhanAnh
                {
                    IdPhanAnh = pa.Id,
                    IdNguoiDung = admin.Value,
                    TrangThaiCu = pa.TrangThai,
                    TrangThaiMoi = (byte)req.Status,
                    NoiDungGhiChu = ghiChu,
                    GhiChuNoiBo = false,
                    NgayTao = now
                });

                pa.TrangThai = (byte)req.Status;
                pa.NgayCapNhat = now;
                if (req.Status == 1 && pa.NguoiDuocGiao == null) pa.NguoiDuocGiao = admin.Value;
                if (req.Status == 3) pa.NgayHoanThanh = now;
                if (ghiChu != null) pa.GhiChuXuLy = ghiChu;

                await _context.SaveChangesAsync();

                // Ghi nhật ký
                var tenTrangThai = req.Status >= 0 && req.Status < NhanTrangThai.Length ? NhanTrangThai[req.Status] : "Không rõ";
                _context.NhatKyHeThongs.Add(new NhatKyHeThong
                {
                    IdNguoiDung = admin.Value,
                    HanhDong = "Cập nhật",
                    TenDoiTuong = "PhanAnh",
                    IdDoiTuong = pa.Id,
                    MoTa = $"Cập nhật trạng thái phản ánh #{pa.Id} sang: {tenTrangThai}",
                    NgayTao = VnTime.Now
                });
                await _context.SaveChangesAsync();

                var saved = await TruyVan().FirstAsync(p => p.Id == id);
                return Ok(new { success = true, data = ToDto(saved, anGhiChuNoiBo: false) });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi đổi trạng thái phản ánh {Id}", id);
                return StatusCode(500, new { success = false, message = "Lỗi hệ thống khi cập nhật trạng thái." });
            }
        }

        // POST /api/phananh/quan-tri/5/ghi-chu   { content }
        [HttpPost("quan-tri/{id:int}/ghi-chu")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ThemGhiChu(int id, [FromBody] GhiChuPhanAnhRequest req)
        {
            try
            {
                var noiDung = (req.Content ?? "").Trim();
                if (noiDung == "")
                    return BadRequest(new { success = false, message = "Nội dung ghi chú không được để trống." });

                var admin = await LayIdNguoiDungAsync();
                if (admin == null)
                    return Unauthorized(new { success = false, message = "Không xác định được người đăng nhập" });

                var pa = await _context.PhanAnhs.FirstOrDefaultAsync(p => p.Id == id);
                if (pa == null)
                    return NotFound(new { success = false, message = "Không tìm thấy phản ánh" });

                var now = VnTime.Now;
                var ghiChu = new LichSuXuLyPhanAnh
                {
                    IdPhanAnh = pa.Id,
                    IdNguoiDung = admin.Value,
                    TrangThaiCu = null,
                    TrangThaiMoi = null,
                    NoiDungGhiChu = noiDung,
                    GhiChuNoiBo = true,
                    NgayTao = now
                };
                _context.LichSuXuLyPhanAnhs.Add(ghiChu);
                pa.NgayCapNhat = now;
                await _context.SaveChangesAsync();

                var ten = await _context.NguoiDungs.Where(n => n.Id == admin.Value).Select(n => n.HoVaTen).FirstOrDefaultAsync();

                return Ok(new
                {
                    success = true,
                    data = new GhiChuPhanAnhDTO
                    {
                        Id = ghiChu.Id.ToString(),
                        Content = noiDung,
                        Author = ten ?? "Quản trị viên",
                        AuthorId = admin.Value.ToString(),
                        CreatedAt = now
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi thêm ghi chú phản ánh {Id}", id);
                return StatusCode(500, new { success = false, message = "Lỗi hệ thống khi thêm ghi chú." });
            }
        }

        // POST /api/phananh/quan-tri/5/ghim
        [HttpPost("quan-tri/{id:int}/ghim")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Ghim(int id)
        {
            try
            {
                var pa = await _context.PhanAnhs.FirstOrDefaultAsync(p => p.Id == id);
                if (pa == null)
                    return NotFound(new { success = false, message = "Không tìm thấy phản ánh" });

                pa.MucDoUuTien = (byte)(pa.MucDoUuTien >= 2 ? 0 : 2);
                pa.NgayCapNhat = VnTime.Now;
                await _context.SaveChangesAsync();

                var saved = await TruyVan().FirstAsync(p => p.Id == id);
                return Ok(new { success = true, data = ToDto(saved, anGhiChuNoiBo: false) });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi ghim phản ánh {Id}", id);
                return StatusCode(500, new { success = false, message = "Lỗi hệ thống khi ghim phản ánh." });
            }
        }

        // DELETE /api/phananh/quan-tri/5
        [HttpDelete("quan-tri/{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Xoa(int id)
        {
            try
            {
                var pa = await _context.PhanAnhs
                    .Include(p => p.TepDinhKemPhanAnhs)
                    .Include(p => p.LichSuXuLyPhanAnhs)
                    .FirstOrDefaultAsync(p => p.Id == id);
                if (pa == null)
                    return NotFound(new { success = false, message = "Không tìm thấy phản ánh" });

                var duongDans = pa.TepDinhKemPhanAnhs.Select(t => t.DuongDanTep).ToList();

                _context.TepDinhKemPhanAnhs.RemoveRange(pa.TepDinhKemPhanAnhs);
                _context.LichSuXuLyPhanAnhs.RemoveRange(pa.LichSuXuLyPhanAnhs);
                _context.PhanAnhs.Remove(pa);
                await _context.SaveChangesAsync();

                foreach (var d in duongDans) XoaFileVatLy(d);

                // Ghi nhật ký
                var adminXoa = await LayIdNguoiDungAsync();
                if (adminXoa.HasValue)
                {
                    _context.NhatKyHeThongs.Add(new NhatKyHeThong
                    {
                        IdNguoiDung = adminXoa.Value,
                        HanhDong = "Xóa",
                        TenDoiTuong = "PhanAnh",
                        IdDoiTuong = id,
                        MoTa = $"Xóa phản ánh #{id}",
                        NgayTao = VnTime.Now
                    });
                    await _context.SaveChangesAsync();
                }

                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xóa phản ánh {Id}", id);
                return StatusCode(500, new { success = false, message = "Lỗi hệ thống khi xóa phản ánh." });
            }
        }
    }
}