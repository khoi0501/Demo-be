using WebApplication1.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.DTOs.ThongBaoCuDan;
using WebApplication1.Models;
using WebApplication1.Services;

namespace WebApplication1.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize] // Cư dân đã đăng nhập (không giới hạn role)
    public class ThongBaoCuDanController : ControllerBase
    {
        private readonly QuanLyChungCuContext _context;
        private readonly ILogger<ThongBaoCuDanController> _logger;

        public ThongBaoCuDanController(QuanLyChungCuContext context, ILogger<ThongBaoCuDanController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // IdNguoiDung của tài khoản đang đăng nhập
        private Task<int?> LayIdNguoiDungAsync() => User.LayIdNguoiDungAsync(_context);

        // Các thông báo mà người này được phép thấy
        private async Task<IQueryable<ThongBao>> TaoTruyVanAsync(int idNguoiDung)
        {
            var now = VnTime.Now;

            var idCanHoCuaToi = await _context.CanHoCuDans
                .Where(c => c.IdNguoiDung == idNguoiDung && c.TrangThaiHoatDong)
                .Select(c => c.IdCanHo)
                .ToListAsync();

            return _context.ThongBaos.Where(t =>
                t.TrangThai == 1
                && (t.NgayDang == null || t.NgayDang <= now)
                && (t.NgayHetHan == null || t.NgayHetHan >= now)
                && (
                    t.DoiTuongNhan == 0
                    || (t.DoiTuongNhan == 1 && t.DoiTuongNhanThongBaos.Any(d => d.IdCanHo != null && idCanHoCuaToi.Contains(d.IdCanHo.Value)))
                    || (t.DoiTuongNhan == 2 && t.DoiTuongNhanThongBaos.Any(d => d.IdNguoiDung == idNguoiDung))
                ));
        }

        private async Task DanhDauDaDocAsync(IEnumerable<int> idThongBaos, int idNguoiDung)
        {
            var ids = idThongBaos.Distinct().ToList();
            if (ids.Count == 0) return;

            var daDoc = await _context.DaXemThongBaos
                .Where(d => d.IdNguoiDung == idNguoiDung && ids.Contains(d.IdThongBao))
                .Select(d => d.IdThongBao)
                .ToListAsync();

            var moi = ids.Except(daDoc).ToList();
            if (moi.Count == 0) return;

            var now = VnTime.Now;
            _context.DaXemThongBaos.AddRange(moi.Select(id => new DaXemThongBao
            {
                IdThongBao = id,
                IdNguoiDung = idNguoiDung,
                NgayDoc = now
            }));

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
            {
                // Có thể trùng do 2 request gọi cùng lúc (đã có ràng buộc duy nhất), bỏ qua
                _logger.LogWarning(ex, "Trùng bản ghi đã xem thông báo của người dùng {IdNguoiDung}", idNguoiDung);
            }
        }

        // GET /api/thongbaocudan?pageNumber=1&pageSize=50
        [HttpGet]
        public async Task<IActionResult> GetDanhSach([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 50)
        {
            try
            {
                var idNguoiDung = await LayIdNguoiDungAsync();
                if (idNguoiDung == null)
                    return Unauthorized(new { success = false, message = "Không xác định được người đăng nhập" });

                if (pageNumber < 1) pageNumber = 1;
                if (pageSize < 1 || pageSize > 100) pageSize = 50;
                var me = idNguoiDung.Value;

                var query = await TaoTruyVanAsync(me);

                var total = await query.CountAsync();
                var tongChuaDoc = await query.CountAsync(t => !t.DaXemThongBaos.Any(d => d.IdNguoiDung == me));

                var items = await query
                    .OrderByDescending(t => t.GhimThongBao)
                    .ThenByDescending(t => t.NgayDang ?? t.NgayTao)
                    .Skip((pageNumber - 1) * pageSize)
                    .Take(pageSize)
                    .Select(t => new ThongBaoCuDanDTO
                    {
                        Id = t.Id,
                        TieuDe = t.TieuDe,
                        TomTat = t.NoiDung.Length > 300 ? t.NoiDung.Substring(0, 300) : t.NoiDung,
                        MucDoUuTien = t.MucDoUuTien,
                        GhimThongBao = t.GhimThongBao,
                        NgayDang = t.NgayDang ?? t.NgayTao,
                        TenLoai = t.IdLoaiThongBaoNavigation != null ? t.IdLoaiThongBaoNavigation.TenLoai : null,
                        MaMauLoai = t.IdLoaiThongBaoNavigation != null ? t.IdLoaiThongBaoNavigation.MaMau : null,
                        DaDoc = t.DaXemThongBaos.Any(d => d.IdNguoiDung == me),
                        SoTep = t.TepDinhKemThongBaos.Count
                    })
                    .ToListAsync();

                return Ok(new
                {
                    success = true,
                    message = "Lấy danh sách thông báo thành công",
                    data = new { totalRecords = total, tongChuaDoc, items }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy thông báo của cư dân");
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        // GET /api/thongbaocudan/{id}
        // Chi tiết thông báo, đồng thời đánh dấu là đã đọc
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetChiTiet(int id)
        {
            try
            {
                var idNguoiDung = await LayIdNguoiDungAsync();
                if (idNguoiDung == null)
                    return Unauthorized(new { success = false, message = "Không xác định được người đăng nhập" });

                var query = await TaoTruyVanAsync(idNguoiDung.Value);

                var t = await query
                    .Include(x => x.IdLoaiThongBaoNavigation)
                    .Include(x => x.NguoiTaoNavigation)
                    .FirstOrDefaultAsync(x => x.Id == id);

                if (t == null)
                    return NotFound(new { success = false, message = "Thông báo không tồn tại hoặc bạn không có quyền xem" });

                var tep = await _context.TepDinhKemThongBaos
                    .Where(x => x.IdThongBao == id)
                    .Select(x => new TepDinhKemCuDanDTO
                    {
                        Id = x.Id,
                        TenTep = x.TenTep,
                        DuongDanTep = x.DuongDanTep,
                        DungLuong = x.DungLuong,
                        LoaiTep = x.LoaiTep
                    })
                    .ToListAsync();

                foreach (var x in tep)
                    x.DuongDanTep = FileUrlHelper.NormalizeUploadUrl(Request, x.DuongDanTep) ?? x.DuongDanTep;

                await DanhDauDaDocAsync(new[] { id }, idNguoiDung.Value);

                var dto = new ThongBaoCuDanChiTietDTO
                {
                    Id = t.Id,
                    TieuDe = t.TieuDe,
                    TomTat = t.NoiDung.Length > 300 ? t.NoiDung.Substring(0, 300) : t.NoiDung,
                    NoiDung = t.NoiDung,
                    MucDoUuTien = t.MucDoUuTien,
                    GhimThongBao = t.GhimThongBao,
                    NgayDang = t.NgayDang ?? t.NgayTao,
                    NgayHetHan = t.NgayHetHan,
                    TenLoai = t.IdLoaiThongBaoNavigation?.TenLoai,
                    MaMauLoai = t.IdLoaiThongBaoNavigation?.MaMau,
                    TenNguoiTao = t.NguoiTaoNavigation.HoVaTen,
                    DaDoc = true,
                    SoTep = tep.Count,
                    TepDinhKem = tep
                };

                return Ok(new { success = true, message = "Lấy chi tiết thông báo thành công", data = dto });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy chi tiết thông báo {Id} của cư dân", id);
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        // POST /api/thongbaocudan/da-doc-tat-ca
        [HttpPost("da-doc-tat-ca")]
        public async Task<IActionResult> DanhDauTatCaDaDoc()
        {
            try
            {
                var idNguoiDung = await LayIdNguoiDungAsync();
                if (idNguoiDung == null)
                    return Unauthorized(new { success = false, message = "Không xác định được người đăng nhập" });

                var me = idNguoiDung.Value;
                var query = await TaoTruyVanAsync(me);

                var idChuaDoc = await query
                    .Where(t => !t.DaXemThongBaos.Any(d => d.IdNguoiDung == me))
                    .Select(t => t.Id)
                    .ToListAsync();

                await DanhDauDaDocAsync(idChuaDoc, me);

                return Ok(new { success = true, message = "Đã đánh dấu tất cả là đã đọc" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi đánh dấu tất cả đã đọc");
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }
    }
}