using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.DTOs.HoaDon;
using WebApplication1.Extensions;
using WebApplication1.Models;
using WebApplication1.Services;

namespace WebApplication1.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Admin")]
    public class HoaDonController : ControllerBase
    {
        private readonly QuanLyChungCuContext _context;
        private readonly ILogger<HoaDonController> _logger;

        public HoaDonController(QuanLyChungCuContext context, ILogger<HoaDonController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // Mapping TrangThai -> Tên trạng thái
        private static string LayTenTrangThaiHoaDon(int tt) => tt switch
        {
            0 => "Nháp",
            1 => "Đã phát hành",
            3 => "Đã thanh toán",
            4 => "Quá hạn",
            5 => "Đã hủy",
            _ => "Không xác định"
        };

        // Mapping PhuongThuc -> Tên
        private static string LayTenPhuongThuc(int pt) => pt switch
        {
            0 => "Tiền mặt",
            1 => "Chuyển khoản",
            2 => "Ví điện tử",
            _ => "Không xác định"
        };

        // Mapping TrangThai ThanhToan -> Tên
        private static string LayTenTrangThaiThanhToan(int tt) => tt switch
        {
            0 => "Chờ xác nhận",
            1 => "Đã xác nhận",
            _ => "Không xác định"
        };

        // Nếu không nhập ghi chú, tự động sinh câu mặc định theo đúng căn hộ và kỳ hóa đơn
        private static string ChuanHoaGhiChuMacDinh(string? ghiChu, string maCanHo, int thang, int nam)
        {
            return !string.IsNullOrWhiteSpace(ghiChu)
                ? ghiChu.Trim()
                : $"Thanh toán phí dịch vụ căn hộ {maCanHo} kỳ {thang}/{nam}.";
        }

        // ========== GET /api/hoadon ==========
        [HttpGet]
        public async Task<IActionResult> GetDanhSach(
            [FromQuery] int? thang = null,
            [FromQuery] int? nam = null,
            [FromQuery] int? trangThai = null,
            [FromQuery] string? keyword = null)
        {
            try
            {
                // Tự động chuyển hóa đơn đã phát hành nhưng quá hạn chưa thanh toán đủ sang Quá hạn (4)
                await HoaDonStatusHelper.SyncOverdueInvoicesAsync(_context);

                var query = _context.HoaDons
                    .Include(h => h.IdCanHoNavigation)
                    .Include(h => h.NguoiTaoNavigation)
                    .AsQueryable();

                if (thang.HasValue)
                    query = query.Where(h => h.Thang == thang.Value);

                if (nam.HasValue)
                    query = query.Where(h => h.Nam == nam.Value);

                if (trangThai.HasValue)
                    query = query.Where(h => h.TrangThai == trangThai.Value);

                if (!string.IsNullOrWhiteSpace(keyword))
                {
                    var kw = keyword.Trim().ToLower();
                    query = query.Where(h =>
                        h.SoHoaDon.ToLower().Contains(kw) ||
                        h.IdCanHoNavigation.MaCanHo.ToLower().Contains(kw));
                }

                var list = await query
                    .OrderByDescending(h => h.NgayTao)
                    .Select(h => new HoaDonListDTO
                    {
                        Id = h.Id,
                        SoHoaDon = h.SoHoaDon,
                        MaCanHo = h.IdCanHoNavigation.MaCanHo,
                        Thang = h.Thang,
                        Nam = h.Nam,
                        NgayLap = h.NgayLap.ToString("yyyy-MM-dd"),
                        HanThanhToan = h.HanThanhToan.HasValue ? h.HanThanhToan.Value.ToString("yyyy-MM-dd") : null,
                        TongTien = h.TongTien,
                        SoTienDaTra = h.SoTienDaTra,
                        ConLai = h.TongTien - h.SoTienDaTra,
                        TrangThai = h.TrangThai,
                        TenTrangThai = LayTenTrangThaiHoaDon(h.TrangThai),
                        GhiChu = h.GhiChu,
                        NguoiTao = h.NguoiTaoNavigation != null
                            ? h.NguoiTaoNavigation.HoVaTen
                            : null,
                        NgayTao = h.NgayTao.ToString("yyyy-MM-dd HH:mm")
                    })
                    .ToListAsync();

                return Ok(new { success = true, data = list });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách hóa đơn");
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        // ========== GET /api/hoadon/{id} ==========
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetChiTiet(int id)
        {
            try
            {
                await HoaDonStatusHelper.SyncOverdueInvoicesAsync(_context, hoaDonId: id);

                var h = await _context.HoaDons
                    .Include(x => x.IdCanHoNavigation)
                    .Include(x => x.NguoiTaoNavigation)
                    .Include(x => x.ChiTietHoaDons)
                        .ThenInclude(ct => ct.IdLoaiPhiNavigation)
                    .Include(x => x.ThanhToans)
                        .ThenInclude(tt => tt.NguoiXacNhanNavigation)
                    .FirstOrDefaultAsync(x => x.Id == id);

                if (h == null)
                    return NotFound(new { success = false, message = "Không tìm thấy hóa đơn" });

                var dto = new HoaDonChiTietDTO
                {
                    Id = h.Id,
                    SoHoaDon = h.SoHoaDon,
                    MaCanHo = h.IdCanHoNavigation.MaCanHo,
                    Thang = h.Thang,
                    Nam = h.Nam,
                    NgayLap = h.NgayLap.ToString("yyyy-MM-dd"),
                    HanThanhToan = h.HanThanhToan.HasValue ? h.HanThanhToan.Value.ToString("yyyy-MM-dd") : null,
                    TongTien = h.TongTien,
                    SoTienDaTra = h.SoTienDaTra,
                    ConLai = h.TongTien - h.SoTienDaTra,
                    TrangThai = h.TrangThai,
                    TenTrangThai = LayTenTrangThaiHoaDon(h.TrangThai),
                    GhiChu = h.GhiChu,
                    NguoiTao = h.NguoiTaoNavigation?.HoVaTen,
                    NgayTao = h.NgayTao.ToString("yyyy-MM-dd HH:mm"),
                    ChiTiet = h.ChiTietHoaDons.Select(ct => new ChiTietHoaDonDTO
                    {
                        Id = ct.Id,
                        IdLoaiPhi = ct.IdLoaiPhi,
                        TenPhi = ct.IdLoaiPhiNavigation.TenPhi,
                        DienGiai = ct.DienGiai,
                        SoLuong = ct.SoLuong,
                        DonViTinh = ct.IdLoaiPhiNavigation.DonViTinh,
                        DonGia = ct.DonGia,
                        ThanhTien = ct.ThanhTien ?? (ct.SoLuong * ct.DonGia)
                    }).ToList(),
                    DanhSachThanhToan = h.ThanhToans
                        .OrderByDescending(tt => tt.NgayThanhToan)
                        .Select(tt => new ThanhToanDTO
                        {
                            Id = tt.Id,
                            MaGiaoDich = tt.MaGiaoDich,
                            SoTien = tt.SoTien,
                            PhuongThuc = tt.PhuongThuc,
                            TenPhuongThuc = LayTenPhuongThuc(tt.PhuongThuc),
                            MaThamChieu = tt.MaThamChieu,
                            NgayThanhToan = tt.NgayThanhToan.ToString("yyyy-MM-dd HH:mm"),
                            TrangThai = tt.TrangThai,
                            TenTrangThai = LayTenTrangThaiThanhToan(tt.TrangThai),
                            NguoiXacNhan = tt.NguoiXacNhanNavigation?.HoVaTen,
                            GhiChu = tt.GhiChu
                        }).ToList()
                };

                return Ok(new { success = true, data = dto });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy chi tiết hóa đơn {Id}", id);
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        // ========== POST /api/hoadon ==========
        [HttpPost]
        public async Task<IActionResult> TaoMoi([FromBody] HoaDonCreateDTO request)
        {
            try
            {
                // Kiểm tra căn hộ tồn tại
                var canHo = await _context.CanHos.FirstOrDefaultAsync(c => c.Id == request.IdCanHo);
                if (canHo == null)
                    return BadRequest(new { success = false, message = "Căn hộ không tồn tại" });

                if (request.ChiTiet == null || request.ChiTiet.Count == 0)
                    return BadRequest(new { success = false, message = "Hóa đơn phải có ít nhất 1 khoản phí" });

                var ngayLap = DateOnly.Parse(request.NgayLap);
                DateOnly? hanThanhToan = request.HanThanhToan != null ? DateOnly.Parse(request.HanThanhToan) : null;

                var tongTien = request.ChiTiet.Sum(ct => ct.SoLuong * ct.DonGia);

                var hoaDon = new Models.HoaDon
                {
                    IdToaNha = canHo.IdToaNha,
                    IdCanHo = request.IdCanHo,
                    Thang = (byte)request.Thang,
                    Nam = (short)request.Nam,
                    NgayLap = ngayLap,
                    HanThanhToan = hanThanhToan,
                    TongTien = tongTien,
                    SoTienDaTra = 0,
                    TrangThai = 0, // Nháp
                    GhiChu = ChuanHoaGhiChuMacDinh(request.GhiChu, canHo.MaCanHo, request.Thang, request.Nam),
                    NgayTao = VnTime.Now,
                    SoHoaDon = "TEMP" // Tạm, sẽ cập nhật sau khi có Id
                };

                _context.HoaDons.Add(hoaDon);
                await _context.SaveChangesAsync(); // Để lấy Id

                // Sinh SoHoaDon = "HD{YYYYMM}{id:D4}"
                hoaDon.SoHoaDon = $"HD{request.Nam:0000}{request.Thang:00}{hoaDon.Id:D4}";

                // Ghi người tạo
                var idNguoiDung = await User.LayIdNguoiDungAsync(_context);
                hoaDon.NguoiTao = idNguoiDung;

                // Thêm chi tiết
                foreach (var ct in request.ChiTiet)
                {
                    _context.ChiTietHoaDons.Add(new Models.ChiTietHoaDon
                    {
                        IdHoaDon = hoaDon.Id,
                        IdLoaiPhi = ct.IdLoaiPhi,
                        DienGiai = ct.DienGiai,
                        SoLuong = ct.SoLuong,
                        DonGia = ct.DonGia
                    });
                }

                // Ghi audit
                if (idNguoiDung.HasValue)
                    _context.NhatKyHeThongs.Add(new NhatKyHeThong
                    {
                        IdNguoiDung = idNguoiDung.Value,
                        HanhDong = "Thêm",
                        TenDoiTuong = "HoaDon",
                        IdDoiTuong = hoaDon.Id,
                        MoTa = $"Tạo hóa đơn {hoaDon.SoHoaDon} cho căn hộ {canHo.MaCanHo} tháng {request.Thang}/{request.Nam}",
                        NgayTao = VnTime.Now
                    });

                await _context.SaveChangesAsync();

                return Ok(new
                {
                    success = true,
                    message = "Tạo hóa đơn thành công",
                    data = new { id = hoaDon.Id, soHoaDon = hoaDon.SoHoaDon }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tạo hóa đơn");
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        // ========== POST /api/hoadon/bulk ==========
        [HttpPost("bulk")]
        public async Task<IActionResult> TaoBulk([FromBody] HoaDonBulkCreateDTO request)
        {
            try
            {
                if (request.Thang < 1 || request.Thang > 12 || request.Nam < 2000 || request.Nam > 2100)
                    return BadRequest(new { success = false, message = "Tháng hoặc năm lập hóa đơn không hợp lệ" });

                if (!DateOnly.TryParse(request.NgayLap, out var ngayLap))
                    return BadRequest(new { success = false, message = "Ngày lập không đúng định dạng" });

                DateOnly? hanThanhToan = null;
                if (!string.IsNullOrWhiteSpace(request.HanThanhToan))
                {
                    if (!DateOnly.TryParse(request.HanThanhToan, out var parsedHan))
                        return BadRequest(new { success = false, message = "Hạn thanh toán không đúng định dạng" });
                    if (parsedHan < ngayLap)
                        return BadRequest(new { success = false, message = "Hạn thanh toán không được nhỏ hơn ngày lập" });
                    hanThanhToan = parsedHan;
                }

                // Lấy tất cả căn hộ đang có người ở: Đang ở (1) hoặc Cho thuê (2)
                var danhSachCanHo = await _context.CanHos
                    .Where(c => c.TrangThai == 1 || c.TrangThai == 2)
                    .ToListAsync();

                if (danhSachCanHo.Count == 0)
                    return BadRequest(new { success = false, message = "Không có căn hộ nào đang ở hoặc cho thuê để tạo hóa đơn" });

                // Lấy danh sách loại phí áp dụng: nếu có chỉ định thì lọc theo danh sách, ngược lại lấy tất cả phí định kỳ
                var queryLoaiPhi = _context.LoaiPhis.Where(l => l.TrangThaiHoatDong);
                if (request.IdLoaiPhis != null && request.IdLoaiPhis.Count > 0)
                {
                    queryLoaiPhi = queryLoaiPhi.Where(l => request.IdLoaiPhis.Contains(l.Id));
                }
                else
                {
                    queryLoaiPhi = queryLoaiPhi.Where(l => l.LaPhiDinhKy);
                }
                var danhSachLoaiPhi = await queryLoaiPhi.ToListAsync();
                if (danhSachLoaiPhi.Count == 0)
                {
                    return BadRequest(new { success = false, message = "Không tìm thấy loại phí nào để tạo hóa đơn" });
                }

                // Lấy các cặp (IdCanHo, IdLoaiPhi) đã có hóa đơn CHƯA BỊ HỦY (TrangThai != 5) trong tháng/năm này để không tạo trùng lặp
                var idLoaiPhisChon = danhSachLoaiPhi.Select(l => l.Id).ToList();
                var daLap = await _context.ChiTietHoaDons
                    .Where(ct => ct.IdHoaDonNavigation.Thang == request.Thang &&
                                 ct.IdHoaDonNavigation.Nam == request.Nam &&
                                 ct.IdHoaDonNavigation.TrangThai != 5 &&
                                 idLoaiPhisChon.Contains(ct.IdLoaiPhi))
                    .Select(ct => new { ct.IdHoaDonNavigation.IdCanHo, ct.IdLoaiPhi })
                    .ToListAsync();

                var daLapSet = new HashSet<(int IdCanHo, int IdLoaiPhi)>(
                    daLap.Select(x => (x.IdCanHo, x.IdLoaiPhi))
                );

                var idNguoiDung = await User.LayIdNguoiDungAsync(_context);
                int soThanhCong = 0;
                int soBoqua = 0;
                int soLoi = 0;

                foreach (var canHo in danhSachCanHo)
                {
                    // Lọc ra các loại phí mà căn hộ này CHƯA được tạo hóa đơn trong tháng này
                    var phiChuaLap = danhSachLoaiPhi
                        .Where(lp => !daLapSet.Contains((canHo.Id, lp.Id)))
                        .ToList();

                    if (phiChuaLap.Count == 0)
                    {
                        // Căn hộ đã có đủ các loại phí được chọn trong tháng này -> bỏ qua
                        soBoqua++;
                        continue;
                    }

                    foreach (var loaiPhi in phiChuaLap)
                    {
                        try
                        {
                            var chiTietList = new List<Models.ChiTietHoaDon>();
                            decimal tongTien = 0;

                            decimal soLuong = 1;
                            decimal donGia = loaiPhi.DonGia;
                            string? dienGiai = null;

                            if (loaiPhi.CachTinh == 0) // Cố định
                            {
                                soLuong = 1;
                                donGia = loaiPhi.DonGia;
                            }
                            else if (loaiPhi.CachTinh == 1) // Theo m²
                            {
                                if (!canHo.DienTich.HasValue || canHo.DienTich.Value <= 0)
                                {
                                    soBoqua++;
                                    continue; // Bỏ qua nếu không có diện tích
                                }
                                soLuong = canHo.DienTich.Value;
                                donGia = loaiPhi.DonGia;
                                dienGiai = $"Diện tích: {canHo.DienTich.Value:N1} m²";
                            }
                            else if (loaiPhi.CachTinh == 2) // Theo chỉ số điện/nước
                            {
                                var chiSo = await _context.ChiSoDienNuocs
                                    .FirstOrDefaultAsync(cs =>
                                        cs.IdCanHo == canHo.Id &&
                                        cs.IdLoaiPhi == loaiPhi.Id &&
                                        cs.Thang == request.Thang &&
                                        cs.Nam == request.Nam);

                                if (chiSo == null || !chiSo.SoLuongTieuThu.HasValue)
                                {
                                    soBoqua++;
                                    continue; // Bỏ qua nếu chưa có chỉ số
                                }

                                soLuong = chiSo.SoLuongTieuThu.Value;
                                donGia = loaiPhi.DonGia;
                                dienGiai = $"Tiêu thụ: {soLuong:N0} {loaiPhi.DonViTinh ?? ""}".Trim();
                            }
                            else if (loaiPhi.CachTinh == 3) // Theo phương tiện thực tế
                            {
                                var danhSachXe = await _context.PhuongTiens
                                    .Include(p => p.IdLoaiPhuongTienNavigation)
                                    .Where(p => p.IdCanHo == canHo.Id && p.TrangThai == 1) // 1 = Đang sử dụng
                                    .ToListAsync();

                                if (danhSachXe.Count == 0)
                                {
                                    soBoqua++;
                                    continue; // Căn hộ không có xe thì không tính khoản phí này
                                }

                                var nhomXe = danhSachXe
                                    .GroupBy(p => new
                                    {
                                        p.IdLoaiPhuongTien,
                                        p.IdLoaiPhuongTienNavigation.TenLoai,
                                        p.IdLoaiPhuongTienNavigation.PhiHangThang
                                    })
                                    .ToList();

                                foreach (var grp in nhomXe)
                                {
                                    int soLuongXe = grp.Count();
                                    decimal donGiaXe = grp.Key.PhiHangThang;
                                    var bienSoList = grp.Select(x => x.BienSo).Where(b => !string.IsNullOrWhiteSpace(b)).ToList();
                                    string bienSoStr = bienSoList.Count > 0 ? $": {string.Join(", ", bienSoList)}" : "";
                                    string dienGiaiXe = $"{grp.Key.TenLoai} ({soLuongXe} xe{bienSoStr})";

                                    var thanhTienXe = soLuongXe * donGiaXe;
                                    tongTien += thanhTienXe;

                                    chiTietList.Add(new Models.ChiTietHoaDon
                                    {
                                        IdLoaiPhi = loaiPhi.Id,
                                        DienGiai = dienGiaiXe,
                                        SoLuong = soLuongXe,
                                        DonGia = donGiaXe
                                    });
                                }
                            }

                            if (loaiPhi.CachTinh != 3)
                            {
                                var thanhTien = soLuong * donGia;
                                tongTien += thanhTien;

                                chiTietList.Add(new Models.ChiTietHoaDon
                                {
                                    IdLoaiPhi = loaiPhi.Id,
                                    DienGiai = dienGiai,
                                    SoLuong = soLuong,
                                    DonGia = donGia
                                });
                            }

                            if (chiTietList.Count == 0 || tongTien <= 0)
                            {
                                soBoqua++;
                                continue;
                            }

                            var ghiChuHoaDon = string.IsNullOrWhiteSpace(request.GhiChu)
                                ? $"Thanh toán {loaiPhi.TenPhi} căn hộ {canHo.MaCanHo} kỳ {request.Thang}/{request.Nam}."
                                : request.GhiChu.Trim();

                            var hoaDon = new Models.HoaDon
                            {
                                IdToaNha = canHo.IdToaNha,
                                IdCanHo = canHo.Id,
                                Thang = (byte)request.Thang,
                                Nam = (short)request.Nam,
                                NgayLap = ngayLap,
                                HanThanhToan = hanThanhToan,
                                TongTien = tongTien,
                                SoTienDaTra = 0,
                                TrangThai = 0, // Nháp
                                GhiChu = ghiChuHoaDon,
                                NguoiTao = idNguoiDung,
                                NgayTao = VnTime.Now,
                                SoHoaDon = "TEMP"
                            };

                            _context.HoaDons.Add(hoaDon);
                            await _context.SaveChangesAsync();

                            hoaDon.SoHoaDon = $"HD{request.Nam:0000}{request.Thang:00}{hoaDon.Id:D4}";

                            foreach (var ct in chiTietList)
                            {
                                ct.IdHoaDon = hoaDon.Id;
                                _context.ChiTietHoaDons.Add(ct);
                            }

                            if (idNguoiDung.HasValue)
                                _context.NhatKyHeThongs.Add(new NhatKyHeThong
                                {
                                    IdNguoiDung = idNguoiDung.Value,
                                    HanhDong = "Thêm",
                                    TenDoiTuong = "HoaDon",
                                    IdDoiTuong = hoaDon.Id,
                                    MoTa = $"[Bulk] Tạo hóa đơn {hoaDon.SoHoaDon} ({loaiPhi.TenPhi}) căn hộ {canHo.MaCanHo} tháng {request.Thang}/{request.Nam}",
                                    NgayTao = VnTime.Now
                                });

                            await _context.SaveChangesAsync();
                            soThanhCong++;
                        }
                        catch (Exception exInner)
                        {
                            _logger.LogWarning(exInner, "Lỗi tạo hóa đơn bulk cho căn hộ {IdCanHo}, phí {IdLoaiPhi}", canHo.Id, loaiPhi.Id);
                            soLoi++;
                        }
                    }
                }

                return Ok(new
                {
                    success = true,
                    message = $"Tạo hàng loạt hoàn tất: {soThanhCong} thành công, {soBoqua} bỏ qua, {soLoi} lỗi",
                    data = new { soThanhCong, soBoqua, soLoi }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tạo hóa đơn hàng loạt");
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        // ========== PATCH /api/hoadon/{id}/phat-hanh ==========
        [HttpPatch("{id:int}/phat-hanh")]
        public async Task<IActionResult> PhatHanh(int id)
        {
            try
            {
                var hoaDon = await _context.HoaDons
                    .Include(h => h.IdCanHoNavigation)
                    .FirstOrDefaultAsync(h => h.Id == id);

                if (hoaDon == null)
                    return NotFound(new { success = false, message = "Không tìm thấy hóa đơn" });

                if (hoaDon.TrangThai != 0)
                    return BadRequest(new { success = false, message = "Chỉ có thể phát hành hóa đơn ở trạng thái Nháp" });

                var today = DateOnly.FromDateTime(VnTime.Today);
                hoaDon.TrangThai = (hoaDon.HanThanhToan.HasValue && hoaDon.HanThanhToan.Value < today && hoaDon.SoTienDaTra < hoaDon.TongTien)
                    ? (byte)4 // Quá hạn
                    : (byte)1; // Đã phát hành

                var idNguoiDung = await User.LayIdNguoiDungAsync(_context);
                if (idNguoiDung.HasValue)
                    _context.NhatKyHeThongs.Add(new NhatKyHeThong
                    {
                        IdNguoiDung = idNguoiDung.Value,
                        HanhDong = "Phát hành",
                        TenDoiTuong = "HoaDon",
                        IdDoiTuong = id,
                        MoTa = $"Phát hành hóa đơn {hoaDon.SoHoaDon} căn hộ {hoaDon.IdCanHoNavigation.MaCanHo}",
                        NgayTao = VnTime.Now
                    });

                await _context.SaveChangesAsync();
                return Ok(new { success = true, message = "Phát hành hóa đơn thành công" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi phát hành hóa đơn {Id}", id);
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        // ========== PATCH /api/hoadon/{id}/huy ==========
        [HttpPatch("{id:int}/huy")]
        public async Task<IActionResult> Huy(int id)
        {
            try
            {
                var hoaDon = await _context.HoaDons
                    .Include(h => h.IdCanHoNavigation)
                    .FirstOrDefaultAsync(h => h.Id == id);

                if (hoaDon == null)
                    return NotFound(new { success = false, message = "Không tìm thấy hóa đơn" });

                if (hoaDon.TrangThai == 3)
                    return BadRequest(new { success = false, message = "Không thể hủy hóa đơn đã thanh toán đủ" });

                if (hoaDon.TrangThai == 5)
                    return BadRequest(new { success = false, message = "Hóa đơn đã bị hủy trước đó" });

                hoaDon.TrangThai = 5; // Đã hủy

                var idNguoiDung = await User.LayIdNguoiDungAsync(_context);
                if (idNguoiDung.HasValue)
                    _context.NhatKyHeThongs.Add(new NhatKyHeThong
                    {
                        IdNguoiDung = idNguoiDung.Value,
                        HanhDong = "Hủy",
                        TenDoiTuong = "HoaDon",
                        IdDoiTuong = id,
                        MoTa = $"Hủy hóa đơn {hoaDon.SoHoaDon} căn hộ {hoaDon.IdCanHoNavigation.MaCanHo}",
                        NgayTao = VnTime.Now
                    });

                await _context.SaveChangesAsync();
                return Ok(new { success = true, message = "Hủy hóa đơn thành công" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi hủy hóa đơn {Id}", id);
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        // ========== DELETE /api/hoadon/{id} ==========
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Xoa(int id)
        {
            try
            {
                var hoaDon = await _context.HoaDons
                    .Include(h => h.ChiTietHoaDons)
                    .Include(h => h.ThanhToans)
                    .Include(h => h.IdCanHoNavigation)
                    .FirstOrDefaultAsync(h => h.Id == id);

                if (hoaDon == null)
                    return NotFound(new { success = false, message = "Không tìm thấy hóa đơn" });

                if (hoaDon.TrangThai != 0 && hoaDon.TrangThai != 5)
                    return BadRequest(new { success = false, message = "Chỉ có thể xóa hóa đơn ở trạng thái Nháp hoặc Đã hủy" });

                if (hoaDon.SoTienDaTra > 0 || hoaDon.ThanhToans.Count > 0)
                    return BadRequest(new { success = false, message = "Không thể xóa hóa đơn đã có giao dịch thanh toán" });

                var soHoaDon = hoaDon.SoHoaDon;
                var maCanHo = hoaDon.IdCanHoNavigation.MaCanHo;

                _context.ChiTietHoaDons.RemoveRange(hoaDon.ChiTietHoaDons);
                _context.ThanhToans.RemoveRange(hoaDon.ThanhToans);
                _context.HoaDons.Remove(hoaDon);

                var idNguoiDung = await User.LayIdNguoiDungAsync(_context);
                if (idNguoiDung.HasValue)
                    _context.NhatKyHeThongs.Add(new NhatKyHeThong
                    {
                        IdNguoiDung = idNguoiDung.Value,
                        HanhDong = "Xóa",
                        TenDoiTuong = "HoaDon",
                        IdDoiTuong = id,
                        MoTa = $"Xóa hóa đơn {soHoaDon} căn hộ {maCanHo}",
                        NgayTao = VnTime.Now
                    });

                await _context.SaveChangesAsync();
                return Ok(new { success = true, message = "Xóa hóa đơn thành công" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xóa hóa đơn {Id}", id);
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        // ========== POST /api/hoadon/{id}/thanh-toan ==========
        [HttpPost("{id:int}/thanh-toan")]
        public async Task<IActionResult> GhiNhanThanhToan(int id, [FromBody] ThanhToanCreateDTO request)
        {
            try
            {
                var hoaDon = await _context.HoaDons
                    .Include(h => h.IdCanHoNavigation)
                    .FirstOrDefaultAsync(h => h.Id == id);

                if (hoaDon == null)
                    return NotFound(new { success = false, message = "Không tìm thấy hóa đơn" });

                if (hoaDon.TrangThai == 3)
                    return BadRequest(new { success = false, message = "Hóa đơn đã được thanh toán đủ" });

                if (hoaDon.TrangThai == 5)
                    return BadRequest(new { success = false, message = "Hóa đơn đã bị hủy" });

                if (hoaDon.TrangThai == 0)
                    return BadRequest(new { success = false, message = "Hóa đơn chưa được phát hành" });

                var conLai = hoaDon.TongTien - hoaDon.SoTienDaTra;
                if (conLai <= 0)
                    return BadRequest(new { success = false, message = "Hóa đơn đã được thanh toán đủ" });

                if (request.SoTien != conLai)
                    return BadRequest(new { success = false, message = "Số tiền thanh toán phải bằng đúng số tiền còn lại của hóa đơn" });

                if (request.PhuongThuc != 0 && request.PhuongThuc != 1)
                    return BadRequest(new { success = false, message = "Phương thức thanh toán chỉ hỗ trợ Tiền mặt hoặc Chuyển khoản" });

                var soTienThanhToan = conLai;
                var idNguoiDung = await User.LayIdNguoiDungAsync(_context);

                // Sinh mã giao dịch
                var timestamp = VnTime.Now.ToString("yyyyMMddHHmmss");
                var random4 = new Random().Next(1000, 9999).ToString();
                var maGiaoDich = $"TT{timestamp}{random4}";

                var ngayThanhToan = DateTime.Parse(request.NgayThanhToan);

                var thanhToan = new Models.ThanhToan
                {
                    MaGiaoDich = maGiaoDich,
                    IdHoaDon = id,
                    SoTien = soTienThanhToan,
                    PhuongThuc = (byte)request.PhuongThuc,
                    MaThamChieu = request.MaThamChieu,
                    NgayThanhToan = ngayThanhToan,
                    TrangThai = 1, // Đã xác nhận (BQL nhập tay)
                    NguoiXacNhan = idNguoiDung,
                    NgayXacNhan = VnTime.Now,
                    GhiChu = request.GhiChu
                };

                _context.ThanhToans.Add(thanhToan);

                // Cập nhật SoTienDaTra và TrangThai HoaDon
                hoaDon.SoTienDaTra += soTienThanhToan;
                if (hoaDon.SoTienDaTra >= hoaDon.TongTien)
                    hoaDon.TrangThai = 3; // Đã thanh toán đủ

                // Ghi audit
                if (idNguoiDung.HasValue)
                    _context.NhatKyHeThongs.Add(new NhatKyHeThong
                    {
                        IdNguoiDung = idNguoiDung.Value,
                        HanhDong = "Thanh toán",
                        TenDoiTuong = "HoaDon",
                        IdDoiTuong = id,
                        MoTa = $"Ghi nhận thanh toán {soTienThanhToan:N0} VNĐ cho hóa đơn {hoaDon.SoHoaDon} căn hộ {hoaDon.IdCanHoNavigation.MaCanHo}",
                        NgayTao = VnTime.Now
                    });

                await _context.SaveChangesAsync();

                return Ok(new
                {
                    success = true,
                    message = "Ghi nhận thanh toán thành công",
                    data = new
                    {
                        maGiaoDich,
                        soTienDaTra = hoaDon.SoTienDaTra,
                        conLai = hoaDon.TongTien - hoaDon.SoTienDaTra,
                        trangThaiHoaDon = hoaDon.TrangThai,
                        tenTrangThaiHoaDon = LayTenTrangThaiHoaDon(hoaDon.TrangThai)
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi ghi nhận thanh toán cho hóa đơn {Id}", id);
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }

        // ========== GET /api/hoadon/{id}/thanh-toan ==========
        [HttpGet("{id:int}/thanh-toan")]
        public async Task<IActionResult> GetDanhSachThanhToan(int id)
        {
            try
            {
                var hoaDon = await _context.HoaDons.FirstOrDefaultAsync(h => h.Id == id);
                if (hoaDon == null)
                    return NotFound(new { success = false, message = "Không tìm thấy hóa đơn" });

                var list = await _context.ThanhToans
                    .Include(tt => tt.NguoiXacNhanNavigation)
                    .Where(tt => tt.IdHoaDon == id)
                    .OrderByDescending(tt => tt.NgayThanhToan)
                    .Select(tt => new ThanhToanDTO
                    {
                        Id = tt.Id,
                        MaGiaoDich = tt.MaGiaoDich,
                        SoTien = tt.SoTien,
                        PhuongThuc = tt.PhuongThuc,
                        TenPhuongThuc = LayTenPhuongThuc(tt.PhuongThuc),
                        MaThamChieu = tt.MaThamChieu,
                        NgayThanhToan = tt.NgayThanhToan.ToString("yyyy-MM-dd HH:mm"),
                        TrangThai = tt.TrangThai,
                        TenTrangThai = LayTenTrangThaiThanhToan(tt.TrangThai),
                        NguoiXacNhan = tt.NguoiXacNhanNavigation != null ? tt.NguoiXacNhanNavigation.HoVaTen : null,
                        GhiChu = tt.GhiChu
                    })
                    .ToListAsync();

                return Ok(new { success = true, data = list });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách thanh toán của hóa đơn {Id}", id);
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống" });
            }
        }
    }
}
