using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Models;
using WebApplication1.Services;

namespace WebApplication1.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ThongKeController : ControllerBase
    {
        private readonly QuanLyChungCuContext _context;
        private readonly ILogger<ThongKeController> _logger;

        public ThongKeController(QuanLyChungCuContext context, ILogger<ThongKeController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET /api/thongke/tong-quan?nam=2026&thang=11&idToaNha=0
        [HttpGet("tong-quan")]
        public async Task<IActionResult> GetThongKeTongQuan([FromQuery] int? nam, [FromQuery] int? thang, [FromQuery] int? idToaNha)
        {
            try
            {
                int targetNam = nam.HasValue && nam.Value > 2000 ? nam.Value : VnTime.Today.Year;
                bool isFilterThang = thang.HasValue && thang.Value >= 1 && thang.Value <= 12;
                int targetThang = isFilterThang ? thang.Value : 0;
                var today = DateOnly.FromDateTime(VnTime.Today);

                // ==========================================
                // 1. TÀI CHÍNH & THU PHÍ (HOADON)
                // ==========================================
                // Trạng thái hóa đơn: 0: Nháp, 1: Đã phát hành, 3: Đã thanh toán, 4: Quá hạn, 5: Đã hủy
                var hoaDonNamQuery = _context.HoaDons
                    .Include(h => h.IdCanHoNavigation)
                        .ThenInclude(c => c.IdToaNhaNavigation)
                    .AsNoTracking()
                    .Where(h => h.Nam == targetNam && h.TrangThai != 5); // Bỏ qua hóa đơn đã hủy (5)

                if (idToaNha.HasValue && idToaNha.Value > 0)
                {
                    hoaDonNamQuery = hoaDonNamQuery.Where(h => h.IdToaNha == idToaNha.Value || h.IdCanHoNavigation.IdToaNha == idToaNha.Value);
                }

                var listHoaDonNam = await hoaDonNamQuery.ToListAsync();

                // Danh sách hóa đơn dùng để tính KPI, cơ cấu nguồn thu và top nợ phí theo kỳ lọc (Tháng hoặc Cả năm)
                var listHoaDon = isFilterThang 
                    ? listHoaDonNam.Where(h => h.Thang == targetThang).ToList() 
                    : listHoaDonNam;

                decimal tongPhaiThu = listHoaDon.Sum(h => h.TongTien);
                decimal tongDaThu = listHoaDon.Sum(h => h.SoTienDaTra);
                decimal tongConNo = Math.Max(0, tongPhaiThu - tongDaThu);
                double tyLeThuPhi = tongPhaiThu > 0 ? Math.Round((double)tongDaThu / (double)tongPhaiThu * 100, 1) : 0;
                
                // Đã thanh toán: TrangThai == 3 hoặc đã trả đủ tiền
                int soHoaDonDaThanhToan = listHoaDon.Count(h => h.TrangThai == 3 || (h.SoTienDaTra >= h.TongTien && h.TongTien > 0));
                // Còn nợ / Chưa nộp: TrangThai != 3 và chưa trả hết
                int soHoaDonChuaThanhToan = listHoaDon.Count(h => h.TrangThai != 3 && (h.SoTienDaTra < h.TongTien));

                // Doanh thu theo 12 tháng (luôn lấy theo cả năm để vẽ biểu đồ so sánh các tháng)
                var doanhThu12Thang = new List<object>();
                for (int m = 1; m <= 12; m++)
                {
                    var hdsThang = listHoaDonNam.Where(h => h.Thang == m).ToList();
                    decimal phaiThu = hdsThang.Sum(h => h.TongTien);
                    decimal daThu = hdsThang.Sum(h => h.SoTienDaTra);
                    doanhThu12Thang.Add(new
                    {
                        thang = $"T{m}",
                        thangSo = m,
                        phaiThu = phaiThu,
                        daThu = daThu,
                        conNo = Math.Max(0, phaiThu - daThu)
                    });
                }

                // Cơ cấu nguồn thu theo loại phí (ChiTietHoaDon) theo kỳ lọc
                var listHoaDonIds = listHoaDon.Select(h => h.Id).ToList();
                var chiTietList = await _context.ChiTietHoaDons
                    .Include(ct => ct.IdLoaiPhiNavigation)
                    .Where(ct => listHoaDonIds.Contains(ct.IdHoaDon))
                    .AsNoTracking()
                    .ToListAsync();

                var coCauNguonThu = chiTietList
                    .GroupBy(ct => ct.IdLoaiPhiNavigation?.TenPhi ?? (string.IsNullOrWhiteSpace(ct.DienGiai) ? "Phí khác" : ct.DienGiai))
                    .Select(g => new
                    {
                        tenPhi = g.Key,
                        soTien = g.Sum(x => x.ThanhTien),
                        tyLe = tongPhaiThu > 0 ? Math.Round((double)g.Sum(x => x.ThanhTien) / (double)tongPhaiThu * 100, 1) : 0
                    })
                    .OrderByDescending(x => x.soTien)
                    .ToList();

                // Top căn hộ nợ phí theo kỳ lọc
                var topCanHoNoPhi = listHoaDon
                    .Where(h => (h.TongTien - h.SoTienDaTra) > 0)
                    .GroupBy(h => new { h.IdCanHo, MaCanHo = h.IdCanHoNavigation != null ? h.IdCanHoNavigation.MaCanHo : $"Căn #{h.IdCanHo}" })
                    .Select(g => new
                    {
                        idCanHo = g.Key.IdCanHo,
                        maCanHo = g.Key.MaCanHo,
                        soTienNo = g.Sum(x => x.TongTien - x.SoTienDaTra),
                        soThangNo = g.Select(x => x.Thang).Distinct().Count()
                    })
                    .OrderByDescending(x => x.soTienNo)
                    .Take(5)
                    .ToList();

                // ==========================================
                // 2. CĂN HỘ & CƯ DÂN
                // ==========================================
                var canHoQuery = _context.CanHos
                    .Include(c => c.IdToaNhaNavigation)
                    .AsNoTracking()
                    .AsQueryable();

                if (idToaNha.HasValue && idToaNha.Value > 0)
                {
                    canHoQuery = canHoQuery.Where(c => c.IdToaNha == idToaNha.Value);
                }

                var listCanHo = await canHoQuery.ToListAsync();
                int tongSoCanHo = listCanHo.Count;
                int soCanHoDangO = listCanHo.Count(c => c.TrangThai == 1);
                int soCanHoChoThue = listCanHo.Count(c => c.TrangThai == 2);
                int soCanHoTrong = listCanHo.Count(c => c.TrangThai == 0);
                int soCanHoSuaChua = listCanHo.Count(c => c.TrangThai == 3);
                int soCanHoCoNguoiO = soCanHoDangO + soCanHoChoThue; // Gộp các căn không trống (đang ở hoặc cho thuê)
                double tyLeLapDay = tongSoCanHo > 0 ? Math.Round((double)soCanHoCoNguoiO / tongSoCanHo * 100, 1) : 0;

                // Thống kê cư dân đang ở
                var canHoIds = listCanHo.Select(c => c.Id).ToList();
                var cuDanQuery = _context.CanHoCuDans
                    .Include(c => c.IdNguoiDungNavigation)
                    .Where(c => canHoIds.Contains(c.IdCanHo) && c.TrangThaiHoatDong)
                    .AsNoTracking();

                var listCuDan = await cuDanQuery.ToListAsync();
                int tongSoCuDan = listCuDan.Count;
                int soChuHo = listCuDan.Count(c => c.LoaiQuanHe == 0);
                int soNguoiThue = listCuDan.Count(c => c.LoaiQuanHe == 1);
                int soThanhVien = listCuDan.Count(c => c.LoaiQuanHe == 2);
                int soNam = listCuDan.Count(c => c.IdNguoiDungNavigation?.GioiTinh == 1);
                int soNu = listCuDan.Count(c => c.IdNguoiDungNavigation?.GioiTinh == 0);

                // Biến động cư dân trong năm (theo NgayChuyenDen / NgayChuyenDi)
                var bienDongCuDan = new List<object>();
                for (int m = 1; m <= 12; m++)
                {
                    int den = await _context.CanHoCuDans.CountAsync(c => canHoIds.Contains(c.IdCanHo) && c.NgayChuyenDen.HasValue && c.NgayChuyenDen.Value.Year == targetNam && c.NgayChuyenDen.Value.Month == m);
                    int di = await _context.CanHoCuDans.CountAsync(c => canHoIds.Contains(c.IdCanHo) && c.NgayChuyenDi.HasValue && c.NgayChuyenDi.Value.Year == targetNam && c.NgayChuyenDi.Value.Month == m);
                    bienDongCuDan.Add(new { thang = $"T{m}", thangSo = m, den, di });
                }

                int soCuDanChuyenDenTrongKy = isFilterThang
                    ? await _context.CanHoCuDans.CountAsync(c => canHoIds.Contains(c.IdCanHo) && c.NgayChuyenDen.HasValue && c.NgayChuyenDen.Value.Year == targetNam && c.NgayChuyenDen.Value.Month == targetThang)
                    : await _context.CanHoCuDans.CountAsync(c => canHoIds.Contains(c.IdCanHo) && c.NgayChuyenDen.HasValue && c.NgayChuyenDen.Value.Year == targetNam);

                int soCuDanChuyenDiTrongKy = isFilterThang
                    ? await _context.CanHoCuDans.CountAsync(c => canHoIds.Contains(c.IdCanHo) && c.NgayChuyenDi.HasValue && c.NgayChuyenDi.Value.Year == targetNam && c.NgayChuyenDi.Value.Month == targetThang)
                    : await _context.CanHoCuDans.CountAsync(c => canHoIds.Contains(c.IdCanHo) && c.NgayChuyenDi.HasValue && c.NgayChuyenDi.Value.Year == targetNam);

                // ==========================================
                // 3. ĐIỆN & NƯỚC (CHISODIENNUOC)
                // ==========================================
                var chiSoNamQuery = _context.ChiSoDienNuocs
                    .Include(cs => cs.IdCanHoNavigation)
                    .Include(cs => cs.IdLoaiPhiNavigation)
                    .Where(cs => canHoIds.Contains(cs.IdCanHo) && cs.Nam == targetNam)
                    .AsNoTracking();

                var listChiSoNam = await chiSoNamQuery.ToListAsync();

                // Lọc theo nước (MaPhi.Contains("NUOC")) hoặc điện
                var listNuocNam = listChiSoNam.Where(cs => cs.IdLoaiPhiNavigation?.MaPhi?.Contains("NUOC") == true || cs.IdLoaiPhiNavigation?.TenPhi?.ToLower().Contains("nước") == true).ToList();
                var listDienNam = listChiSoNam.Where(cs => cs.IdLoaiPhiNavigation?.MaPhi?.Contains("DIEN") == true || cs.IdLoaiPhiNavigation?.TenPhi?.ToLower().Contains("điện") == true).ToList();

                var listNuoc = isFilterThang ? listNuocNam.Where(x => x.Thang == targetThang).ToList() : listNuocNam;
                var listDien = isFilterThang ? listDienNam.Where(x => x.Thang == targetThang).ToList() : listDienNam;

                decimal tongNuoc = listNuoc.Sum(x => x.SoLuongTieuThu ?? 0);
                decimal tongDien = listDien.Sum(x => x.SoLuongTieuThu ?? 0);

                var dienNuoc12Thang = new List<object>();
                for (int m = 1; m <= 12; m++)
                {
                    decimal nuocThang = listNuocNam.Where(x => x.Thang == m).Sum(x => x.SoLuongTieuThu ?? 0);
                    decimal dienThang = listDienNam.Where(x => x.Thang == m).Sum(x => x.SoLuongTieuThu ?? 0);
                    dienNuoc12Thang.Add(new { thang = $"T{m}", thangSo = m, dien = dienThang, nuoc = nuocThang });
                }

                // Top căn hộ tiêu thụ nước nhiều nhất theo kỳ lọc
                var topTieuThuNuoc = listNuoc
                    .GroupBy(x => new { x.IdCanHo, MaCanHo = x.IdCanHoNavigation != null ? x.IdCanHoNavigation.MaCanHo : $"Căn #{x.IdCanHo}" })
                    .Select(g => new
                    {
                        idCanHo = g.Key.IdCanHo,
                        maCanHo = g.Key.MaCanHo,
                        soLuong = g.Sum(x => x.SoLuongTieuThu ?? 0)
                    })
                    .OrderByDescending(x => x.soLuong)
                    .Take(5)
                    .ToList();

                // ==========================================
                // 4. HỢP ĐỒNG & VẬN HÀNH (HOPDONG & PHANANH)
                // ==========================================
                var hopDongQuery = _context.HopDongs
                    .Where(h => canHoIds.Contains(h.IdCanHo))
                    .AsNoTracking();

                var listHopDong = await hopDongQuery.ToListAsync();
                int tongHopDong = listHopDong.Count;
                int hopDongHieuLuc = listHopDong.Count(h => h.TrangThai == 1 && (!h.NgayHetHan.HasValue || h.NgayHetHan.Value >= today));
                int hopDongSapHetHan = listHopDong.Count(h => h.TrangThai == 1 && h.NgayHetHan.HasValue && h.NgayHetHan.Value >= today && h.NgayHetHan.Value <= today.AddDays(20));
                int hopDongDaHetHan = listHopDong.Count(h => h.TrangThai == 1 && h.NgayHetHan.HasValue && h.NgayHetHan.Value < today);
                int hopDongDaThanhLy = listHopDong.Count(h => h.TrangThai == 2);
                int hopDongMuaBan = listHopDong.Count(h => h.TrangThai == 1 && h.LoaiHopDong == 0);
                int hopDongThue = listHopDong.Count(h => h.TrangThai == 1 && h.LoaiHopDong == 1);
                decimal tongGiaTriMuaBan = listHopDong.Where(h => h.TrangThai == 1 && h.LoaiHopDong == 0).Sum(h => h.GiaTri);
                decimal tongGiaTriThueThang = listHopDong.Where(h => h.TrangThai == 1 && h.LoaiHopDong == 1).Sum(h => h.GiaTri);
                decimal tongTienDatCocGiu = listHopDong.Where(h => h.TrangThai == 1).Sum(h => h.TienDatCoc ?? 0);

                // Thống kê Phản ánh & Hỗ trợ (theo kỳ lọc)
                var phanAnhQuery = _context.PhanAnhs
                    .Include(p => p.IdLoaiPhanAnhNavigation)
                    .Where(p => p.NgayTao.Year == targetNam && p.IdCanHo.HasValue && canHoIds.Contains(p.IdCanHo.Value))
                    .AsNoTracking();

                if (isFilterThang)
                {
                    phanAnhQuery = phanAnhQuery.Where(p => p.NgayTao.Month == targetThang);
                }

                var phanAnhList = await phanAnhQuery.ToListAsync();

                int tongPhanAnh = phanAnhList.Count;
                int phanAnhDaXuLy = phanAnhList.Count(p => p.TrangThai == 2 || p.TrangThai == 3);
                int phanAnhDangXuLy = phanAnhList.Count(p => p.TrangThai == 1);
                int phanAnhChoTiepNhan = phanAnhList.Count(p => p.TrangThai == 0);
                double tyLeXuLyPhanAnh = tongPhanAnh > 0 ? Math.Round((double)phanAnhDaXuLy / tongPhanAnh * 100, 1) : 100;

                var phanBoPhanAnh = phanAnhList
                    .GroupBy(p => p.IdLoaiPhanAnhNavigation != null ? p.IdLoaiPhanAnhNavigation.TenLoai : "Khác")
                    .Select(g => new
                    {
                        tenLoai = g.Key,
                        soLuong = g.Count(),
                        tyLe = tongPhanAnh > 0 ? Math.Round((double)g.Count() / tongPhanAnh * 100, 1) : 0
                    })
                    .OrderByDescending(x => x.soLuong)
                    .ToList();

                // Phương tiện gửi xe
                int tongXe = await _context.PhuongTiens.CountAsync(p => canHoIds.Contains(p.IdCanHo) && p.TrangThai == 1);

                // Danh sách năm động (kết hợp các năm thực tế trong CSDL + phạm vi tương lai)
                var hoaDonYears = await _context.HoaDons.Select(h => (int)h.Nam).Distinct().ToListAsync();
                var chiSoYears = await _context.ChiSoDienNuocs.Select(c => (int)c.Nam).Distinct().ToListAsync();
                var danhSachNam = hoaDonYears
                    .Union(chiSoYears)
                    .Union(Enumerable.Range(VnTime.Today.Year - 3, 9)) // Từ currentYear - 3 đến currentYear + 5 (2023 - 2031)
                    .Where(y => y >= 2020 && y <= 2050)
                    .Distinct()
                    .OrderByDescending(y => y)
                    .ToList();

                return Ok(new
                {
                    success = true,
                    data = new
                    {
                        nam = targetNam,
                        thang = targetThang,
                        danhSachNam,
                        taiChinh = new
                        {
                            tongPhaiThu,
                            tongDaThu,
                            tongConNo,
                            tyLeThuPhi,
                            soHoaDonDaThanhToan,
                            soHoaDonChuaThanhToan,
                            doanhThu12Thang,
                            coCauNguonThu,
                            topCanHoNoPhi
                        },
                        canHoCuDan = new
                        {
                            tongSoCanHo,
                            soCanHoCoNguoiO,
                            soCanHoDangO,
                            soCanHoChoThue,
                            soCanHoTrong,
                            soCanHoSuaChua,
                            tyLeLapDay,
                            tongSoCuDan,
                            soChuHo,
                            soNguoiThue,
                            soThanhVien,
                            soNam,
                            soNu,
                            soCuDanChuyenDenTrongKy,
                            soCuDanChuyenDiTrongKy,
                            bienDongCuDan
                        },
                        dienNuoc = new
                        {
                            tongDien,
                            tongNuoc,
                            dienNuoc12Thang,
                            topTieuThuNuoc
                        },
                        hopDongVanHanh = new
                        {
                            tongHopDong,
                            hopDongHieuLuc,
                            hopDongMuaBan,
                            hopDongThue,
                            hopDongSapHetHan,
                            hopDongDaHetHan,
                            hopDongDaThanhLy,
                            tongGiaTriMuaBan,
                            tongGiaTriThueThang,
                            tongTienDatCocGiu,
                            tongPhanAnh,
                            phanAnhDaXuLy,
                            phanAnhDangXuLy,
                            phanAnhChoTiepNhan,
                            tyLeXuLyPhanAnh,
                            phanBoPhanAnh,
                            tongXe
                        }
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy dữ liệu thống kê tổng quan");
                return StatusCode(500, new { success = false, message = "Lỗi hệ thống khi lấy dữ liệu thống kê" });
            }
        }
    }
}
