using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Models;
using WebApplication1.Services;

namespace WebApplication1.Controllers
{
    /// <summary>
    /// Endpoint dành cho cư dân xem hóa đơn của chính mình (không cần role Admin)
    /// </summary>
    [Route("api/cudan/hoadon")]
    [ApiController]
    [Authorize]  // Mọi người dùng đã đăng nhập
    public class HoaDonCuDanController : ControllerBase
    {
        private readonly QuanLyChungCuContext _context;
        private readonly ILogger<HoaDonCuDanController> _logger;

        public HoaDonCuDanController(QuanLyChungCuContext context, ILogger<HoaDonCuDanController> logger)
        {
            _context = context;
            _logger = logger;
        }

        private static string LayTenTrangThai(byte t) => t switch
        {
            0 => "Nháp",
            1 => "Đã phát hành",
            3 => "Đã thanh toán",
            4 => "Quá hạn",
            _ => "Không xác định"
        };

        private static string LayTenPhuongThuc(byte p) => p switch
        {
            0 => "Tiền mặt",
            1 => "Chuyển khoản",
            2 => "Ví điện tử",
            _ => "Khác"
        };

        // GET /api/cudan/hoadon
        // Lấy danh sách hóa đơn của tất cả căn hộ mà cư dân đang ở
        [HttpGet]
        public async Task<IActionResult> GetDanhSachHoaDon(
            [FromQuery] int? thang = null,
            [FromQuery] int? nam = null)
        {
            try
            {
                // Lấy TaiKhoanId từ token
                var claim = User.FindFirst("TaiKhoanId")?.Value;
                if (!int.TryParse(claim, out var taiKhoanId))
                    return Unauthorized(new { success = false, message = "Token không hợp lệ" });

                // Lấy IdNguoiDung
                var idNguoiDung = await _context.TaiKhoans
                    .Where(t => t.Id == taiKhoanId)
                    .Select(t => (int?)t.IdNguoiDung)
                    .FirstOrDefaultAsync();

                if (idNguoiDung == null)
                    return NotFound(new { success = false, message = "Không tìm thấy tài khoản" });

                // Lấy danh sách căn hộ của cư dân đang hoạt động mà có quyền nhận/xem hóa đơn (Chủ hộ, Người thuê hoặc Người đại diện)
                var idCanHoList = await _context.CanHoCuDans
                    .Where(c => c.IdNguoiDung == idNguoiDung.Value 
                             && c.TrangThaiHoatDong 
                             && (c.LoaiQuanHe == 0 || c.LoaiQuanHe == 1 || c.LaNguoiDaiDien))
                    .Select(c => c.IdCanHo)
                    .ToListAsync();

                if (!idCanHoList.Any())
                    return Ok(new { success = true, data = new List<object>() });

                // Tự động chuyển hóa đơn quá hạn chưa thanh toán đủ sang Quá hạn (4)
                await HoaDonStatusHelper.SyncOverdueInvoicesAsync(_context, idCanHoFilter: idCanHoList);

                // Lấy hóa đơn - chỉ hóa đơn đã phát hành trở lên (không lấy Nháp và Đã hủy)
                var query = _context.HoaDons
                    .Where(h => idCanHoList.Contains(h.IdCanHo) && h.TrangThai >= 1 && h.TrangThai != 5)
                    .AsQueryable();

                if (thang.HasValue) query = query.Where(h => h.Thang == thang.Value);
                if (nam.HasValue) query = query.Where(h => h.Nam == nam.Value);

                var list = await query
                    .OrderByDescending(h => h.Nam)
                    .ThenByDescending(h => h.Thang)
                    .Select(h => new
                    {
                        id = h.Id,
                        soHoaDon = h.SoHoaDon,
                        maCanHo = h.IdCanHoNavigation.MaCanHo,
                        thang = (int)h.Thang,
                        nam = (int)h.Nam,
                        ngayLap = h.NgayLap.ToString("yyyy-MM-dd"),
                        hanThanhToan = h.HanThanhToan != null ? h.HanThanhToan.Value.ToString("yyyy-MM-dd") : null,
                        tongTien = h.TongTien,
                        soTienDaTra = h.SoTienDaTra,
                        conLai = h.TongTien - h.SoTienDaTra,
                        trangThai = (int)h.TrangThai,
                        tenTrangThai = LayTenTrangThai(h.TrangThai),
                        ghiChu = h.GhiChu
                    })
                    .ToListAsync();

                return Ok(new { success = true, data = list });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy hóa đơn cư dân");
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        // GET /api/cudan/hoadon/{id}
        // Chi tiết hóa đơn (kèm chi tiết phí và lịch sử thanh toán)
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetChiTiet(int id)
        {
            try
            {
                var claim = User.FindFirst("TaiKhoanId")?.Value;
                if (!int.TryParse(claim, out var taiKhoanId))
                    return Unauthorized(new { success = false, message = "Token không hợp lệ" });

                var idNguoiDung = await _context.TaiKhoans
                    .Where(t => t.Id == taiKhoanId)
                    .Select(t => (int?)t.IdNguoiDung)
                    .FirstOrDefaultAsync();

                if (idNguoiDung == null)
                    return NotFound(new { success = false, message = "Không tìm thấy tài khoản" });

                var idCanHoList = await _context.CanHoCuDans
                    .Where(c => c.IdNguoiDung == idNguoiDung.Value 
                             && c.TrangThaiHoatDong 
                             && (c.LoaiQuanHe == 0 || c.LoaiQuanHe == 1 || c.LaNguoiDaiDien))
                    .Select(c => c.IdCanHo)
                    .ToListAsync();

                await HoaDonStatusHelper.SyncOverdueInvoicesAsync(_context, idCanHoFilter: idCanHoList, hoaDonId: id);

                var hoaDon = await _context.HoaDons
                    .Include(h => h.IdCanHoNavigation)
                    .Include(h => h.NguoiTaoNavigation)
                    .Include(h => h.ChiTietHoaDons)
                        .ThenInclude(ct => ct.IdLoaiPhiNavigation)
                    .Include(h => h.ThanhToans)
                        .ThenInclude(tt => tt.NguoiXacNhanNavigation)
                    .FirstOrDefaultAsync(h => h.Id == id && idCanHoList.Contains(h.IdCanHo));

                if (hoaDon == null)
                    return NotFound(new { success = false, message = "Không tìm thấy hóa đơn" });

                var result = new
                {
                    id = hoaDon.Id,
                    soHoaDon = hoaDon.SoHoaDon,
                    maCanHo = hoaDon.IdCanHoNavigation.MaCanHo,
                    thang = (int)hoaDon.Thang,
                    nam = (int)hoaDon.Nam,
                    ngayLap = hoaDon.NgayLap.ToString("yyyy-MM-dd"),
                    hanThanhToan = hoaDon.HanThanhToan?.ToString("yyyy-MM-dd"),
                    tongTien = hoaDon.TongTien,
                    soTienDaTra = hoaDon.SoTienDaTra,
                    conLai = hoaDon.TongTien - hoaDon.SoTienDaTra,
                    trangThai = (int)hoaDon.TrangThai,
                    tenTrangThai = LayTenTrangThai(hoaDon.TrangThai),
                    ghiChu = hoaDon.GhiChu,
                    nguoiTao = hoaDon.NguoiTaoNavigation?.HoVaTen,
                    ngayTao = hoaDon.NgayTao.ToString("yyyy-MM-dd HH:mm"),
                    chiTiet = hoaDon.ChiTietHoaDons.Select(ct => new
                    {
                        id = ct.Id,
                        tenPhi = ct.IdLoaiPhiNavigation?.TenPhi ?? "",
                        donViTinh = ct.IdLoaiPhiNavigation?.DonViTinh,
                        dienGiai = ct.DienGiai,
                        soLuong = ct.SoLuong,
                        donGia = ct.DonGia,
                        thanhTien = ct.ThanhTien ?? (ct.SoLuong * ct.DonGia)
                    }).ToList(),
                    danhSachThanhToan = hoaDon.ThanhToans
                        .OrderByDescending(tt => tt.NgayThanhToan)
                        .Select(tt => new
                        {
                            id = tt.Id,
                            maGiaoDich = tt.MaGiaoDich,
                            soTien = tt.SoTien,
                            phuongThuc = (int)tt.PhuongThuc,
                            tenPhuongThuc = LayTenPhuongThuc(tt.PhuongThuc),
                            maThamChieu = tt.MaThamChieu,
                            ngayThanhToan = tt.NgayThanhToan.ToString("yyyy-MM-dd HH:mm"),
                            trangThai = (int)tt.TrangThai,
                            tenTrangThai = tt.TrangThai == 1 ? "Đã xác nhận" : "Chờ xác nhận",
                            nguoiXacNhan = tt.NguoiXacNhanNavigation?.HoVaTen,
                            ghiChu = tt.GhiChu
                        }).ToList()
                };

                return Ok(new { success = true, data = result });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy chi tiết hóa đơn cư dân id={Id}", id);
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }
    }
}
