using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.DTOs.HopDong;
using WebApplication1.Extensions;
using WebApplication1.Models;
using WebApplication1.Services;

namespace WebApplication1.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class HopDongController : ControllerBase
    {
        private readonly QuanLyChungCuContext _context;
        private readonly IRsaSignatureService _rsaService;
        private readonly ILogger<HopDongController> _logger;

        public HopDongController(
            QuanLyChungCuContext context,
            IRsaSignatureService rsaService,
            ILogger<HopDongController> logger)
        {
            _context = context;
            _rsaService = rsaService;
            _logger = logger;
        }

        // =====================================================================
        //                              ADMIN APIs
        // =====================================================================

        // 1. GET /api/hopdong?keyword=&idCanHo=&loaiHopDong=&trangThai=&pageNumber=1&pageSize=20
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetDanhSach(
            [FromQuery] string? keyword,
            [FromQuery] int? idCanHo,
            [FromQuery] byte? loaiHopDong,
            [FromQuery] byte? trangThai,
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 20)
        {
            try
            {
                var query = _context.HopDongs
                    .Include(h => h.IdCanHoNavigation)
                        .ThenInclude(c => c.IdToaNhaNavigation)
                    .Include(h => h.IdNguoiDungNavigation)
                    .AsNoTracking()
                    .AsQueryable();

                if (!string.IsNullOrWhiteSpace(keyword))
                {
                    var kw = keyword.Trim().ToLower();
                    query = query.Where(h =>
                        h.MaHopDong.ToLower().Contains(kw) ||
                        h.TieuDe.ToLower().Contains(kw) ||
                        h.IdCanHoNavigation.MaCanHo.ToLower().Contains(kw) ||
                        h.IdNguoiDungNavigation.HoVaTen.ToLower().Contains(kw) ||
                        (h.IdNguoiDungNavigation.SoDienThoai != null && h.IdNguoiDungNavigation.SoDienThoai.Contains(kw)) ||
                        (h.IdNguoiDungNavigation.SoCccd != null && h.IdNguoiDungNavigation.SoCccd.Contains(kw)));
                }

                if (idCanHo.HasValue && idCanHo.Value > 0)
                {
                    query = query.Where(h => h.IdCanHo == idCanHo.Value);
                }

                if (loaiHopDong.HasValue)
                {
                    query = query.Where(h => h.LoaiHopDong == loaiHopDong.Value);
                }

                if (trangThai.HasValue)
                {
                    var today = DateOnly.FromDateTime(VnTime.Today);
                    if (trangThai.Value == 4) // Đã hết hạn
                    {
                        query = query.Where(h => h.TrangThai == 1 && h.NgayHetHan.HasValue && h.NgayHetHan.Value < today);
                    }
                    else if (trangThai.Value == 5) // Sắp hết hạn (trong 20 ngày cuối)
                    {
                        var max20 = today.AddDays(20);
                        query = query.Where(h => h.TrangThai == 1 && h.NgayHetHan.HasValue && h.NgayHetHan.Value >= today && h.NgayHetHan.Value <= max20);
                    }
                    else if (trangThai.Value == 1) // Đang hiệu lực
                    {
                        query = query.Where(h => h.TrangThai == 1 && (!h.NgayHetHan.HasValue || h.NgayHetHan.Value >= today));
                    }
                    else
                    {
                        query = query.Where(h => h.TrangThai == trangThai.Value);
                    }
                }

                var total = await query.CountAsync();

                if (pageNumber < 1) pageNumber = 1;
                if (pageSize < 1 || pageSize > 100) pageSize = 20;

                var items = await query
                    .OrderByDescending(h => h.NgayTao)
                    .Skip((pageNumber - 1) * pageSize)
                    .Take(pageSize)
                    .Select(h => MapToDto(h))
                    .ToListAsync();

                return Ok(new
                {
                    success = true,
                    data = items,
                    total,
                    page = pageNumber,
                    pageSize
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách hợp đồng");
                return StatusCode(500, new { success = false, message = "Lỗi hệ thống khi tải danh sách hợp đồng" });
            }
        }

        // 2. GET /api/hopdong/{id}
        [HttpGet("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetChiTiet(int id)
        {
            try
            {
                var h = await _context.HopDongs
                    .Include(x => x.IdCanHoNavigation)
                        .ThenInclude(c => c.IdToaNhaNavigation)
                    .Include(x => x.IdNguoiDungNavigation)
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x => x.Id == id);

                if (h == null)
                {
                    return NotFound(new { success = false, message = "Không tìm thấy hợp đồng" });
                }

                return Ok(new { success = true, data = MapToDto(h) });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy chi tiết hợp đồng {Id}", id);
                return StatusCode(500, new { success = false, message = "Lỗi hệ thống khi lấy chi tiết hợp đồng" });
            }
        }

        // 3. GET /api/hopdong/canhocudan/{idCanHoCuDan}
        [HttpGet("canhocudan/{idCanHoCuDan:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetTheoCanHoCuDan(int idCanHoCuDan)
        {
            try
            {
                var chcd = await _context.CanHoCuDans.FindAsync(idCanHoCuDan);

                var query = _context.HopDongs
                    .Include(x => x.IdCanHoNavigation)
                        .ThenInclude(c => c.IdToaNhaNavigation)
                    .Include(x => x.IdNguoiDungNavigation)
                    .AsNoTracking();

                HopDong? h = null;
                if (chcd != null)
                {
                    // Ưu tiên hợp đồng đang CÒN HIỆU LỰC (TrangThai == 1)
                    h = await query
                        .Where(x => x.TrangThai == 1)
                        .OrderByDescending(x => x.NgayTao)
                        .FirstOrDefaultAsync(x => x.IdCanHoCuDan == idCanHoCuDan || (x.IdCanHo == chcd.IdCanHo && x.IdNguoiDung == chcd.IdNguoiDung));

                    // Nếu không có hợp đồng còn hiệu lực, mới lấy hợp đồng gần nhất (đã thanh lý/hết hạn) để tham chiếu lịch sử
                    if (h == null)
                    {
                        h = await query
                            .OrderByDescending(x => x.NgayTao)
                            .FirstOrDefaultAsync(x => x.IdCanHoCuDan == idCanHoCuDan || (x.IdCanHo == chcd.IdCanHo && x.IdNguoiDung == chcd.IdNguoiDung));
                    }
                }
                else
                {
                    h = await query
                        .Where(x => x.TrangThai == 1)
                        .OrderByDescending(x => x.NgayTao)
                        .FirstOrDefaultAsync(x => x.IdCanHoCuDan == idCanHoCuDan);

                    if (h == null)
                    {
                        h = await query
                            .OrderByDescending(x => x.NgayTao)
                            .FirstOrDefaultAsync(x => x.IdCanHoCuDan == idCanHoCuDan);
                    }
                }

                if (h == null)
                {
                    return Ok(new { success = true, data = (HopDongDTO?)null });
                }

                return Ok(new { success = true, data = MapToDto(h) });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tìm hợp đồng theo CanHoCuDan {Id}", idCanHoCuDan);
                return StatusCode(500, new { success = false, message = "Lỗi hệ thống khi tìm hợp đồng" });
            }
        }

        // 4. POST /api/hopdong (Tạo hợp đồng mới)
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> TaoHopDong([FromBody] HopDongCreateDTO req)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(new { success = false, message = "Dữ liệu không hợp lệ", errors = ModelState });
                }

                var canHo = await _context.CanHos.Include(c => c.IdToaNhaNavigation).FirstOrDefaultAsync(c => c.Id == req.IdCanHo);
                if (canHo == null)
                {
                    return NotFound(new { success = false, message = "Không tìm thấy căn hộ" });
                }

                var nguoiDung = await _context.NguoiDungs.FirstOrDefaultAsync(n => n.Id == req.IdNguoiDung);
                if (nguoiDung == null)
                {
                    return NotFound(new { success = false, message = "Không tìm thấy người dùng" });
                }

                // KIỂM TRA TRÙNG LẶP HỢP ĐỒNG THEO CĂN HỘ:
                // Nếu căn hộ này đang có 1 hợp đồng chưa thanh lý (TrangThai != 2), chặn không cho tạo trùng!
                var today = DateOnly.FromDateTime(VnTime.Today);
                var hopDongHieuLuc = await _context.HopDongs
                    .Include(h => h.IdNguoiDungNavigation)
                    .Where(h => h.IdCanHo == req.IdCanHo && h.TrangThai != 2)
                    .OrderByDescending(h => h.Id)
                    .FirstOrDefaultAsync();

                if (hopDongHieuLuc != null)
                {
                    string tenNguoiKy = hopDongHieuLuc.IdNguoiDungNavigation?.HoVaTen ?? "Cư dân";
                    if (hopDongHieuLuc.TrangThai == 1 && hopDongHieuLuc.NgayHetHan.HasValue && hopDongHieuLuc.NgayHetHan.Value < today)
                    {
                        return BadRequest(new
                        {
                            success = false,
                            message = $"Căn hộ {canHo.MaCanHo} hiện có hợp đồng ({hopDongHieuLuc.MaHopDong}) của cư dân {tenNguoiKy} đã hết hạn nhưng chưa được thanh lý! Vui lòng thực hiện 'Thanh lý hợp đồng' cũ trước khi tạo hợp đồng mới."
                        });
                    }

                    if (hopDongHieuLuc.TrangThai == 0)
                    {
                        return BadRequest(new
                        {
                            success = false,
                            message = $"Căn hộ {canHo.MaCanHo} hiện đang có hợp đồng nháp ({hopDongHieuLuc.MaHopDong}) chưa ký! Vui lòng hoàn tất hoặc xóa trước khi tạo hợp đồng mới."
                        });
                    }

                    if (hopDongHieuLuc.LoaiHopDong == 0)
                    {
                        return BadRequest(new
                        {
                            success = false,
                            message = $"Căn hộ {canHo.MaCanHo} đã có hợp đồng mua bán ({hopDongHieuLuc.MaHopDong}) thuộc quyền sở hữu của cư dân {tenNguoiKy}!"
                        });
                    }

                    return BadRequest(new
                    {
                        success = false,
                        message = $"Căn hộ {canHo.MaCanHo} hiện đang có hợp đồng thuê ({hopDongHieuLuc.MaHopDong}) còn hiệu lực của cư dân {tenNguoiKy}! Vui lòng thanh lý hợp đồng hiện tại trước khi tạo hợp đồng mới."
                    });
                }

                var idAdmin = await User.LayIdNguoiDungAsync(_context);

                // Tự động sinh mã hợp đồng: HDT-YYYYMMDD-XXXX hoặc HDMB-YYYYMMDD-XXXX
                string prefix = req.LoaiHopDong == 0 ? "HDMB" : "HDT";
                string dateStr = VnTime.Now.ToString("yyyyMMdd");
                int countToday = await _context.HopDongs.CountAsync(h => h.MaHopDong.StartsWith($"{prefix}-{dateStr}"));
                string maHopDong = $"{prefix}-{dateStr}-{(countToday + 1):D4}";

                // Tiêu đề mặc định nếu trống
                string tieuDe = string.IsNullOrWhiteSpace(req.TieuDe)
                    ? (req.LoaiHopDong == 0
                        ? $"HỢP ĐỒNG MUA BÁN CĂN HỘ {canHo.MaCanHo}"
                        : $"HỢP ĐỒNG THUÊ CĂN HỘ {canHo.MaCanHo}")
                    : req.TieuDe.Trim();

                int? idCanHoCuDan = req.IdCanHoCuDan;

                // Nếu chọn tự động liên kết cư dân và chưa có CanHoCuDan
                if (req.TuDongLienKetCuDan)
                {
                    var chcd = await _context.CanHoCuDans
                        .FirstOrDefaultAsync(c => c.IdCanHo == req.IdCanHo && c.IdNguoiDung == req.IdNguoiDung && c.TrangThaiHoatDong);

                    byte loaiQuanHe = req.LoaiHopDong == 0 ? (byte)0 : (byte)1; // 0: Chủ hộ, 1: Người thuê

                    if (chcd == null)
                    {
                        chcd = new CanHoCuDan
                        {
                            IdCanHo = req.IdCanHo,
                            IdNguoiDung = req.IdNguoiDung,
                            LoaiQuanHe = loaiQuanHe,
                            LaNguoiDaiDien = true,
                            NgayChuyenDen = req.NgayHieuLuc,
                            TrangThaiHoatDong = true
                        };
                        _context.CanHoCuDans.Add(chcd);
                    }
                    else
                    {
                        // Cập nhật loại quan hệ theo hợp đồng (0: Chủ hộ nếu mua bán, 1: Người thuê nếu thuê)
                        chcd.LoaiQuanHe = loaiQuanHe;
                    }

                    // Tự động cập nhật trạng thái người dùng thành "Đang cư trú"
                    var nguoiDungHopDong = await _context.NguoiDungs.FirstOrDefaultAsync(n => n.Id == req.IdNguoiDung);
                    if (nguoiDungHopDong != null && nguoiDungHopDong.TrangThai != "Đang cư trú")
                    {
                        nguoiDungHopDong.TrangThai = "Đang cư trú";
                        nguoiDungHopDong.NgayCapNhat = VnTime.Now;
                    }

                    await _context.SaveChangesAsync();

                    idCanHoCuDan = chcd.Id;
                }
                else if (!idCanHoCuDan.HasValue)
                {
                    // Tự động tìm CanHoCuDan hiện tại nếu cư dân đã ở căn hộ này
                    var existingChcd = await _context.CanHoCuDans
                        .FirstOrDefaultAsync(c => c.IdCanHo == req.IdCanHo && c.IdNguoiDung == req.IdNguoiDung && c.TrangThaiHoatDong);
                    if (existingChcd != null)
                    {
                        idCanHoCuDan = existingChcd.Id;
                    }
                }

                var hopDong = new HopDong
                {
                    MaHopDong = maHopDong,
                    IdCanHo = req.IdCanHo,
                    IdNguoiDung = req.IdNguoiDung,
                    IdCanHoCuDan = idCanHoCuDan,
                    LoaiHopDong = req.LoaiHopDong,
                    TieuDe = tieuDe,
                    GiaTri = req.GiaTri,
                    TienDatCoc = req.TienDatCoc ?? 0,
                    ChuKyThanhToan = req.ChuKyThanhToan <= 0 ? 1 : req.ChuKyThanhToan,
                    NgayHieuLuc = req.NgayHieuLuc,
                    NgayHetHan = req.NgayHetHan,
                    TrangThai = 0, // Chưa ký
                    DieuKhoan = req.DieuKhoan,
                    GhiChu = req.GhiChu,
                    NgayTao = VnTime.Now,
                    NguoiTao = idAdmin
                };

                _context.HopDongs.Add(hopDong);
                await _context.SaveChangesAsync();
                await _context.DongBoTrangThaiCanHoAsync(req.IdCanHo);

                // Ghi nhật ký hệ thống
                if (idAdmin.HasValue)
                {
                    _context.NhatKyHeThongs.Add(new NhatKyHeThong
                    {
                        IdNguoiDung = idAdmin.Value,
                        HanhDong = "Tạo hợp đồng",
                        TenDoiTuong = "HopDong",
                        IdDoiTuong = hopDong.Id,
                        MoTa = $"Tạo {hopDong.TenLoaiHopDong} mã '{hopDong.MaHopDong}' cho cư dân '{nguoiDung.HoVaTen}' tại căn hộ '{canHo.MaCanHo}'",
                        NgayTao = VnTime.Now
                    });
                    await _context.SaveChangesAsync();
                }

                var result = await _context.HopDongs
                    .Include(h => h.IdCanHoNavigation)
                        .ThenInclude(c => c.IdToaNhaNavigation)
                    .Include(h => h.IdNguoiDungNavigation)
                    .AsNoTracking()
                    .FirstAsync(h => h.Id == hopDong.Id);

                return Ok(new
                {
                    success = true,
                    message = "Tạo hợp đồng thành công",
                    data = MapToDto(result)
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tạo hợp đồng");
                return StatusCode(500, new { success = false, message = "Lỗi hệ thống khi tạo hợp đồng" });
            }
        }

        // 5. PUT /api/hopdong/{id}
        [HttpPut("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CapNhatHopDong(int id, [FromBody] HopDongUpdateDTO req)
        {
            try
            {
                var h = await _context.HopDongs.FirstOrDefaultAsync(x => x.Id == id);
                if (h == null)
                {
                    return NotFound(new { success = false, message = "Không tìm thấy hợp đồng" });
                }

                // BẢO VỆ TÍNH TOÀN VẸN: Không cho sửa hợp đồng đã thanh lý (2) hoặc đã hủy (3)
                if (h.TrangThai == 2 || h.TrangThai == 3)
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = h.TrangThai == 2
                            ? "Hợp đồng đã được thanh lý, không thể chỉnh sửa hoặc khôi phục lại!"
                            : "Hợp đồng đã bị hủy, không thể chỉnh sửa!"
                    });
                }

                // BẢO VỆ TÍNH TOÀN VẸN: Nếu hợp đồng đã ký kết, KHÓA CHẶT nội dung!
                if (h.TrangThai == 1)
                {
                    // Chỉ cho phép thanh lý hợp đồng thuê (LoaiHopDong == 1) sang TrangThai = 2
                    if (req.TrangThai.HasValue && req.TrangThai.Value == 2)
                    {
                        if (h.LoaiHopDong == 0)
                        {
                            return BadRequest(new
                            {
                                success = false,
                                message = "Hợp đồng mua bán căn hộ (sở hữu lâu dài) không thể thanh lý!"
                            });
                        }

                        h.TrangThai = 2; // Đã thanh lý
                        if (req.GhiChu != null) h.GhiChu = req.GhiChu;
                        h.NgayCapNhat = VnTime.Now;
                        await _context.SaveChangesAsync();
                        await _context.DongBoTrangThaiCanHoAsync(h.IdCanHo);

                        var resThanhLy = await _context.HopDongs
                            .Include(x => x.IdCanHoNavigation).ThenInclude(c => c.IdToaNhaNavigation)
                            .Include(x => x.IdNguoiDungNavigation)
                            .AsNoTracking()
                            .FirstAsync(x => x.Id == id);

                        return Ok(new { success = true, message = "Đã chuyển trạng thái hợp đồng sang 'Đã thanh lý'", data = MapToDto(resThanhLy) });
                    }

                    return BadRequest(new
                    {
                        success = false,
                        message = h.LoaiHopDong == 0
                            ? "Hợp đồng mua bán này đã được ký kết và có hiệu lực pháp lý! Không được phép sửa đổi nội dung."
                            : "Hợp đồng này đã được ký kết và có hiệu lực pháp lý! Không được phép sửa đổi giá trị, điều khoản hay thời hạn. Nếu có thay đổi, vui lòng thanh lý hoặc lập phụ lục hợp đồng."
                    });
                }

                // Với hợp đồng Nháp (TrangThai == 0): chặn đổi trạng thái chui qua PUT (ví dụ thanh lý nháp hoặc tự nhảy sang Đã ký)
                if (req.TrangThai.HasValue && req.TrangThai.Value != h.TrangThai)
                {
                    if (req.TrangThai.Value == 2)
                    {
                        return BadRequest(new
                        {
                            success = false,
                            message = h.LoaiHopDong == 0
                                ? "Hợp đồng mua bán căn hộ (sở hữu lâu dài) không thể thanh lý!"
                                : "Hợp đồng chưa được ký kết, không thể thanh lý!"
                        });
                    }
                    return BadRequest(new
                    {
                        success = false,
                        message = "Không thể thay đổi trạng thái hợp đồng trực tiếp qua thao tác cập nhật!"
                    });
                }

                if (!string.IsNullOrWhiteSpace(req.TieuDe)) h.TieuDe = req.TieuDe.Trim();
                if (req.GiaTri.HasValue) h.GiaTri = req.GiaTri.Value;
                if (req.TienDatCoc.HasValue) h.TienDatCoc = req.TienDatCoc.Value;
                if (req.ChuKyThanhToan.HasValue) h.ChuKyThanhToan = req.ChuKyThanhToan.Value;
                if (req.NgayHieuLuc.HasValue) h.NgayHieuLuc = req.NgayHieuLuc.Value;
                if (req.NgayHetHan.HasValue) h.NgayHetHan = req.NgayHetHan.Value;
                if (req.DieuKhoan != null) h.DieuKhoan = req.DieuKhoan;
                if (req.GhiChu != null) h.GhiChu = req.GhiChu;

                h.NgayCapNhat = VnTime.Now;
                await _context.SaveChangesAsync();
                await _context.DongBoTrangThaiCanHoAsync(h.IdCanHo);

                var result = await _context.HopDongs
                    .Include(x => x.IdCanHoNavigation).ThenInclude(c => c.IdToaNhaNavigation)
                    .Include(x => x.IdNguoiDungNavigation)
                    .AsNoTracking()
                    .FirstAsync(x => x.Id == id);

                return Ok(new { success = true, message = "Cập nhật hợp đồng thành công", data = MapToDto(result) });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi cập nhật hợp đồng {Id}", id);
                return StatusCode(500, new { success = false, message = "Lỗi hệ thống khi cập nhật hợp đồng" });
            }
        }

        // 6. DELETE /api/hopdong/{id}
        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> XoaHopDong(int id)
        {
            try
            {
                var h = await _context.HopDongs.FirstOrDefaultAsync(x => x.Id == id);
                if (h == null)
                {
                    return NotFound(new { success = false, message = "Không tìm thấy hợp đồng" });
                }

                // BẢO VỆ TÍNH TOÀN VẸN: Không cho phép xóa hợp đồng đã ký kết có hiệu lực pháp lý
                if (h.TrangThai == 1)
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = h.LoaiHopDong == 0
                            ? "Không thể xóa hợp đồng mua bán đã được ký kết và đang có hiệu lực pháp lý!"
                            : "Không thể xóa hợp đồng đã được ký kết và đang có hiệu lực! Nếu muốn chấm dứt hợp đồng, vui lòng thực hiện 'Thanh lý hợp đồng'."
                    });
                }

                int idCanHo = h.IdCanHo;
                _context.HopDongs.Remove(h);
                await _context.SaveChangesAsync();
                await _context.DongBoTrangThaiCanHoAsync(idCanHo);

                return Ok(new { success = true, message = "Đã xóa hợp đồng thành công" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xóa hợp đồng {Id}", id);
                return StatusCode(500, new { success = false, message = "Lỗi hệ thống khi xóa hợp đồng" });
            }
        }

        // 7. POST /api/hopdong/{id}/xac-nhan-admin (Admin xác nhận đã ký giấy)
        [HttpPost("{id:int}/xac-nhan-admin")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> AdminXacNhanDaKy(int id, [FromBody] HopDongXacNhanAdminDTO? req)
        {
            try
            {
                var h = await _context.HopDongs
                    .Include(x => x.IdCanHoNavigation)
                    .Include(x => x.IdNguoiDungNavigation)
                    .FirstOrDefaultAsync(x => x.Id == id);

                if (h == null)
                {
                    return NotFound(new { success = false, message = "Không tìm thấy hợp đồng" });
                }

                if (h.TrangThai == 2)
                {
                    return BadRequest(new { success = false, message = "Hợp đồng đã thanh lý, không thể xác nhận ký lại!" });
                }

                if (h.TrangThai == 3)
                {
                    return BadRequest(new { success = false, message = "Hợp đồng đã bị hủy, không thể xác nhận ký lại!" });
                }

                if (h.TrangThai == 1)
                {
                    return BadRequest(new { success = false, message = "Hợp đồng đã được xác nhận ký trước đó!" });
                }

                h.TrangThai = 1; // Đã ký & Lưu
                h.NgayKy = VnTime.Now;
                h.NgayCapNhat = VnTime.Now;
                if (!string.IsNullOrWhiteSpace(req?.GhiChu))
                {
                    h.GhiChu = (string.IsNullOrWhiteSpace(h.GhiChu) ? "" : h.GhiChu + " | ") + req.GhiChu.Trim();
                }

                // Ký số RSA xác nhận từ hệ thống
                string payload = $"{h.MaHopDong}|{h.IdCanHo}|{h.IdNguoiDung}|{h.GiaTri}|{h.NgayHieuLuc:yyyy-MM-dd}|ADMIN_VERIFIED|{h.NgayKy:yyyy-MM-ddTHH:mm:ss}";
                var rsaRes = _rsaService.SignContract(payload);
                h.HashHopDong = rsaRes.HashHopDong;
                h.ChuKySoRsa = rsaRes.ChuKySoRsa;
                h.MaXacThuc = rsaRes.MaXacThuc;

                await _context.SaveChangesAsync();
                await _context.DongBoTrangThaiCanHoAsync(h.IdCanHo);

                var result = await _context.HopDongs
                    .Include(x => x.IdCanHoNavigation).ThenInclude(c => c.IdToaNhaNavigation)
                    .Include(x => x.IdNguoiDungNavigation)
                    .AsNoTracking()
                    .FirstAsync(x => x.Id == id);

                return Ok(new
                {
                    success = true,
                    message = "Xác nhận trạng thái hợp đồng đã lưu thành công",
                    data = MapToDto(result)
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi admin xác nhận hợp đồng {Id}", id);
                return StatusCode(500, new { success = false, message = "Lỗi hệ thống khi xác nhận hợp đồng" });
            }
        }

        // =====================================================================
        //                              CƯ DÂN APIs
        // =====================================================================

        // 8. GET /api/hopdong/cudan/cua-toi (Danh sách hợp đồng của cư dân đang đăng nhập)
        [HttpGet("cudan/cua-toi")]
        public async Task<IActionResult> GetHopDongCuaToi()
        {
            try
            {
                var idNguoiDung = await User.LayIdNguoiDungAsync(_context);
                if (!idNguoiDung.HasValue)
                {
                    return Unauthorized(new { success = false, message = "Không xác định được danh tính người dùng" });
                }

                var list = await _context.HopDongs
                    .Include(h => h.IdCanHoNavigation)
                        .ThenInclude(c => c.IdToaNhaNavigation)
                    .Include(h => h.IdNguoiDungNavigation)
                    .AsNoTracking()
                    .Where(h => h.IdNguoiDung == idNguoiDung.Value)
                    .OrderByDescending(h => h.NgayTao)
                    .Select(h => MapToDto(h))
                    .ToListAsync();

                return Ok(new { success = true, data = list });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy hợp đồng của cư dân");
                return StatusCode(500, new { success = false, message = "Lỗi hệ thống khi lấy hợp đồng của cư dân" });
            }
        }

        // 9. POST /api/hopdong/{id}/ky-cudan (Cư dân ký điện tử qua Sign Pad + RSA)
        [HttpPost("{id:int}/ky-cudan")]
        public async Task<IActionResult> CuDanKyHopDong(int id, [FromBody] HopDongKyDTO req)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(req.ChuKyAnh))
                {
                    return BadRequest(new { success = false, message = "Vui lòng vẽ chữ ký trước khi lưu" });
                }

                var idNguoiDung = await User.LayIdNguoiDungAsync(_context);
                if (!idNguoiDung.HasValue)
                {
                    return Unauthorized(new { success = false, message = "Không xác định được danh tính người dùng" });
                }

                var h = await _context.HopDongs
                    .Include(x => x.IdCanHoNavigation)
                    .Include(x => x.IdNguoiDungNavigation)
                    .FirstOrDefaultAsync(x => x.Id == id);

                if (h == null)
                {
                    return NotFound(new { success = false, message = "Không tìm thấy hợp đồng" });
                }

                // Cư dân chỉ được ký hợp đồng của chính mình
                if (h.IdNguoiDung != idNguoiDung.Value)
                {
                    return Forbid();
                }

                if (h.TrangThai == 2)
                {
                    return BadRequest(new { success = false, message = "Hợp đồng này đã được thanh lý và chấm dứt hiệu lực pháp lý, không thể ký!" });
                }

                if (h.TrangThai == 3)
                {
                    return BadRequest(new { success = false, message = "Hợp đồng này đã bị hủy, không thể ký!" });
                }

                if (h.TrangThai == 1)
                {
                    return BadRequest(new { success = false, message = "Hợp đồng này đã có hiệu lực và được ký trước đó!" });
                }

                var now = VnTime.Now;
                h.ChuKyAnh = req.ChuKyAnh;
                h.NgayKy = now;
                h.TrangThai = 1; // Đã ký & Lưu
                h.NgayCapNhat = now;

                // Tạo payload băm gồm thông tin hợp đồng + người ký + thời điểm + chữ ký ảnh
                // SHA-256 + Ký số RSA 2048-bit
                string payload = $"{h.MaHopDong}|{h.IdCanHo}|{h.IdNguoiDung}|{h.GiaTri}|{h.NgayHieuLuc:yyyy-MM-dd}|{now:yyyy-MM-ddTHH:mm:ss}|{req.ChuKyAnh.Substring(0, Math.Min(120, req.ChuKyAnh.Length))}";
                var rsaRes = _rsaService.SignContract(payload);

                h.HashHopDong = rsaRes.HashHopDong;
                h.ChuKySoRsa = rsaRes.ChuKySoRsa;
                h.MaXacThuc = rsaRes.MaXacThuc;

                await _context.SaveChangesAsync();
                await _context.DongBoTrangThaiCanHoAsync(h.IdCanHo);

                var result = await _context.HopDongs
                    .Include(x => x.IdCanHoNavigation).ThenInclude(c => c.IdToaNhaNavigation)
                    .Include(x => x.IdNguoiDungNavigation)
                    .AsNoTracking()
                    .FirstAsync(x => x.Id == id);

                return Ok(new
                {
                    success = true,
                    message = "Ký và lưu hợp đồng thành công!",
                    data = MapToDto(result)
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi cư dân ký hợp đồng {Id}", id);
                return StatusCode(500, new { success = false, message = "Lỗi hệ thống khi ký hợp đồng" });
            }
        }

        // =====================================================================
        //                              HELPERS
        // =====================================================================

        private static HopDongDTO MapToDto(HopDong h)
        {
            var today = DateOnly.FromDateTime(VnTime.Today);
            bool daHetHan = h.TrangThai == 1 && h.NgayHetHan.HasValue && h.NgayHetHan.Value < today;
            int? soNgay = h.NgayHetHan.HasValue ? (h.NgayHetHan.Value.ToDateTime(TimeOnly.MinValue) - VnTime.Today).Days : null;
            bool sapHetHan = h.TrangThai == 1 && h.NgayHetHan.HasValue && !daHetHan && soNgay.HasValue && soNgay.Value <= 20 && soNgay.Value >= 0;

            return new HopDongDTO
            {
                Id = h.Id,
                MaHopDong = h.MaHopDong,
                IdCanHo = h.IdCanHo,
                MaCanHo = h.IdCanHoNavigation?.MaCanHo ?? string.Empty,
                SoTang = h.IdCanHoNavigation?.SoTang ?? 0,
                DienTich = h.IdCanHoNavigation?.DienTich,
                TenToaNha = h.IdCanHoNavigation?.IdToaNhaNavigation?.TenToaNha ?? string.Empty,
                PhongNgu = h.IdCanHoNavigation?.PhongNgu,
                NhaVeSinh = h.IdCanHoNavigation?.NhaVeSinh,

                IdNguoiDung = h.IdNguoiDung,
                HoVaTen = h.IdNguoiDungNavigation?.HoVaTen ?? string.Empty,
                SoDienThoai = h.IdNguoiDungNavigation?.SoDienThoai,
                SoCccd = h.IdNguoiDungNavigation?.SoCccd,
                DiaChi = h.IdNguoiDungNavigation?.DiaChi,
                QueQuan = h.IdNguoiDungNavigation?.QueQuan,
                NgaySinh = h.IdNguoiDungNavigation?.NgaySinh,
                GioiTinh = h.IdNguoiDungNavigation?.GioiTinh,

                IdCanHoCuDan = h.IdCanHoCuDan,
                LoaiHopDong = h.LoaiHopDong,
                TieuDe = h.TieuDe,
                GiaTri = h.GiaTri,
                TienDatCoc = h.TienDatCoc,
                ChuKyThanhToan = h.ChuKyThanhToan,
                NgayHieuLuc = h.NgayHieuLuc,
                NgayHetHan = h.NgayHetHan,
                TrangThai = h.TrangThai,
                DaHetHan = daHetHan,
                SapHetHan = sapHetHan,
                SoNgayConLai = soNgay,
                NgayKy = h.NgayKy,
                ChuKyAnh = h.ChuKyAnh,
                ChuKySoRsa = h.ChuKySoRsa,
                HashHopDong = h.HashHopDong,
                MaXacThuc = h.MaXacThuc,
                DieuKhoan = h.DieuKhoan,
                GhiChu = h.GhiChu,
                NgayTao = h.NgayTao,
                NgayCapNhat = h.NgayCapNhat,
                NguoiTao = h.NguoiTao
            };
        }
    }
}
