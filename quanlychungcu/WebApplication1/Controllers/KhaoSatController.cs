using WebApplication1.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.DTOs.KhaoSat;
using WebApplication1.Models;
using WebApplication1.Services;

namespace WebApplication1.Controllers
{
    [Route("api/khaosat")]
    [ApiController]
    [Authorize]
    public class KhaoSatController : ControllerBase
    {
        private readonly QuanLyChungCuContext _context;
        private readonly ILogger<KhaoSatController> _logger;

        public KhaoSatController(QuanLyChungCuContext context, ILogger<KhaoSatController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // ─── Helpers ───────────────────────────────────────────────────────────

        /// <summary>Lấy TaiKhoan từ JWT claim "TaiKhoanId".</summary>
        private Task<TaiKhoan?> LayTaiKhoanAsync() => User.LayTaiKhoanAsync(_context);

        // ═══════════════════════════════════════════════════════════════════════
        // ADMIN APIs
        // ═══════════════════════════════════════════════════════════════════════

        /// <summary>GET /api/khaosat — Danh sách tất cả khảo sát (Admin).</summary>
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DanhSach(
            [FromQuery] byte? trangThai,
            [FromQuery] int trang = 1,
            [FromQuery] int soLuong = 20)
        {
            try
            {
                var tk = await LayTaiKhoanAsync();
                if (tk == null)
                    return Unauthorized(new { success = false, message = "Không xác thực được tài khoản." });

                var query = _context.KhaoSats
                    .Where(k => k.IdToaNha == tk.IdToaNha)
                    .AsQueryable();

                if (trangThai.HasValue)
                    query = query.Where(k => k.TrangThai == trangThai.Value);

                var tongSo = await query.CountAsync();

                var ds = await query
                    .OrderByDescending(k => k.NgayTao)
                    .Skip((trang - 1) * soLuong)
                    .Take(soLuong)
                    .Select(k => new KhaoSatSummaryDTO
                    {
                        Id = k.Id,
                        TieuDe = k.TieuDe,
                        MoTa = k.MoTa,
                        NgayBatDau = k.NgayBatDau,
                        NgayKetThuc = k.NgayKetThuc,
                        TrangThai = k.TrangThai,
                        SoCauHoi = k.CauHoiKhaoSats.Count,
                        SoLuotThamGia = k.LuotTraLoiKhaoSats.Count,
                        NgayTao = k.NgayTao,
                        DaLamKhaoSat = k.LuotTraLoiKhaoSats.Any(l => l.IdNguoiDung == tk.IdNguoiDung)
                    })
                    .ToListAsync();

                return Ok(new
                {
                    success = true,
                    message = "Lấy danh sách khảo sát thành công.",
                    data = new { tongSo, trang, soLuong, danhSach = ds }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách khảo sát.");
                return StatusCode(500, new { success = false, message = "Lỗi server." });
            }
        }

        /// <summary>GET /api/khaosat/{id} — Chi tiết khảo sát kèm câu hỏi (Admin).</summary>
        [HttpGet("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ChiTiet(int id)
        {
            try
            {
                var tk = await LayTaiKhoanAsync();
                if (tk == null)
                    return Unauthorized(new { success = false, message = "Không xác thực được tài khoản." });

                var ks = await _context.KhaoSats
                    .Include(k => k.CauHoiKhaoSats)
                        .ThenInclude(c => c.LuaChonCauHois)
                    .FirstOrDefaultAsync(k => k.Id == id && k.IdToaNha == tk.IdToaNha);

                if (ks == null)
                    return NotFound(new { success = false, message = "Không tìm thấy khảo sát." });

                var dto = MapChiTiet(ks, daLam: false);

                return Ok(new { success = true, message = "OK", data = dto });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy chi tiết khảo sát {Id}.", id);
                return StatusCode(500, new { success = false, message = "Lỗi server." });
            }
        }

        /// <summary>POST /api/khaosat — Tạo khảo sát mới kèm câu hỏi và lựa chọn (Admin).</summary>
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> TaoMoi([FromBody] TaoKhaoSatRequest req)
        {
            if (!ModelState.IsValid)
                return BadRequest(new { success = false, message = "Dữ liệu không hợp lệ.", errors = ModelState });

            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var tk = await LayTaiKhoanAsync();
                if (tk == null)
                    return Unauthorized(new { success = false, message = "Không xác thực được tài khoản." });

                if (tk.IdToaNha == null)
                    return BadRequest(new { success = false, message = "Tài khoản chưa liên kết tòa nhà." });

                var ks = new KhaoSat
                {
                    IdToaNha = tk.IdToaNha.Value,
                    TieuDe = req.TieuDe.Trim(),
                    MoTa = req.MoTa?.Trim(),
                    NgayBatDau = req.NgayBatDau,
                    NgayKetThuc = req.NgayKetThuc,
                    KhaoSatAnDanh = req.KhaoSatAnDanh,
                    ChoPhepGuiNhieuLan = req.ChoPhepGuiNhieuLan,
                    TrangThai = 0, // NhapNhay
                    NguoiTao = tk.IdNguoiDung,
                    NgayTao = VnTime.Now
                };
                _context.KhaoSats.Add(ks);
                await _context.SaveChangesAsync();

                foreach (var ch in req.CauHois)
                {
                    var cauHoi = new CauHoiKhaoSat
                    {
                        IdKhaoSat = ks.Id,
                        NoiDungCauHoi = ch.NoiDungCauHoi.Trim(),
                        LoaiCauHoi = ch.LoaiCauHoi,
                        BatBuocTraLoi = ch.BatBuocTraLoi,
                        ThuTuHienThi = ch.ThuTuHienThi
                    };
                    _context.CauHoiKhaoSats.Add(cauHoi);
                    await _context.SaveChangesAsync();

                    if (ch.LuaChons != null && ch.LuaChons.Count > 0)
                    {
                        foreach (var lc in ch.LuaChons)
                        {
                            _context.LuaChonCauHois.Add(new LuaChonCauHoi
                            {
                                IdCauHoi = cauHoi.Id,
                                NoiDungLuaChon = lc.NoiDungLuaChon.Trim(),
                                ThuTuHienThi = lc.ThuTuHienThi
                            });
                        }
                        await _context.SaveChangesAsync();
                    }
                }

                await transaction.CommitAsync();

                _logger.LogInformation("Tạo khảo sát mới Id={Id} bởi TaiKhoanId={TkId}.", ks.Id, tk.Id);

                return Ok(new { success = true, message = "Tạo khảo sát thành công.", data = new { id = ks.Id } });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Lỗi khi tạo khảo sát.");
                return StatusCode(500, new { success = false, message = "Lỗi server." });
            }
        }

        /// <summary>PUT /api/khaosat/{id} — Cập nhật khảo sát (chỉ khi TrangThai=0).</summary>
        [HttpPut("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CapNhat(int id, [FromBody] TaoKhaoSatRequest req)
        {
            if (!ModelState.IsValid)
                return BadRequest(new { success = false, message = "Dữ liệu không hợp lệ." });

            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var tk = await LayTaiKhoanAsync();
                if (tk == null)
                    return Unauthorized(new { success = false, message = "Không xác thực được tài khoản." });

                var ks = await _context.KhaoSats
                    .Include(k => k.CauHoiKhaoSats)
                        .ThenInclude(c => c.LuaChonCauHois)
                    .FirstOrDefaultAsync(k => k.Id == id && k.IdToaNha == tk.IdToaNha);

                if (ks == null)
                    return NotFound(new { success = false, message = "Không tìm thấy khảo sát." });

                if (ks.TrangThai != 0)
                    return BadRequest(new { success = false, message = "Chỉ có thể chỉnh sửa khảo sát đang ở trạng thái Nháp." });

                ks.TieuDe = req.TieuDe.Trim();
                ks.MoTa = req.MoTa?.Trim();
                ks.NgayBatDau = req.NgayBatDau;
                ks.NgayKetThuc = req.NgayKetThuc;
                ks.KhaoSatAnDanh = req.KhaoSatAnDanh;
                ks.ChoPhepGuiNhieuLan = req.ChoPhepGuiNhieuLan;

                // Xóa câu hỏi + lựa chọn cũ
                foreach (var ch in ks.CauHoiKhaoSats)
                    _context.LuaChonCauHois.RemoveRange(ch.LuaChonCauHois);
                _context.CauHoiKhaoSats.RemoveRange(ks.CauHoiKhaoSats);
                await _context.SaveChangesAsync();

                // Thêm câu hỏi + lựa chọn mới
                foreach (var ch in req.CauHois)
                {
                    var cauHoi = new CauHoiKhaoSat
                    {
                        IdKhaoSat = ks.Id,
                        NoiDungCauHoi = ch.NoiDungCauHoi.Trim(),
                        LoaiCauHoi = ch.LoaiCauHoi,
                        BatBuocTraLoi = ch.BatBuocTraLoi,
                        ThuTuHienThi = ch.ThuTuHienThi
                    };
                    _context.CauHoiKhaoSats.Add(cauHoi);
                    await _context.SaveChangesAsync();

                    if (ch.LuaChons != null && ch.LuaChons.Count > 0)
                    {
                        foreach (var lc in ch.LuaChons)
                        {
                            _context.LuaChonCauHois.Add(new LuaChonCauHoi
                            {
                                IdCauHoi = cauHoi.Id,
                                NoiDungLuaChon = lc.NoiDungLuaChon.Trim(),
                                ThuTuHienThi = lc.ThuTuHienThi
                            });
                        }
                        await _context.SaveChangesAsync();
                    }
                }

                await transaction.CommitAsync();
                _logger.LogInformation("Cập nhật khảo sát Id={Id}.", id);

                return Ok(new { success = true, message = "Cập nhật khảo sát thành công." });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Lỗi khi cập nhật khảo sát {Id}.", id);
                return StatusCode(500, new { success = false, message = "Lỗi server." });
            }
        }

        /// <summary>PUT /api/khaosat/{id}/trang-thai — Đổi trạng thái khảo sát (Admin).</summary>
        [HttpPut("{id:int}/trang-thai")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DoiTrangThai(int id, [FromBody] DoiTrangThaiRequest req)
        {
            try
            {
                var tk = await LayTaiKhoanAsync();
                if (tk == null)
                    return Unauthorized(new { success = false, message = "Không xác thực được tài khoản." });

                var ks = await _context.KhaoSats
                    .FirstOrDefaultAsync(k => k.Id == id && k.IdToaNha == tk.IdToaNha);

                if (ks == null)
                    return NotFound(new { success = false, message = "Không tìm thấy khảo sát." });

                if (req.TrangThai > 2)
                    return BadRequest(new { success = false, message = "Trạng thái không hợp lệ (0=Nháp, 1=Đang mở, 2=Đã đóng)." });

                ks.TrangThai = req.TrangThai;
                await _context.SaveChangesAsync();

                _logger.LogInformation("Đổi trạng thái khảo sát Id={Id} → {TrangThai}.", id, req.TrangThai);

                return Ok(new { success = true, message = "Cập nhật trạng thái thành công." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi đổi trạng thái khảo sát {Id}.", id);
                return StatusCode(500, new { success = false, message = "Lỗi server." });
            }
        }

        /// <summary>DELETE /api/khaosat/{id} — Xóa khảo sát (chỉ khi TrangThai=0 / Nháp).</summary>
        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Xoa(int id)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var tk = await LayTaiKhoanAsync();
                if (tk == null)
                    return Unauthorized(new { success = false, message = "Không xác thực được tài khoản." });

                var ks = await _context.KhaoSats
                    .Include(k => k.CauHoiKhaoSats)
                        .ThenInclude(c => c.LuaChonCauHois)
                    .Include(k => k.LuotTraLoiKhaoSats)
                        .ThenInclude(l => l.ChiTietCauTraLois)
                    .FirstOrDefaultAsync(k => k.Id == id && k.IdToaNha == tk.IdToaNha);

                if (ks == null)
                    return NotFound(new { success = false, message = "Không tìm thấy khảo sát." });

                if (ks.TrangThai != 0)
                    return BadRequest(new { success = false, message = "Chỉ được xóa khảo sát đang ở trạng thái Nháp." });

                // Xóa chi tiết câu trả lời → lượt trả lời → lựa chọn → câu hỏi → khảo sát
                foreach (var luot in ks.LuotTraLoiKhaoSats)
                    _context.ChiTietCauTraLois.RemoveRange(luot.ChiTietCauTraLois);
                _context.LuotTraLoiKhaoSats.RemoveRange(ks.LuotTraLoiKhaoSats);

                foreach (var ch in ks.CauHoiKhaoSats)
                    _context.LuaChonCauHois.RemoveRange(ch.LuaChonCauHois);
                _context.CauHoiKhaoSats.RemoveRange(ks.CauHoiKhaoSats);

                _context.KhaoSats.Remove(ks);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                _logger.LogInformation("Xóa khảo sát Id={Id}.", id);
                return Ok(new { success = true, message = "Xóa khảo sát thành công." });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Lỗi khi xóa khảo sát {Id}.", id);
                return StatusCode(500, new { success = false, message = "Lỗi server." });
            }
        }

        /// <summary>GET /api/khaosat/{id}/ket-qua — Thống kê kết quả (Admin).</summary>
        [HttpGet("{id:int}/ket-qua")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> KetQua(int id)
        {
            try
            {
                var tk = await LayTaiKhoanAsync();
                if (tk == null)
                    return Unauthorized(new { success = false, message = "Không xác thực được tài khoản." });

                var ks = await _context.KhaoSats
                    .Include(k => k.CauHoiKhaoSats)
                        .ThenInclude(c => c.LuaChonCauHois)
                    .Include(k => k.LuotTraLoiKhaoSats)
                        .ThenInclude(l => l.ChiTietCauTraLois)
                    .FirstOrDefaultAsync(k => k.Id == id && k.IdToaNha == tk.IdToaNha);

                if (ks == null)
                    return NotFound(new { success = false, message = "Không tìm thấy khảo sát." });

                var tongLuot = ks.LuotTraLoiKhaoSats.Count;
                // Flatten tất cả chi tiết câu trả lời
                var tatCaChiTiet = ks.LuotTraLoiKhaoSats
                    .SelectMany(l => l.ChiTietCauTraLois)
                    .ToList();

                var ketQuaCauHois = ks.CauHoiKhaoSats
                    .OrderBy(c => c.ThuTuHienThi)
                    .Select(ch =>
                    {
                        var chiTietCuaCauHoi = tatCaChiTiet.Where(ct => ct.IdCauHoi == ch.Id).ToList();
                        var tongTraLoi = chiTietCuaCauHoi.Count;

                        KetQuaCauHoiDTO dto = new()
                        {
                            IdCauHoi = ch.Id,
                            NoiDungCauHoi = ch.NoiDungCauHoi,
                            LoaiCauHoi = ch.LoaiCauHoi,
                            TongSoTraLoi = tongTraLoi
                        };

                        if (ch.LoaiCauHoi == 1) // TuLuan
                        {
                            dto.DsTraLoiTuLuan = chiTietCuaCauHoi
                                .Where(ct => !string.IsNullOrWhiteSpace(ct.NoiDungTraLoi))
                                .Select(ct => ct.NoiDungTraLoi!)
                                .ToList();
                        }
                        else if (ch.LoaiCauHoi == 4) // ThangDiem
                        {
                            var giaTriHopLe = chiTietCuaCauHoi
                                .Where(ct => ct.GiaTriThangDiem.HasValue)
                                .Select(ct => (double)ct.GiaTriThangDiem!.Value)
                                .ToList();
                            dto.DiemTrungBinh = giaTriHopLe.Count > 0
                                ? Math.Round(giaTriHopLe.Average(), 2)
                                : null;
                        }
                        else // MotLuaChon (2) hoặc NhieuLuaChon (3)
                        {
                            dto.KetQuaLuaChons = ch.LuaChonCauHois
                                .OrderBy(lc => lc.ThuTuHienThi)
                                .Select(lc =>
                                {
                                    var soChon = chiTietCuaCauHoi.Count(ct => ct.IdLuaChon == lc.Id);
                                    return new KetQuaLuaChonDTO
                                    {
                                        IdLuaChon = lc.Id,
                                        NoiDungLuaChon = lc.NoiDungLuaChon,
                                        SoLuotChon = soChon,
                                        TiLePhanTram = tongTraLoi > 0
                                            ? Math.Round((double)soChon / tongTraLoi * 100, 2)
                                            : 0
                                    };
                                }).ToList();
                        }

                        return dto;
                    }).ToList();

                var ketQua = new KetQuaKhaoSatDTO
                {
                    IdKhaoSat = ks.Id,
                    TieuDe = ks.TieuDe,
                    TongSoLuot = tongLuot,
                    KetQuaCauHois = ketQuaCauHois
                };

                return Ok(new { success = true, message = "OK", data = ketQua });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy kết quả khảo sát {Id}.", id);
                return StatusCode(500, new { success = false, message = "Lỗi server." });
            }
        }

        // ═══════════════════════════════════════════════════════════════════════
        // CƯ DÂN APIs
        // ═══════════════════════════════════════════════════════════════════════

        /// <summary>GET /api/khaosat/danh-sach-cudan — Khảo sát đang mở dành cho cư dân.</summary>
        [HttpGet("danh-sach-cudan")]
        public async Task<IActionResult> DanhSachCuDan()
        {
            try
            {
                var tk = await LayTaiKhoanAsync();
                if (tk == null)
                    return Unauthorized(new { success = false, message = "Không xác thực được tài khoản." });

                var now = VnTime.Now;

                // Lấy tòa nhà của cư dân từ tài khoản (nếu có) hoặc mặc định lấy tất cả (vì hệ thống chỉ có 1 tòa nhà)
                var ds = await _context.KhaoSats
                    .Where(k => (tk.IdToaNha == null || k.IdToaNha == tk.IdToaNha)
                             && k.TrangThai == 1 // DangMo
                             && (k.NgayBatDau == null || k.NgayBatDau <= now)
                             && (k.NgayKetThuc == null || k.NgayKetThuc >= now))
                    .OrderByDescending(k => k.NgayTao)
                    .Select(k => new KhaoSatSummaryDTO
                    {
                        Id = k.Id,
                        TieuDe = k.TieuDe,
                        MoTa = k.MoTa,
                        NgayBatDau = k.NgayBatDau,
                        NgayKetThuc = k.NgayKetThuc,
                        TrangThai = k.TrangThai,
                        SoCauHoi = k.CauHoiKhaoSats.Count,
                        SoLuotThamGia = k.LuotTraLoiKhaoSats.Count,
                        NgayTao = k.NgayTao,
                        DaLamKhaoSat = k.LuotTraLoiKhaoSats.Any(l => l.IdNguoiDung == tk.IdNguoiDung)
                    })
                    .ToListAsync();

                return Ok(new { success = true, message = "OK", data = ds });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách khảo sát cho cư dân.");
                return StatusCode(500, new { success = false, message = "Lỗi server." });
            }
        }

        /// <summary>GET /api/khaosat/{id}/chi-tiet-cudan — Chi tiết khảo sát cho cư dân.</summary>
        [HttpGet("{id:int}/chi-tiet-cudan")]
        public async Task<IActionResult> ChiTietCuDan(int id)
        {
            try
            {
                var tk = await LayTaiKhoanAsync();
                if (tk == null)
                    return Unauthorized(new { success = false, message = "Không xác thực được tài khoản." });

                var now = VnTime.Now;

                var ks = await _context.KhaoSats
                    .Include(k => k.CauHoiKhaoSats)
                        .ThenInclude(c => c.LuaChonCauHois)
                    .FirstOrDefaultAsync(k => k.Id == id
                                           && (tk.IdToaNha == null || k.IdToaNha == tk.IdToaNha)
                                           && k.TrangThai == 1
                                           && (k.NgayBatDau == null || k.NgayBatDau <= now)
                                           && (k.NgayKetThuc == null || k.NgayKetThuc >= now));

                if (ks == null)
                    return NotFound(new { success = false, message = "Không tìm thấy khảo sát hoặc khảo sát chưa mở." });

                // Kiểm tra cư dân đã làm chưa
                var daLam = await _context.LuotTraLoiKhaoSats
                    .AnyAsync(l => l.IdKhaoSat == id && l.IdNguoiDung == tk.IdNguoiDung);

                var dto = MapChiTiet(ks, daLam: daLam);

                return Ok(new { success = true, message = "OK", data = dto });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy chi tiết khảo sát {Id} cho cư dân.", id);
                return StatusCode(500, new { success = false, message = "Lỗi server." });
            }
        }

        /// <summary>POST /api/khaosat/nop-bai — Cư dân nộp bài khảo sát.</summary>
        [HttpPost("nop-bai")]
        public async Task<IActionResult> NopBai([FromBody] NopKhaoSatRequest req)
        {
            if (!ModelState.IsValid)
                return BadRequest(new { success = false, message = "Dữ liệu không hợp lệ." });

            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var tk = await LayTaiKhoanAsync();
                if (tk == null)
                    return Unauthorized(new { success = false, message = "Không xác thực được tài khoản." });

                var now = VnTime.Now;

                // Kiểm tra khảo sát tồn tại và đang mở
                var ks = await _context.KhaoSats
                    .Include(k => k.CauHoiKhaoSats)
                    .FirstOrDefaultAsync(k => k.Id == req.IdKhaoSat
                                           && (tk.IdToaNha == null || k.IdToaNha == tk.IdToaNha)
                                           && k.TrangThai == 1
                                           && (k.NgayBatDau == null || k.NgayBatDau <= now)
                                           && (k.NgayKetThuc == null || k.NgayKetThuc >= now));

                if (ks == null)
                    return NotFound(new { success = false, message = "Khảo sát không tồn tại hoặc không còn mở." });

                // Kiểm tra đã làm chưa (nếu không cho phép gửi nhiều lần)
                if (!ks.ChoPhepGuiNhieuLan)
                {
                    var daLam = await _context.LuotTraLoiKhaoSats
                        .AnyAsync(l => l.IdKhaoSat == req.IdKhaoSat && l.IdNguoiDung == tk.IdNguoiDung);
                    if (daLam)
                        return BadRequest(new { success = false, message = "Bạn đã tham gia khảo sát này rồi." });
                }

                // Tìm IdCanHo của cư dân — chỉ lấy căn hộ ĐANG HOẠT ĐỘNG
                var canHoCuDan = await _context.CanHoCuDans
                    .Where(cc => cc.IdNguoiDung == tk.IdNguoiDung && cc.TrangThaiHoatDong)
                    .FirstOrDefaultAsync();

                // Kiểm tra câu hỏi bắt buộc — phải có câu trả lời cho tất cả câu hỏi BatBuocTraLoi = true
                var idsDaTraLoi = req.DsTraLoi
                    .Where(tl => !string.IsNullOrWhiteSpace(tl.NoiDungTraLoi)
                                 || tl.IdLuaChon.HasValue
                                 || (tl.DsIdLuaChon != null && tl.DsIdLuaChon.Count > 0)
                                 || tl.GiaTriThangDiem.HasValue)
                    .Select(tl => tl.IdCauHoi)
                    .ToHashSet();

                var cauHoiBatBuocThieu = ks.CauHoiKhaoSats
                    .Where(c => c.BatBuocTraLoi && !idsDaTraLoi.Contains(c.Id))
                    .Select(c => c.NoiDungCauHoi)
                    .ToList();

                if (cauHoiBatBuocThieu.Count > 0)
                    return BadRequest(new { success = false, message = $"Vui lòng trả lời câu hỏi bắt buộc: {string.Join(", ", cauHoiBatBuocThieu.Take(3))}." });

                // Kiểm tra thang điểm hợp lệ (1–5)
                var thangDiemKhongHopLe = req.DsTraLoi
                    .Where(tl => tl.GiaTriThangDiem.HasValue && (tl.GiaTriThangDiem < 1 || tl.GiaTriThangDiem > 5))
                    .ToList();
                if (thangDiemKhongHopLe.Count > 0)
                    return BadRequest(new { success = false, message = "Giá trị thang điểm phải từ 1 đến 5." });

                // Tạo lượt trả lời
                var luot = new LuotTraLoiKhaoSat
                {
                    IdKhaoSat = req.IdKhaoSat,
                    IdNguoiDung = ks.KhaoSatAnDanh ? null : tk.IdNguoiDung,
                    IdCanHo = canHoCuDan?.IdCanHo,
                    NgayGui = now
                };
                _context.LuotTraLoiKhaoSats.Add(luot);
                await _context.SaveChangesAsync();

                // Tạo chi tiết câu trả lời
                var idsCauHoiHopLe = ks.CauHoiKhaoSats.Select(c => c.Id).ToHashSet();

                foreach (var tl in req.DsTraLoi)
                {
                    if (!idsCauHoiHopLe.Contains(tl.IdCauHoi)) continue;

                    var cauHoi = ks.CauHoiKhaoSats.First(c => c.Id == tl.IdCauHoi);

                    switch (cauHoi.LoaiCauHoi)
                    {
                        case 1: // TuLuan
                            _context.ChiTietCauTraLois.Add(new ChiTietCauTraLoi
                            {
                                IdLuotTraLoi = luot.Id,
                                IdCauHoi = tl.IdCauHoi,
                                NoiDungTraLoi = tl.NoiDungTraLoi
                            });
                            break;

                        case 2: // MotLuaChon
                            if (tl.IdLuaChon.HasValue)
                                _context.ChiTietCauTraLois.Add(new ChiTietCauTraLoi
                                {
                                    IdLuotTraLoi = luot.Id,
                                    IdCauHoi = tl.IdCauHoi,
                                    IdLuaChon = tl.IdLuaChon
                                });
                            break;

                        case 3: // NhieuLuaChon — mỗi lựa chọn 1 bản ghi
                            if (tl.DsIdLuaChon != null)
                            {
                                foreach (var lcId in tl.DsIdLuaChon)
                                {
                                    _context.ChiTietCauTraLois.Add(new ChiTietCauTraLoi
                                    {
                                        IdLuotTraLoi = luot.Id,
                                        IdCauHoi = tl.IdCauHoi,
                                        IdLuaChon = lcId
                                    });
                                }
                            }
                            break;

                        case 4: // ThangDiem — đã validate 1-5 ở trên, lưu trực tiếp
                            _context.ChiTietCauTraLois.Add(new ChiTietCauTraLoi
                            {
                                IdLuotTraLoi = luot.Id,
                                IdCauHoi = tl.IdCauHoi,
                                GiaTriThangDiem = tl.GiaTriThangDiem.HasValue
                                    ? (byte)Math.Clamp((int)tl.GiaTriThangDiem.Value, 1, 5)
                                    : null
                            });
                            break;
                    }
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                _logger.LogInformation("Cư dân IdNguoiDung={ND} nộp bài khảo sát Id={Id}.", tk.IdNguoiDung, req.IdKhaoSat);

                return Ok(new { success = true, message = "Nộp bài khảo sát thành công." });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Lỗi khi nộp bài khảo sát.");
                return StatusCode(500, new { success = false, message = "Lỗi server." });
            }
        }

        // ─── Private helpers ───────────────────────────────────────────────────

        private static KhaoSatChiTietDTO MapChiTiet(KhaoSat ks, bool daLam)
        {
            return new KhaoSatChiTietDTO
            {
                Id = ks.Id,
                TieuDe = ks.TieuDe,
                MoTa = ks.MoTa,
                NgayBatDau = ks.NgayBatDau,
                NgayKetThuc = ks.NgayKetThuc,
                KhaoSatAnDanh = ks.KhaoSatAnDanh,
                TrangThai = ks.TrangThai,
                DaLamKhaoSat = daLam,
                CauHois = ks.CauHoiKhaoSats
                    .OrderBy(c => c.ThuTuHienThi)
                    .Select(c => new CauHoiDTO
                    {
                        Id = c.Id,
                        NoiDungCauHoi = c.NoiDungCauHoi,
                        LoaiCauHoi = c.LoaiCauHoi,
                        BatBuocTraLoi = c.BatBuocTraLoi,
                        ThuTuHienThi = c.ThuTuHienThi,
                        LuaChons = c.LuaChonCauHois.Count > 0
                            ? c.LuaChonCauHois
                                .OrderBy(lc => lc.ThuTuHienThi)
                                .Select(lc => new LuaChonDTO
                                {
                                    Id = lc.Id,
                                    NoiDungLuaChon = lc.NoiDungLuaChon,
                                    ThuTuHienThi = lc.ThuTuHienThi
                                }).ToList()
                            : null
                    }).ToList()
            };
        }
    }
}
