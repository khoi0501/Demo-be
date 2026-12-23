using WebApplication1.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.DTOs.CongDong;
using WebApplication1.Models;
using WebApplication1.Services;

namespace WebApplication1.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize] // Cư dân đã đăng nhập; các action của admin có thêm Roles = "Admin"
    public class CongDongController : ControllerBase
    {
        private readonly QuanLyChungCuContext _context;
        private readonly ILogger<CongDongController> _logger;
        private readonly IWebHostEnvironment _env;

        // BaiViet.TrangThai
        private const byte ChoDuyet = 0;
        private const byte DaDuyet = 1;
        private const byte TuChoi = 2;

        private const byte TuongTacThich = 1; // LuotTuongTacBaiViet.LoaiTuongTac

        private static readonly string[] DuoiAnh = [".jpg", ".jpeg", ".png", ".webp"];
        private const long DungLuongAnhToiDa = 5 * 1024 * 1024; // 5MB / ảnh
        private const int SoAnhToiDa = 5;
        private const int DoDaiBinhLuanToiDa = 1000;

        private static readonly string[] LoaiMacDinh =
            [
                "Thảo luận chung",
                "Mua bán - Trao đổi",
                "Tìm đồ thất lạc",
                "Hoạt động cộng đồng",
                "Cho thuê - Ở ghép",
                "Hỏi đáp - Tư vấn",
                "Gom đơn - Mua chung",
                "Sửa chữa - Dịch vụ nhà cửa",
                "Tặng đồ miễn phí",
                "Review quán ăn & Ẩm thực",
                "Hội yêu thú cưng",
                "Thể thao & Sức khỏe",
                "Góc cha mẹ & Con cái",
                "Cảnh báo & An ninh",
                "Đi chung xe - Ghép chuyến",
                "Góp ý & Ban quản lý",
                "Cây cảnh & Không gian xanh",
                "Tiện ích & Dịch vụ nội khu",
                "Sự kiện & Giao lưu"
            ];

        public CongDongController(QuanLyChungCuContext context, ILogger<CongDongController> logger, IWebHostEnvironment env)
        {
            _context = context;
            _logger = logger;
            _env = env;
        }

        // ---------- Helpers ----------

        private Task<int?> LayIdNguoiDungAsync() => User.LayIdNguoiDungAsync(_context);

        // Tòa nhà của cư dân (theo căn hộ đang ở). Null nếu chưa gán căn hộ.
        private async Task<int?> LayIdToaNhaCuaToiAsync(int idNguoiDung)
        {
            return await _context.CanHoCuDans
                .Where(c => c.IdNguoiDung == idNguoiDung && c.TrangThaiHoatDong)
                .OrderByDescending(c => c.LaNguoiDaiDien).ThenBy(c => c.Id)
                .Select(c => (int?)c.IdCanHoNavigation.IdToaNha)
                .FirstOrDefaultAsync();
        }

        private IQueryable<BaiViet> TruyVan() => _context.BaiViets
            .Include(b => b.IdLoaiBaiVietNavigation)
            .Include(b => b.NguoiDangNavigation)
            .Include(b => b.NguoiDuyetNavigation)
            .Include(b => b.TepDinhKemBaiViets)
            .AsSplitQuery();

        // Bài đã duyệt mà cư dân được phép xem (cùng tòa nhà nếu đã có căn hộ)
        private async Task<IQueryable<BaiViet>> TruyVanBangTinAsync(int idNguoiDung)
        {
            var q = TruyVan().Where(b => b.TrangThai == DaDuyet);
            var idToaNha = await LayIdToaNhaCuaToiAsync(idNguoiDung);
            if (idToaNha != null) q = q.Where(b => b.IdToaNha == idToaNha.Value);
            return q;
        }

        private string TaoUrl(string? duongDan)
        {
            if (string.IsNullOrWhiteSpace(duongDan)) return "";
            if (duongDan.StartsWith("http", StringComparison.OrdinalIgnoreCase)) return duongDan;
            var baseUrl = $"{Request.Scheme}://{Request.Host}";
            return baseUrl + (duongDan.StartsWith('/') ? duongDan : "/" + duongDan);
        }

        private NguoiDangDTO ToNguoiDto(NguoiDung nd, string? canHo = null) => new()
        {
            Id = nd.Id,
            HoVaTen = nd.HoVaTen,
            AnhDaiDien = TaoUrl(nd.AnhDaiDien),
            CanHo = canHo
        };

        private BaiVietDTO ToDto(BaiViet b, int me, HashSet<int> daThich,
            Dictionary<int, string>? canHoTheoNguoi = null, List<BinhLuanDTO>? binhLuan = null)
        {
            string? canHo = null;
            canHoTheoNguoi?.TryGetValue(b.NguoiDang, out canHo);

            return new BaiVietDTO
            {
                Id = b.Id,
                TieuDe = b.TieuDe ?? "",
                NoiDung = b.NoiDung,
                IdLoaiBaiViet = b.IdLoaiBaiViet,
                TenLoaiBaiViet = b.IdLoaiBaiVietNavigation?.TenLoai ?? "Khác",
                NguoiDang = ToNguoiDto(b.NguoiDangNavigation, canHo),
                TrangThai = b.TrangThai,
                GhimBaiViet = b.GhimBaiViet,
                LuotXem = b.LuotXem,
                SoBinhLuan = b.SoBinhLuan,
                SoLuotTuongTac = b.SoLuotTuongTac,
                DaThich = daThich.Contains(b.Id),
                LaCuaToi = b.NguoiDang == me,
                NgayTao = b.NgayTao,
                NgayDuyet = b.NgayDuyet,
                NguoiDuyet = b.NguoiDuyetNavigation?.HoVaTen,
                TepDinhKem = b.TepDinhKemBaiViets.OrderBy(t => t.Id).Select(t => new TepDinhKemBaiVietDTO
                {
                    Id = t.Id,
                    Ten = t.TenTep ?? "",
                    Url = TaoUrl(t.DuongDanTep),
                    Loai = t.LoaiTep ?? ""
                }).ToList(),
                BinhLuan = binhLuan ?? new List<BinhLuanDTO>()
            };
        }

        private async Task<HashSet<int>> LayDanhSachDaThichAsync(int me, IEnumerable<int> idBaiViets)
        {
            var ids = idBaiViets.ToList();
            if (ids.Count == 0) return new HashSet<int>();
            var list = await _context.LuotTuongTacBaiViets
                .Where(t => t.IdNguoiDung == me && ids.Contains(t.IdBaiViet))
                .Select(t => t.IdBaiViet)
                .ToListAsync();
            return list.ToHashSet();
        }

        private async Task<Dictionary<int, string>> LayCanHoTheoNguoiAsync(IEnumerable<int> idNguoiDungs)
        {
            var ids = idNguoiDungs.Distinct().ToList();
            var rows = await _context.CanHoCuDans
                .Where(c => ids.Contains(c.IdNguoiDung) && c.TrangThaiHoatDong)
                .OrderByDescending(c => c.LaNguoiDaiDien).ThenBy(c => c.Id)
                .Select(c => new { c.IdNguoiDung, c.IdCanHoNavigation.MaCanHo })
                .ToListAsync();

            var dict = new Dictionary<int, string>();
            foreach (var r in rows)
                if (!dict.ContainsKey(r.IdNguoiDung)) dict[r.IdNguoiDung] = r.MaCanHo;
            return dict;
        }

        private async Task<List<BinhLuanDTO>> LayBinhLuanAsync(int idBaiViet, int me)
        {
            var rows = await _context.BinhLuans
                .Include(c => c.IdNguoiDungNavigation)
                .Where(c => c.IdBaiViet == idBaiViet && !c.DaAn)
                .OrderBy(c => c.NgayTao).ThenBy(c => c.Id)
                .ToListAsync();

            return rows.Select(c => new BinhLuanDTO
            {
                Id = c.Id,
                IdBinhLuanCha = c.IdBinhLuanCha,
                NguoiBinhLuan = ToNguoiDto(c.IdNguoiDungNavigation),
                NoiDung = c.NoiDung,
                NgayTao = c.NgayTao,
                LaCuaToi = c.IdNguoiDung == me
            }).ToList();
        }

        private async Task DamBaoCoLoaiMacDinhAsync()
        {
            if (await _context.LoaiBaiViets.AnyAsync()) return;
            _context.LoaiBaiViets.AddRange(LoaiMacDinh.Select(t => new LoaiBaiViet { TenLoai = t }));
            await _context.SaveChangesAsync();
        }

        private async Task CapNhatSoBinhLuanAsync(int idBaiViet)
        {
            var dem = await _context.BinhLuans.CountAsync(c => c.IdBaiViet == idBaiViet && !c.DaAn);
            await _context.BaiViets.Where(b => b.Id == idBaiViet)
                .ExecuteUpdateAsync(s => s.SetProperty(b => b.SoBinhLuan, dem));
        }

        private async Task CapNhatSoTuongTacAsync(int idBaiViet)
        {
            var dem = await _context.LuotTuongTacBaiViets.CountAsync(t => t.IdBaiViet == idBaiViet);
            await _context.BaiViets.Where(b => b.Id == idBaiViet)
                .ExecuteUpdateAsync(s => s.SetProperty(b => b.SoLuotTuongTac, dem));
        }

        private async Task<(string ten, string duongDan)> LuuAnhAsync(IFormFile file, List<string> daLuu)
        {
            var result = await FileSecurityHelper.LuuFileAnToanAsync(
                file,
                _env.ContentRootPath,
                "baiviet",
                FileSecurityHelper.AllowedImageExtensions,
                DungLuongAnhToiDa);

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
                var full = Path.Combine(_env.ContentRootPath, "uploads", "baiviet", ten);
                if (System.IO.File.Exists(full)) System.IO.File.Delete(full);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Không xóa được file bài viết {DuongDan}", duongDan);
            }
        }

        // Xóa bài viết cùng toàn bộ dữ liệu con (bình luận, lượt tương tác, tệp)
        private async Task XoaBaiVietAsync(int id)
        {
            var b = await _context.BaiViets
                .Include(x => x.TepDinhKemBaiViets)
                .Include(x => x.BinhLuans)
                .Include(x => x.LuotTuongTacBaiViets)
                .FirstOrDefaultAsync(x => x.Id == id);
            if (b == null) return;

            var duongDanTep = b.TepDinhKemBaiViets.Select(t => t.DuongDanTep).ToList();

            _context.BinhLuans.RemoveRange(b.BinhLuans);
            _context.LuotTuongTacBaiViets.RemoveRange(b.LuotTuongTacBaiViets);
            _context.TepDinhKemBaiViets.RemoveRange(b.TepDinhKemBaiViets);
            _context.BaiViets.Remove(b);
            await _context.SaveChangesAsync();

            foreach (var p in duongDanTep) XoaFileVatLy(p);
        }

        // =====================================================================
        //                              CƯ DÂN
        // =====================================================================

        // GET /api/congdong/loai
        [HttpGet("loai")]
        public async Task<IActionResult> LayDanhSachLoai()
        {
            try
            {
                await DamBaoCoLoaiMacDinhAsync();
                var data = await _context.LoaiBaiViets
                    .OrderBy(l => l.Id)
                    .Select(l => l.TenLoai)
                    .ToListAsync();
                return Ok(new { success = true, data });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy loại bài viết");
                return StatusCode(500, new { success = false, message = "Lỗi hệ thống khi lấy loại bài viết." });
            }
        }

        // GET /api/congdong/bang-tin?pageNumber=1&pageSize=20&loai=
        // Chỉ trả về bài ĐÃ DUYỆT
        [HttpGet("bang-tin")]
        public async Task<IActionResult> BangTin([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20, [FromQuery] string? loai = null)
        {
            try
            {
                var me = await LayIdNguoiDungAsync();
                if (me == null)
                    return Unauthorized(new { success = false, message = "Không xác định được người đăng nhập" });

                if (pageNumber < 1) pageNumber = 1;
                if (pageSize < 1 || pageSize > 50) pageSize = 20;

                var q = await TruyVanBangTinAsync(me.Value);
                if (!string.IsNullOrWhiteSpace(loai))
                    q = q.Where(b => b.IdLoaiBaiVietNavigation != null && b.IdLoaiBaiVietNavigation.TenLoai == loai);

                var total = await q.CountAsync();
                var items = await q
                    .OrderByDescending(b => b.GhimBaiViet)
                    .ThenByDescending(b => b.NgayDuyet ?? b.NgayTao)
                    .Skip((pageNumber - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                var daThich = await LayDanhSachDaThichAsync(me.Value, items.Select(i => i.Id));

                return Ok(new
                {
                    success = true,
                    items = items.Select(b => ToDto(b, me.Value, daThich)),
                    total,
                    page = pageNumber,
                    pageSize
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy bảng tin cộng đồng");
                return StatusCode(500, new { success = false, message = "Lỗi hệ thống khi lấy bảng tin." });
            }
        }

        // GET /api/congdong/cua-toi  — mọi bài của tôi, kể cả chờ duyệt / bị từ chối
        [HttpGet("cua-toi")]
        public async Task<IActionResult> BaiCuaToi([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 50)
        {
            try
            {
                var me = await LayIdNguoiDungAsync();
                if (me == null)
                    return Unauthorized(new { success = false, message = "Không xác định được người đăng nhập" });

                if (pageNumber < 1) pageNumber = 1;
                if (pageSize < 1 || pageSize > 100) pageSize = 50;

                var q = TruyVan().Where(b => b.NguoiDang == me.Value);
                var total = await q.CountAsync();
                var items = await q
                    .OrderByDescending(b => b.NgayTao)
                    .Skip((pageNumber - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                var daThich = await LayDanhSachDaThichAsync(me.Value, items.Select(i => i.Id));

                return Ok(new
                {
                    success = true,
                    items = items.Select(b => ToDto(b, me.Value, daThich)),
                    total,
                    page = pageNumber,
                    pageSize
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy bài viết của cư dân");
                return StatusCode(500, new { success = false, message = "Lỗi hệ thống khi lấy bài viết." });
            }
        }

        // GET /api/congdong/5  — chi tiết kèm bình luận (bài đã duyệt hoặc bài của chính mình)
        [HttpGet("{id:int}")]
        public async Task<IActionResult> ChiTiet(int id)
        {
            try
            {
                var me = await LayIdNguoiDungAsync();
                if (me == null)
                    return Unauthorized(new { success = false, message = "Không xác định được người đăng nhập" });

                var idToaNha = await LayIdToaNhaCuaToiAsync(me.Value);
                var b = await TruyVan().FirstOrDefaultAsync(x => x.Id == id &&
                    (x.NguoiDang == me.Value
                     || (x.TrangThai == DaDuyet && (idToaNha == null || x.IdToaNha == idToaNha.Value))));
                if (b == null)
                    return NotFound(new { success = false, message = "Bài viết không tồn tại hoặc chưa được duyệt" });

                var daThich = await LayDanhSachDaThichAsync(me.Value, new[] { id });
                var binhLuan = await LayBinhLuanAsync(id, me.Value);
                return Ok(new { success = true, data = ToDto(b, me.Value, daThich, null, binhLuan) });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy chi tiết bài viết {Id}", id);
                return StatusCode(500, new { success = false, message = "Lỗi hệ thống khi lấy chi tiết bài viết." });
            }
        }

        // POST /api/congdong/5/luot-xem  — ghi nhận 1 lượt xem (frontend chỉ gọi 1 lần / người / bài)
        // Không tính khi người xem là chủ bài.
        [HttpPost("{id:int}/luot-xem")]
        public async Task<IActionResult> GhiNhanLuotXem(int id)
        {
            try
            {
                var me = await LayIdNguoiDungAsync();
                if (me == null)
                    return Unauthorized(new { success = false, message = "Không xác định được người đăng nhập" });

                var q = await TruyVanBangTinAsync(me.Value);
                var bai = await q.Where(b => b.Id == id).Select(b => new { b.NguoiDang }).FirstOrDefaultAsync();
                if (bai == null)
                    return NotFound(new { success = false, message = "Bài viết không tồn tại hoặc chưa được duyệt" });

                if (bai.NguoiDang != me.Value)
                {
                    await _context.BaiViets.Where(x => x.Id == id)
                        .ExecuteUpdateAsync(s => s.SetProperty(x => x.LuotXem, x => x.LuotXem + 1));
                }

                var luotXem = await _context.BaiViets.Where(x => x.Id == id).Select(x => x.LuotXem).FirstAsync();
                return Ok(new { success = true, luotXem });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi ghi nhận lượt xem bài viết {Id}", id);
                return StatusCode(500, new { success = false, message = "Lỗi hệ thống khi ghi nhận lượt xem." });
            }
        }

        // POST /api/congdong  (multipart/form-data) — bài mới luôn ở trạng thái CHỜ DUYỆT
        [HttpPost]
        [RequestFormLimits(MultipartBodyLengthLimit = 40_000_000)]
        [RequestSizeLimit(40_000_000)]
        public async Task<IActionResult> Tao([FromForm] TaoBaiVietForm form)
        {
            var daLuu = new List<string>(); // để xóa file nếu lỗi giữa chừng
            try
            {
                var me = await LayIdNguoiDungAsync();
                if (me == null)
                    return Unauthorized(new { success = false, message = "Không xác định được người đăng nhập" });

                var tieuDe = (form.TieuDe ?? "").Trim();
                var noiDung = (form.NoiDung ?? "").Trim();
                var tenLoai = (form.TenLoaiBaiViet ?? "").Trim();

                if (noiDung == "")
                    return BadRequest(new { success = false, message = "Vui lòng nhập nội dung bài viết." });
                if (tieuDe.Length > 250)
                    return BadRequest(new { success = false, message = "Tiêu đề tối đa 250 ký tự." });
                if (noiDung.Length > 5000)
                    return BadRequest(new { success = false, message = "Nội dung tối đa 5000 ký tự." });

                await DamBaoCoLoaiMacDinhAsync();
                if (tenLoai == "") tenLoai = LoaiMacDinh[0];
                var loai = await _context.LoaiBaiViets.FirstOrDefaultAsync(l => l.TenLoai == tenLoai);
                if (loai == null)
                    return BadRequest(new { success = false, message = "Loại bài viết không hợp lệ." });

                var images = form.Images ?? new List<IFormFile>();
                if (images.Count > SoAnhToiDa)
                    return BadRequest(new { success = false, message = $"Chỉ được tải lên tối đa {SoAnhToiDa} ảnh." });
                foreach (var f in images)
                {
                    var ext = Path.GetExtension(f.FileName).ToLowerInvariant();
                    if (!DuoiAnh.Contains(ext))
                        return BadRequest(new { success = false, message = "Ảnh chỉ chấp nhận JPG, PNG, WEBP." });
                    if (f.Length == 0 || f.Length > DungLuongAnhToiDa)
                        return BadRequest(new { success = false, message = "Mỗi ảnh không được vượt quá 5MB." });
                }

                // Tòa nhà: theo căn hộ của cư dân, nếu chưa có thì lấy tòa nhà đầu tiên
                var idToaNha = await LayIdToaNhaCuaToiAsync(me.Value);
                if (idToaNha == null)
                {
                    var toaNha = await _context.ToaNhas.OrderBy(t => t.Id).FirstOrDefaultAsync();
                    if (toaNha == null)
                        return BadRequest(new { success = false, message = "Hệ thống chưa có thông tin tòa nhà." });
                    idToaNha = toaNha.Id;
                }

                await using var tran = await _context.Database.BeginTransactionAsync();
                var now = VnTime.Now;

                var bv = new BaiViet
                {
                    IdToaNha = idToaNha.Value,
                    IdLoaiBaiViet = loai.Id,
                    NguoiDang = me.Value,
                    TieuDe = tieuDe == "" ? null : tieuDe,
                    NoiDung = noiDung,
                    TrangThai = ChoDuyet,
                    GhimBaiViet = false,
                    LuotXem = 0,
                    SoBinhLuan = 0,
                    SoLuotTuongTac = 0,
                    NgayTao = now,
                    NgayCapNhat = now
                };
                _context.BaiViets.Add(bv);
                await _context.SaveChangesAsync();

                foreach (var f in images)
                {
                    var (_, duongDan) = await LuuAnhAsync(f, daLuu);
                    var ext = Path.GetExtension(f.FileName).ToLowerInvariant();
                    var tenGoc = Path.GetFileName(f.FileName);
                    _context.TepDinhKemBaiViets.Add(new TepDinhKemBaiViet
                    {
                        IdBaiViet = bv.Id,
                        TenTep = tenGoc.Length > 250 ? tenGoc[..250] : tenGoc,
                        DuongDanTep = duongDan,
                        LoaiTep = "image/" + (ext == ".jpg" ? "jpeg" : ext.TrimStart('.'))
                    });
                }

                await _context.SaveChangesAsync();
                await tran.CommitAsync();

                var saved = await TruyVan().FirstAsync(x => x.Id == bv.Id);
                return Ok(new { success = true, data = ToDto(saved, me.Value, new HashSet<int>()) });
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
                _logger.LogError(ex, "Lỗi khi đăng bài viết");
                return StatusCode(500, new { success = false, message = "Lỗi hệ thống khi đăng bài viết." });
            }
        }

        // DELETE /api/congdong/5  — cư dân xóa bài của chính mình
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> XoaBaiCuaToi(int id)
        {
            try
            {
                var me = await LayIdNguoiDungAsync();
                if (me == null)
                    return Unauthorized(new { success = false, message = "Không xác định được người đăng nhập" });

                var coBai = await _context.BaiViets.AnyAsync(b => b.Id == id && b.NguoiDang == me.Value);
                if (!coBai)
                    return NotFound(new { success = false, message = "Không tìm thấy bài viết" });

                await XoaBaiVietAsync(id);
                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xóa bài viết {Id}", id);
                return StatusCode(500, new { success = false, message = "Lỗi hệ thống khi xóa bài viết." });
            }
        }

        // POST /api/congdong/5/tuong-tac  — bấm Thích / bỏ Thích
        [HttpPost("{id:int}/tuong-tac")]
        public async Task<IActionResult> TuongTac(int id)
        {
            try
            {
                var me = await LayIdNguoiDungAsync();
                if (me == null)
                    return Unauthorized(new { success = false, message = "Không xác định được người đăng nhập" });

                var q = await TruyVanBangTinAsync(me.Value);
                if (!await q.AnyAsync(b => b.Id == id))
                    return NotFound(new { success = false, message = "Bài viết không tồn tại hoặc chưa được duyệt" });

                var luot = await _context.LuotTuongTacBaiViets
                    .FirstOrDefaultAsync(t => t.IdBaiViet == id && t.IdNguoiDung == me.Value);

                bool daThich;
                if (luot != null)
                {
                    _context.LuotTuongTacBaiViets.Remove(luot);
                    daThich = false;
                }
                else
                {
                    _context.LuotTuongTacBaiViets.Add(new LuotTuongTacBaiViet
                    {
                        IdBaiViet = id,
                        IdNguoiDung = me.Value,
                        LoaiTuongTac = TuongTacThich,
                        NgayTao = VnTime.Now
                    });
                    daThich = true;
                }

                try
                {
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateException ex)
                {
                    // Bấm 2 lần liền → vi phạm ràng buộc duy nhất, bỏ qua
                    _logger.LogWarning(ex, "Trùng lượt tương tác bài {Id}", id);
                }

                await CapNhatSoTuongTacAsync(id);
                var soLuot = await _context.BaiViets.Where(b => b.Id == id).Select(b => b.SoLuotTuongTac).FirstAsync();
                return Ok(new { success = true, daThich, soLuotTuongTac = soLuot });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tương tác bài viết {Id}", id);
                return StatusCode(500, new { success = false, message = "Lỗi hệ thống khi thích bài viết." });
            }
        }

        // GET /api/congdong/5/nguoi-thich — danh sách người đã thích bài viết
        [HttpGet("{id:int}/nguoi-thich")]
        public async Task<IActionResult> LayDanhSachNguoiThich(int id)
        {
            try
            {
                var me = await LayIdNguoiDungAsync();
                if (me == null)
                    return Unauthorized(new { success = false, message = "Không xác định được người đăng nhập" });

                var q = await TruyVanBangTinAsync(me.Value);
                var exists = await q.AnyAsync(b => b.Id == id) || await _context.BaiViets.AnyAsync(b => b.Id == id && b.NguoiDang == me.Value);
                if (!exists)
                    return NotFound(new { success = false, message = "Bài viết không tồn tại hoặc chưa được duyệt" });

                var luots = await _context.LuotTuongTacBaiViets
                    .Where(t => t.IdBaiViet == id && t.LoaiTuongTac == TuongTacThich)
                    .OrderByDescending(t => t.NgayTao)
                    .Include(t => t.IdNguoiDungNavigation)
                    .ToListAsync();

                var ids = luots.Select(t => t.IdNguoiDung).Distinct().ToList();
                var canHos = await LayCanHoTheoNguoiAsync(ids);

                var data = luots.Select(t => ToNguoiDto(t.IdNguoiDungNavigation, canHos.GetValueOrDefault(t.IdNguoiDung))).ToList();
                return Ok(new { success = true, data });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách người thích bài viết {Id}", id);
                return StatusCode(500, new { success = false, message = "Lỗi hệ thống khi lấy danh sách người thích." });
            }
        }

        // POST /api/congdong/5/binh-luan  { noiDung, idBinhLuanCha? }
        [HttpPost("{id:int}/binh-luan")]
        public async Task<IActionResult> GuiBinhLuan(int id, [FromBody] GuiBinhLuanRequest req)
        {
            try
            {
                var me = await LayIdNguoiDungAsync();
                if (me == null)
                    return Unauthorized(new { success = false, message = "Không xác định được người đăng nhập" });

                var noiDung = (req?.NoiDung ?? "").Trim();
                if (noiDung == "")
                    return BadRequest(new { success = false, message = "Vui lòng nhập nội dung bình luận." });
                if (noiDung.Length > DoDaiBinhLuanToiDa)
                    return BadRequest(new { success = false, message = $"Bình luận tối đa {DoDaiBinhLuanToiDa} ký tự." });

                var q = await TruyVanBangTinAsync(me.Value);
                if (!await q.AnyAsync(b => b.Id == id))
                    return NotFound(new { success = false, message = "Bài viết không tồn tại hoặc chưa được duyệt" });

                int? idCha = null;
                if (req!.IdBinhLuanCha != null)
                {
                    var cha = await _context.BinhLuans.FirstOrDefaultAsync(c =>
                        c.Id == req.IdBinhLuanCha.Value && c.IdBaiViet == id && !c.DaAn);
                    if (cha == null)
                        return BadRequest(new { success = false, message = "Bình luận được trả lời không tồn tại." });
                    // Chỉ cho 1 cấp trả lời: trả lời vào bình luận con thì gắn về bình luận gốc
                    idCha = cha.IdBinhLuanCha ?? cha.Id;
                }

                var bl = new BinhLuan
                {
                    IdBaiViet = id,
                    IdBinhLuanCha = idCha,
                    IdNguoiDung = me.Value,
                    NoiDung = noiDung,
                    DaAn = false,
                    NgayTao = VnTime.Now
                };
                _context.BinhLuans.Add(bl);
                await _context.SaveChangesAsync();
                await CapNhatSoBinhLuanAsync(id);

                var nguoi = await _context.NguoiDungs.FirstAsync(n => n.Id == me.Value);
                var soBinhLuan = await _context.BaiViets.Where(b => b.Id == id).Select(b => b.SoBinhLuan).FirstAsync();

                return Ok(new
                {
                    success = true,
                    soBinhLuan,
                    data = new BinhLuanDTO
                    {
                        Id = bl.Id,
                        IdBinhLuanCha = bl.IdBinhLuanCha,
                        NguoiBinhLuan = ToNguoiDto(nguoi),
                        NoiDung = bl.NoiDung,
                        NgayTao = bl.NgayTao,
                        LaCuaToi = true
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi gửi bình luận bài viết {Id}", id);
                return StatusCode(500, new { success = false, message = "Lỗi hệ thống khi gửi bình luận." });
            }
        }

        // DELETE /api/congdong/binh-luan/7  — chủ bình luận hoặc admin
        [HttpDelete("binh-luan/{id:int}")]
        public async Task<IActionResult> XoaBinhLuan(int id)
        {
            try
            {
                var me = await LayIdNguoiDungAsync();
                if (me == null)
                    return Unauthorized(new { success = false, message = "Không xác định được người đăng nhập" });

                var bl = await _context.BinhLuans.FirstOrDefaultAsync(c => c.Id == id && !c.DaAn);
                if (bl == null)
                    return NotFound(new { success = false, message = "Không tìm thấy bình luận" });
                if (bl.IdNguoiDung != me.Value && !User.IsInRole("Admin"))
                    return StatusCode(403, new { success = false, message = "Bạn không có quyền xóa bình luận này" });

                bl.DaAn = true;
                // Ẩn luôn các trả lời của bình luận này
                var con = await _context.BinhLuans.Where(c => c.IdBinhLuanCha == id && !c.DaAn).ToListAsync();
                foreach (var c in con) c.DaAn = true;

                await _context.SaveChangesAsync();
                await CapNhatSoBinhLuanAsync(bl.IdBaiViet);

                var soBinhLuan = await _context.BaiViets.Where(b => b.Id == bl.IdBaiViet).Select(b => b.SoBinhLuan).FirstAsync();
                return Ok(new { success = true, soBinhLuan });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xóa bình luận {Id}", id);
                return StatusCode(500, new { success = false, message = "Lỗi hệ thống khi xóa bình luận." });
            }
        }

        // =====================================================================
        //                               ADMIN
        // =====================================================================

        // GET /api/congdong/quan-tri?keyword=&status=&loai=&pageNumber=1&pageSize=10
        [HttpGet("quan-tri")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DanhSachQuanTri(
            [FromQuery] string? keyword,
            [FromQuery] int? status,
            [FromQuery] string? loai,
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10)
        {
            try
            {
                var me = await LayIdNguoiDungAsync() ?? 0;
                if (pageNumber < 1) pageNumber = 1;
                if (pageSize < 1 || pageSize > 100) pageSize = 10;

                var q = TruyVan();

                if (!string.IsNullOrWhiteSpace(keyword))
                {
                    var kw = keyword.Trim();
                    q = q.Where(b => (b.TieuDe != null && b.TieuDe.Contains(kw))
                        || b.NoiDung.Contains(kw)
                        || b.NguoiDangNavigation.HoVaTen.Contains(kw));
                }
                if (!string.IsNullOrWhiteSpace(loai))
                    q = q.Where(b => b.IdLoaiBaiVietNavigation != null && b.IdLoaiBaiVietNavigation.TenLoai == loai);

                // Đếm theo trạng thái (không phụ thuộc bộ lọc trạng thái) để hiện số trên tab
                var theoTrangThai = await q.GroupBy(b => b.TrangThai)
                    .Select(g => new { TrangThai = g.Key, Dem = g.Count() })
                    .ToListAsync();
                int Dem(byte t) => theoTrangThai.FirstOrDefault(x => x.TrangThai == t)?.Dem ?? 0;

                if (status.HasValue)
                {
                    var s = (byte)status.Value;
                    q = q.Where(b => b.TrangThai == s);
                }

                var total = await q.CountAsync();
                var items = await q
                    .OrderByDescending(b => b.GhimBaiViet)
                    .ThenByDescending(b => b.NgayTao)
                    .Skip((pageNumber - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                var canHo = await LayCanHoTheoNguoiAsync(items.Select(i => i.NguoiDang));

                return Ok(new
                {
                    success = true,
                    items = items.Select(b => ToDto(b, me, new HashSet<int>(), canHo)),
                    total,
                    page = pageNumber,
                    pageSize,
                    counts = new { choDuyet = Dem(ChoDuyet), daDuyet = Dem(DaDuyet), tuChoi = Dem(TuChoi) }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách bài viết (admin)");
                return StatusCode(500, new { success = false, message = "Lỗi hệ thống khi lấy danh sách bài viết." });
            }
        }

        // GET /api/congdong/quan-tri/5
        [HttpGet("quan-tri/{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ChiTietQuanTri(int id)
        {
            try
            {
                var me = await LayIdNguoiDungAsync() ?? 0;
                var b = await TruyVan().FirstOrDefaultAsync(x => x.Id == id);
                if (b == null)
                    return NotFound(new { success = false, message = "Không tìm thấy bài viết" });

                var canHo = await LayCanHoTheoNguoiAsync(new[] { b.NguoiDang });
                var binhLuan = await LayBinhLuanAsync(id, me);
                return Ok(new { success = true, data = ToDto(b, me, new HashSet<int>(), canHo, binhLuan) });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy chi tiết bài viết {Id} (admin)", id);
                return StatusCode(500, new { success = false, message = "Lỗi hệ thống khi lấy chi tiết bài viết." });
            }
        }

        private async Task<IActionResult> DoiTrangThaiAsync(int id, byte trangThaiMoi, string loiTrangThaiKhongHopLe, Func<byte, bool> hopLe)
        {
            var admin = await LayIdNguoiDungAsync();
            if (admin == null)
                return Unauthorized(new { success = false, message = "Không xác định được người đăng nhập" });

            var b = await _context.BaiViets.FirstOrDefaultAsync(x => x.Id == id);
            if (b == null)
                return NotFound(new { success = false, message = "Không tìm thấy bài viết" });
            if (!hopLe(b.TrangThai))
                return BadRequest(new { success = false, message = loiTrangThaiKhongHopLe });

            var now = VnTime.Now;
            b.TrangThai = trangThaiMoi;
            b.NguoiDuyet = admin.Value;
            b.NgayDuyet = now;
            b.NgayCapNhat = now;
            if (trangThaiMoi != DaDuyet) b.GhimBaiViet = false; // bài không còn hiển thị thì bỏ ghim

            await _context.SaveChangesAsync();

            var saved = await TruyVan().FirstAsync(x => x.Id == id);
            var canHo = await LayCanHoTheoNguoiAsync(new[] { saved.NguoiDang });
            return Ok(new { success = true, data = ToDto(saved, admin.Value, new HashSet<int>(), canHo) });
        }

        // POST /api/congdong/quan-tri/5/duyet  — hiển thị bài ở trang Cộng đồng của cư dân
        [HttpPost("quan-tri/{id:int}/duyet")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Duyet(int id)
        {
            try
            {
                return await DoiTrangThaiAsync(id, DaDuyet, "Bài viết đã được duyệt rồi.", tt => tt != DaDuyet);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi duyệt bài viết {Id}", id);
                return StatusCode(500, new { success = false, message = "Lỗi hệ thống khi duyệt bài viết." });
            }
        }

        // POST /api/congdong/quan-tri/5/tu-choi  — không hiển thị (cũng dùng để gỡ bài đã duyệt)
        [HttpPost("quan-tri/{id:int}/tu-choi")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> TuChoiBai(int id)
        {
            try
            {
                return await DoiTrangThaiAsync(id, TuChoi, "Bài viết đã bị từ chối rồi.", tt => tt != TuChoi);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi từ chối bài viết {Id}", id);
                return StatusCode(500, new { success = false, message = "Lỗi hệ thống khi từ chối bài viết." });
            }
        }

        // POST /api/congdong/quan-tri/5/ghim  — bật/tắt ghim (chỉ bài đã duyệt)
        [HttpPost("quan-tri/{id:int}/ghim")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Ghim(int id)
        {
            try
            {
                var me = await LayIdNguoiDungAsync() ?? 0;
                var b = await _context.BaiViets.FirstOrDefaultAsync(x => x.Id == id);
                if (b == null)
                    return NotFound(new { success = false, message = "Không tìm thấy bài viết" });
                if (b.TrangThai != DaDuyet)
                    return BadRequest(new { success = false, message = "Chỉ ghim được bài đã duyệt." });

                b.GhimBaiViet = !b.GhimBaiViet;
                b.NgayCapNhat = VnTime.Now;
                await _context.SaveChangesAsync();

                var saved = await TruyVan().FirstAsync(x => x.Id == id);
                var canHo = await LayCanHoTheoNguoiAsync(new[] { saved.NguoiDang });
                return Ok(new { success = true, data = ToDto(saved, me, new HashSet<int>(), canHo) });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi ghim bài viết {Id}", id);
                return StatusCode(500, new { success = false, message = "Lỗi hệ thống khi ghim bài viết." });
            }
        }

        // DELETE /api/congdong/quan-tri/5
        [HttpDelete("quan-tri/{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> XoaQuanTri(int id)
        {
            try
            {
                if (!await _context.BaiViets.AnyAsync(b => b.Id == id))
                    return NotFound(new { success = false, message = "Không tìm thấy bài viết" });

                await XoaBaiVietAsync(id);
                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xóa bài viết {Id} (admin)", id);
                return StatusCode(500, new { success = false, message = "Lỗi hệ thống khi xóa bài viết." });
            }
        }
    }
}