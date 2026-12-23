using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.DTOs.NhatKyHeThong;
using WebApplication1.Extensions;
using WebApplication1.Models;
using WebApplication1.Services;

namespace WebApplication1.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Admin")]
    public class NhatKyHeThongController : ControllerBase
    {
        private readonly QuanLyChungCuContext _context;
        private readonly ILogger<NhatKyHeThongController> _logger;

        public NhatKyHeThongController(QuanLyChungCuContext context, ILogger<NhatKyHeThongController> logger)
        {
            _context = context;
            _logger = logger;
        }

        /// <summary>
        /// GET /api/nhatkyhethong
        /// Lấy danh sách nhật ký hệ thống kèm phân trang, tìm kiếm và bộ lọc
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetDanhSach([FromQuery] NhatKyFilterRequest filter)
        {
            try
            {
                var page = filter.PageNumber < 1 ? 1 : filter.PageNumber;
                var pageSize = filter.PageSize < 1 || filter.PageSize > 100 ? 10 : filter.PageSize;

                var query = _context.NhatKyHeThongs
                    .Include(n => n.IdNguoiDungNavigation)
                        .ThenInclude(nd => nd.TaiKhoan)
                    .AsNoTracking();

                // Lọc từ khóa
                if (!string.IsNullOrWhiteSpace(filter.Keyword))
                {
                    var kw = filter.Keyword.Trim().ToLower();
                    query = query.Where(n =>
                        (n.MoTa != null && n.MoTa.ToLower().Contains(kw)) ||
                        n.TenDoiTuong.ToLower().Contains(kw) ||
                        n.HanhDong.ToLower().Contains(kw) ||
                        (n.IdNguoiDungNavigation != null && n.IdNguoiDungNavigation.HoVaTen.ToLower().Contains(kw)) ||
                        (n.IdNguoiDungNavigation != null && n.IdNguoiDungNavigation.TaiKhoan != null && n.IdNguoiDungNavigation.TaiKhoan.Email.ToLower().Contains(kw))
                    );
                }

                // Lọc theo Hành động
                if (!string.IsNullOrWhiteSpace(filter.HanhDong))
                {
                    var hd = filter.HanhDong.Trim();
                    query = query.Where(n => n.HanhDong == hd);
                }

                // Lọc theo Đối tượng
                if (!string.IsNullOrWhiteSpace(filter.TenDoiTuong))
                {
                    var dt = filter.TenDoiTuong.Trim();
                    query = query.Where(n => n.TenDoiTuong == dt);
                }

                // Lọc theo Ngày bắt đầu
                if (filter.TuNgay.HasValue)
                {
                    var startDate = filter.TuNgay.Value.Date;
                    query = query.Where(n => n.NgayTao >= startDate);
                }

                // Lọc theo Ngày kết thúc (hết ngày)
                if (filter.DenNgay.HasValue)
                {
                    var endDate = filter.DenNgay.Value.Date.AddDays(1);
                    query = query.Where(n => n.NgayTao < endDate);
                }

                var total = await query.CountAsync();
                var totalPages = (int)Math.Ceiling((double)total / pageSize);

                var items = await query
                    .OrderByDescending(n => n.NgayTao)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .Select(n => new NhatKyHeThongItemDTO
                    {
                        Id = n.Id,
                        IdNguoiDung = n.IdNguoiDung,
                        TenNguoiDung = n.IdNguoiDungNavigation != null ? n.IdNguoiDungNavigation.HoVaTen : "Hệ thống",
                        Email = n.IdNguoiDungNavigation != null && n.IdNguoiDungNavigation.TaiKhoan != null ? n.IdNguoiDungNavigation.TaiKhoan.Email : null,
                        SoDienThoai = n.IdNguoiDungNavigation != null ? n.IdNguoiDungNavigation.SoDienThoai : null,
                        AnhDaiDien = n.IdNguoiDungNavigation != null ? n.IdNguoiDungNavigation.AnhDaiDien : null,
                        HanhDong = n.HanhDong,
                        TenDoiTuong = n.TenDoiTuong,
                        IdDoiTuong = n.IdDoiTuong,
                        MoTa = n.MoTa,
                        NgayTao = n.NgayTao
                    })
                    .ToListAsync();

                foreach (var item in items)
                    item.AnhDaiDien = FileUrlHelper.NormalizeUploadUrl(Request, item.AnhDaiDien);

                // Thống kê nhanh tổng quan toàn hệ thống
                var totalLogs = await _context.NhatKyHeThongs.CountAsync();
                var totalThem = await _context.NhatKyHeThongs.CountAsync(x => x.HanhDong.Contains("Thêm") || x.HanhDong.Contains("Tạo"));
                var totalSua = await _context.NhatKyHeThongs.CountAsync(x => x.HanhDong.Contains("Sửa") || x.HanhDong.Contains("Cập nhật") || x.HanhDong.Contains("Đổi"));
                var totalXoa = await _context.NhatKyHeThongs.CountAsync(x => x.HanhDong.Contains("Xóa"));
                var totalKhac = totalLogs - (totalThem + totalSua + totalXoa);
                if (totalKhac < 0) totalKhac = 0;

                var res = new NhatKyListResponse
                {
                    Items = items,
                    Total = total,
                    PageNumber = page,
                    PageSize = pageSize,
                    TotalPages = totalPages,
                    Summary = new NhatKySummaryDTO
                    {
                        TotalLogs = totalLogs,
                        TotalThem = totalThem,
                        TotalSua = totalSua,
                        TotalXoa = totalXoa,
                        TotalKhac = totalKhac
                    }
                };

                return Ok(new { success = true, data = res });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách nhật ký hệ thống");
                return StatusCode(500, new { success = false, message = "Lỗi hệ thống khi tải nhật ký." });
            }
        }

        /// <summary>
        /// GET /api/nhatkyhethong/meta
        /// Lấy danh sách các loại hành động và đối tượng đang có để lọc
        /// </summary>
        [HttpGet("meta")]
        public async Task<IActionResult> GetMeta()
        {
            try
            {
                var hanhDongs = await _context.NhatKyHeThongs
                    .Where(n => !string.IsNullOrEmpty(n.HanhDong))
                    .Select(n => n.HanhDong)
                    .Distinct()
                    .OrderBy(x => x)
                    .ToListAsync();

                var doiTuongs = await _context.NhatKyHeThongs
                    .Where(n => !string.IsNullOrEmpty(n.TenDoiTuong))
                    .Select(n => n.TenDoiTuong)
                    .Distinct()
                    .OrderBy(x => x)
                    .ToListAsync();

                return Ok(new
                {
                    success = true,
                    data = new NhatKyMetaResponse
                    {
                        HanhDongs = hanhDongs,
                        DoiTuongs = doiTuongs
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy metadata nhật ký");
                return StatusCode(500, new { success = false, message = "Lỗi khi lấy dữ liệu lọc." });
            }
        }

        /// <summary>
        /// DELETE /api/nhatkyhethong/xoa-cu?soNgay=90
        /// Xóa các bản ghi nhật ký cũ hơn số ngày chỉ định (mặc định 90 ngày)
        /// </summary>
        [HttpDelete("xoa-cu")]
        public async Task<IActionResult> XoaNhatKyCu([FromQuery] int soNgay = 90)
        {
            try
            {
                if (soNgay < 7)
                {
                    return BadRequest(new { success = false, message = "Chỉ được dọn dẹp nhật ký cũ hơn tối thiểu 7 ngày." });
                }

                var hanChot = VnTime.Now.AddDays(-soNgay);
                var banGhiCu = await _context.NhatKyHeThongs
                    .Where(n => n.NgayTao < hanChot)
                    .ToListAsync();

                if (banGhiCu.Count == 0)
                {
                    return Ok(new { success = true, message = $"Không có bản ghi nhật ký nào cũ hơn {soNgay} ngày.", soLuongXoa = 0 });
                }

                _context.NhatKyHeThongs.RemoveRange(banGhiCu);

                // Ghi vết hành động dọn dẹp này
                var idNguoiDung = await User.LayIdNguoiDungAsync(_context);
                if (idNguoiDung.HasValue)
                {
                    _context.NhatKyHeThongs.Add(new NhatKyHeThong
                    {
                        IdNguoiDung = idNguoiDung.Value,
                        HanhDong = "Dọn dẹp",
                        TenDoiTuong = "NhatKyHeThong",
                        IdDoiTuong = 0,
                        MoTa = $"Dọn dẹp {banGhiCu.Count} bản ghi nhật ký cũ hơn {soNgay} ngày",
                        NgayTao = VnTime.Now
                    });
                }

                await _context.SaveChangesAsync();

                return Ok(new
                {
                    success = true,
                    message = $"Đã dọn dẹp thành công {banGhiCu.Count} bản ghi nhật ký cũ hơn {soNgay} ngày.",
                    soLuongXoa = banGhiCu.Count
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi dọn dẹp nhật ký cũ");
                return StatusCode(500, new { success = false, message = "Lỗi hệ thống khi dọn dẹp nhật ký." });
            }
        }

        /// <summary>
        /// POST /api/nhatkyhethong/seed-demo
        /// Tạo dữ liệu nhật ký mẫu phong phú nếu hệ thống chưa có nhiều bản ghi (hỗ trợ thuyết trình / demo)
        /// </summary>
        [HttpPost("seed-demo")]
        public async Task<IActionResult> SeedDemo()
        {
            try
            {
                var idNguoiDung = await User.LayIdNguoiDungAsync(_context);
                if (!idNguoiDung.HasValue)
                {
                    var admin = await _context.NguoiDungs.FirstOrDefaultAsync();
                    idNguoiDung = admin?.Id ?? 1;
                }

                var now = VnTime.Now;
                var sampleLogs = new List<NhatKyHeThong>
                {
                    new NhatKyHeThong { IdNguoiDung = idNguoiDung.Value, HanhDong = "Đăng nhập", TenDoiTuong = "TaiKhoan", IdDoiTuong = 1, MoTa = "Đăng nhập thành công vào hệ thống quản trị", NgayTao = now.AddHours(-1) },
                    new NhatKyHeThong { IdNguoiDung = idNguoiDung.Value, HanhDong = "Cập nhật", TenDoiTuong = "PhanAnh", IdDoiTuong = 1, MoTa = "Cập nhật trạng thái phản ánh #PA-2026-000001 sang: Đang xử lý", NgayTao = now.AddHours(-2) },
                    new NhatKyHeThong { IdNguoiDung = idNguoiDung.Value, HanhDong = "Thêm mới", TenDoiTuong = "ThongBao", IdDoiTuong = 12, MoTa = "Đăng thông báo mới: 'Lịch bảo trì hệ thống PCCC định kỳ Quý 4'", NgayTao = now.AddHours(-5) },
                    new NhatKyHeThong { IdNguoiDung = idNguoiDung.Value, HanhDong = "Sửa", TenDoiTuong = "CanHo", IdDoiTuong = 104, MoTa = "Cập nhật diện tích căn hộ A-1204 từ 78.5m² lên 80.2m²", NgayTao = now.AddHours(-9) },
                    new NhatKyHeThong { IdNguoiDung = idNguoiDung.Value, HanhDong = "Thêm mới", TenDoiTuong = "CanHoCuDan", IdDoiTuong = 45, MoTa = "Thêm cư dân 'Trần Thị Thu Hà' vào căn hộ B-0802 (quan hệ: Thành viên)", NgayTao = now.AddDays(-1) },
                    new NhatKyHeThong { IdNguoiDung = idNguoiDung.Value, HanhDong = "Duyệt", TenDoiTuong = "KetNoiCongDong", IdDoiTuong = 18, MoTa = "Duyệt bài đăng cộng đồng: 'Thanh lý bàn làm việc gỗ sồi tầng 14'", NgayTao = now.AddDays(-1).AddHours(-3) },
                    new NhatKyHeThong { IdNguoiDung = idNguoiDung.Value, HanhDong = "Xóa", TenDoiTuong = "CanHoCuDan", IdDoiTuong = 32, MoTa = "Xóa liên kết cư dân 'Nguyễn Văn Nam' khỏi căn hộ A-0501 (đã chuyển đi)", NgayTao = now.AddDays(-2) },
                    new NhatKyHeThong { IdNguoiDung = idNguoiDung.Value, HanhDong = "Tạo mới", TenDoiTuong = "KhaoSat", IdDoiTuong = 5, MoTa = "Tạo đợt khảo sát cư dân: 'Khảo sát chất lượng dịch vụ vệ sinh và an ninh'", NgayTao = now.AddDays(-3) },
                    new NhatKyHeThong { IdNguoiDung = idNguoiDung.Value, HanhDong = "Cập nhật", TenDoiTuong = "ToaNha", IdDoiTuong = 1, MoTa = "Cập nhật số hotline ban quản lý: 1900 8899", NgayTao = now.AddDays(-4) },
                    new NhatKyHeThong { IdNguoiDung = idNguoiDung.Value, HanhDong = "Khóa", TenDoiTuong = "TaiKhoan", IdDoiTuong = 8, MoTa = "Tạm khóa tài khoản 'cudan_b1002' do nợ phí quá hạn 3 tháng", NgayTao = now.AddDays(-5) },
                };

                _context.NhatKyHeThongs.AddRange(sampleLogs);
                await _context.SaveChangesAsync();

                return Ok(new { success = true, message = $"Đã tạo thành công {sampleLogs.Count} bản ghi nhật ký mẫu phục vụ kiểm thử / demo." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi seed nhật ký mẫu");
                return StatusCode(500, new { success = false, message = "Lỗi hệ thống khi tạo dữ liệu mẫu." });
            }
        }
    }
}
