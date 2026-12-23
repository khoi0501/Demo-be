using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.DTOs.ChiSoDienNuoc;
using WebApplication1.Extensions;
using WebApplication1.Models;
using WebApplication1.Services;

namespace WebApplication1.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Admin")]
    public class ChiSoDienNuocController : ControllerBase
    {
        private readonly QuanLyChungCuContext _context;
        private readonly ILogger<ChiSoDienNuocController> _logger;

        public ChiSoDienNuocController(QuanLyChungCuContext context, ILogger<ChiSoDienNuocController> logger)
        {
            _context = context;
            _logger = logger;
        }

        private static ChiSoDienNuocDTO MapToDTO(ChiSoDienNuoc entity, string maCanHo, string tenPhi, string? donViTinh, string? nguoiGhiNhan, decimal donGia)
        {
            return new ChiSoDienNuocDTO
            {
                Id = entity.Id,
                IdCanHo = entity.IdCanHo,
                MaCanHo = maCanHo,
                IdLoaiPhi = entity.IdLoaiPhi,
                TenPhi = tenPhi,
                DonViTinh = donViTinh,
                Thang = entity.Thang,
                Nam = entity.Nam,
                ChiSoCu = entity.ChiSoCu,
                ChiSoMoi = entity.ChiSoMoi,
                SoLuongTieuThu = entity.SoLuongTieuThu ?? 0m,
                NgayGhiNhan = entity.NgayGhiNhan,
                NguoiGhiNhan = nguoiGhiNhan,
                ThanhTien = (entity.SoLuongTieuThu ?? 0m) * donGia
            };
        }

        // GET /api/chisodiennuoc?thang=&nam=&idLoaiPhi=
        [HttpGet]
        public async Task<IActionResult> GetDanhSach([FromQuery] int? thang, [FromQuery] int? nam, [FromQuery] int? idLoaiPhi)
        {
            try
            {
                var query = _context.ChiSoDienNuocs
                    .Include(x => x.IdCanHoNavigation)
                    .Include(x => x.IdLoaiPhiNavigation)
                    .Include(x => x.NguoiGhiNhanNavigation)
                    .AsQueryable();

                if (thang.HasValue)
                    query = query.Where(x => x.Thang == thang.Value);
                if (nam.HasValue)
                    query = query.Where(x => x.Nam == nam.Value);
                if (idLoaiPhi.HasValue)
                    query = query.Where(x => x.IdLoaiPhi == idLoaiPhi.Value);

                var list = await query.OrderBy(x => x.Nam).ThenBy(x => x.Thang).ThenBy(x => x.IdCanHoNavigation.MaCanHo).ToListAsync();

                var result = list.Select(x => MapToDTO(
                    x,
                    x.IdCanHoNavigation?.MaCanHo ?? "",
                    x.IdLoaiPhiNavigation?.TenPhi ?? "",
                    x.IdLoaiPhiNavigation?.DonViTinh,
                    x.NguoiGhiNhanNavigation?.HoVaTen,
                    x.IdLoaiPhiNavigation?.DonGia ?? 0
                ));

                return Ok(new { success = true, data = result });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách chỉ số điện nước");
                return StatusCode(500, new { success = false, message = "Lỗi server khi lấy danh sách" });
            }
        }

        // GET /api/chisodiennuoc/{id}
        [HttpGet("{id}")]
        public async Task<IActionResult> GetChiTiet(int id)
        {
            try
            {
                var entity = await _context.ChiSoDienNuocs
                    .Include(x => x.IdCanHoNavigation)
                    .Include(x => x.IdLoaiPhiNavigation)
                    .Include(x => x.NguoiGhiNhanNavigation)
                    .FirstOrDefaultAsync(x => x.Id == id);

                if (entity == null)
                    return NotFound(new { success = false, message = "Không tìm thấy bản ghi" });

                var dto = MapToDTO(
                    entity,
                    entity.IdCanHoNavigation?.MaCanHo ?? "",
                    entity.IdLoaiPhiNavigation?.TenPhi ?? "",
                    entity.IdLoaiPhiNavigation?.DonViTinh,
                    entity.NguoiGhiNhanNavigation?.HoVaTen,
                    entity.IdLoaiPhiNavigation?.DonGia ?? 0
                );

                return Ok(new { success = true, data = dto });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy chi tiết chỉ số id={Id}", id);
                return StatusCode(500, new { success = false, message = "Lỗi server" });
            }
        }

        // POST /api/chisodiennuoc
        [HttpPost]
        public async Task<IActionResult> TaoMoi([FromBody] ChiSoCreateDTO dto)
        {
            try
            {
                // Validate
                if (dto.ChiSoMoi < dto.ChiSoCu)
                    return BadRequest(new { success = false, message = "Chỉ số mới phải lớn hơn hoặc bằng chỉ số cũ" });

                if (dto.Thang < 1 || dto.Thang > 12)
                    return BadRequest(new { success = false, message = "Tháng không hợp lệ (1-12)" });

                // Check loại phí tồn tại
                var loaiPhi = await _context.LoaiPhis.FirstOrDefaultAsync(x => x.Id == dto.IdLoaiPhi);
                if (loaiPhi == null)
                    return BadRequest(new { success = false, message = "Loại phí không tồn tại" });

                // Check căn hộ tồn tại
                var canHo = await _context.CanHos.FirstOrDefaultAsync(x => x.Id == dto.IdCanHo);
                if (canHo == null)
                    return BadRequest(new { success = false, message = "Căn hộ không tồn tại" });

                // Check trùng
                var trung = await _context.ChiSoDienNuocs.AnyAsync(x =>
                    x.IdCanHo == dto.IdCanHo &&
                    x.IdLoaiPhi == dto.IdLoaiPhi &&
                    x.Thang == dto.Thang &&
                    x.Nam == dto.Nam);
                if (trung)
                    return BadRequest(new { success = false, message = $"Căn hộ {canHo.MaCanHo} đã có chỉ số {loaiPhi.TenPhi} tháng {dto.Thang}/{dto.Nam}" });

                var nguoiDungId = await User.LayIdNguoiDungAsync(_context);
                var soLuong = dto.ChiSoMoi - dto.ChiSoCu;

                var entity = new ChiSoDienNuoc
                {
                    IdCanHo = dto.IdCanHo,
                    IdLoaiPhi = dto.IdLoaiPhi,
                    Thang = (byte)dto.Thang,
                    Nam = (short)dto.Nam,
                    ChiSoCu = dto.ChiSoCu,
                    ChiSoMoi = dto.ChiSoMoi,
                    SoLuongTieuThu = soLuong,
                    NguoiGhiNhan = nguoiDungId,
                    NgayGhiNhan = VnTime.Now
                };

                _context.ChiSoDienNuocs.Add(entity);

                // Audit log
                _context.NhatKyHeThongs.Add(new NhatKyHeThong
                {
                    HanhDong = "CREATE",
                    TenDoiTuong = "ChiSoDienNuoc", IdDoiTuong = 0,
                    MoTa = $"Nhập chỉ số {loaiPhi.TenPhi} tháng {dto.Thang}/{dto.Nam} căn hộ {canHo.MaCanHo}",
                    IdNguoiDung = nguoiDungId ?? 0,
                    NgayTao = VnTime.Now
                });

                await _context.SaveChangesAsync();

                // Reload for response
                var saved = await _context.ChiSoDienNuocs
                    .Include(x => x.IdCanHoNavigation)
                    .Include(x => x.IdLoaiPhiNavigation)
                    .Include(x => x.NguoiGhiNhanNavigation)
                    .FirstOrDefaultAsync(x => x.Id == entity.Id);

                var result = MapToDTO(
                    saved!,
                    saved!.IdCanHoNavigation?.MaCanHo ?? "",
                    saved.IdLoaiPhiNavigation?.TenPhi ?? "",
                    saved.IdLoaiPhiNavigation?.DonViTinh,
                    saved.NguoiGhiNhanNavigation?.HoVaTen,
                    saved.IdLoaiPhiNavigation?.DonGia ?? 0
                );

                return Ok(new { success = true, data = result, message = "Nhập chỉ số thành công" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tạo chỉ số điện nước");
                return StatusCode(500, new { success = false, message = "Lỗi server khi lưu dữ liệu" });
            }
        }

        // POST /api/chisodiennuoc/bulk
        [HttpPost("bulk")]
        public async Task<IActionResult> BulkCreate([FromBody] ChiSoBulkCreateDTO dto)
        {
            try
            {
                if (dto.Thang < 1 || dto.Thang > 12)
                    return BadRequest(new { success = false, message = "Tháng không hợp lệ (1-12)" });

                if (dto.DanhSach == null || !dto.DanhSach.Any())
                    return BadRequest(new { success = false, message = "Danh sách chỉ số trống" });

                var loaiPhi = await _context.LoaiPhis.FirstOrDefaultAsync(x => x.Id == dto.IdLoaiPhi);
                if (loaiPhi == null)
                    return BadRequest(new { success = false, message = "Loại phí không tồn tại" });

                var nguoiDungId = await User.LayIdNguoiDungAsync(_context);
                var errors = new List<string>();
                var saved = new List<ChiSoDienNuoc>();

                foreach (var item in dto.DanhSach)
                {
                    if (item.ChiSoMoi < item.ChiSoCu)
                    {
                        errors.Add($"Căn hộ id={item.IdCanHo}: Chỉ số mới phải >= chỉ số cũ");
                        continue;
                    }

                    var canHo = await _context.CanHos.FirstOrDefaultAsync(x => x.Id == item.IdCanHo);
                    if (canHo == null)
                    {
                        errors.Add($"Căn hộ id={item.IdCanHo} không tồn tại");
                        continue;
                    }

                    var trung = await _context.ChiSoDienNuocs.AnyAsync(x =>
                        x.IdCanHo == item.IdCanHo &&
                        x.IdLoaiPhi == dto.IdLoaiPhi &&
                        x.Thang == dto.Thang &&
                        x.Nam == dto.Nam);

                    if (trung)
                    {
                        errors.Add($"Căn hộ {canHo.MaCanHo} đã có chỉ số tháng {dto.Thang}/{dto.Nam}");
                        continue;
                    }

                    var entity = new ChiSoDienNuoc
                    {
                        IdCanHo = item.IdCanHo,
                        IdLoaiPhi = dto.IdLoaiPhi,
                        Thang = (byte)dto.Thang,
                        Nam = (short)dto.Nam,
                        ChiSoCu = item.ChiSoCu,
                        ChiSoMoi = item.ChiSoMoi,
                        SoLuongTieuThu = item.ChiSoMoi - item.ChiSoCu,
                        NguoiGhiNhan = nguoiDungId,
                        NgayGhiNhan = VnTime.Now
                    };

                    _context.ChiSoDienNuocs.Add(entity);
                    saved.Add(entity);
                }

                if (saved.Any())
                {
                    _context.NhatKyHeThongs.Add(new NhatKyHeThong
                    {
                        HanhDong = "Thêm hàng loạt",
                        TenDoiTuong = "ChiSoDienNuoc", IdDoiTuong = 0,
                        MoTa = $"Nhập hàng loạt {saved.Count} chỉ số {loaiPhi.TenPhi} tháng {dto.Thang}/{dto.Nam}",
                        IdNguoiDung = nguoiDungId ?? 0,
                        NgayTao = VnTime.Now
                    });

                    await _context.SaveChangesAsync();
                }

                return Ok(new
                {
                    success = true,
                    message = $"Đã lưu {saved.Count} bản ghi" + (errors.Any() ? $", {errors.Count} lỗi" : ""),
                    soLuongLuu = saved.Count,
                    errors
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi nhập hàng loạt chỉ số");
                return StatusCode(500, new { success = false, message = "Lỗi server khi lưu dữ liệu" });
            }
        }

        // PUT /api/chisodiennuoc/{id}
        [HttpPut("{id}")]
        public async Task<IActionResult> CapNhat(int id, [FromBody] ChiSoUpdateDTO dto)
        {
            try
            {
                if (dto.ChiSoMoi < dto.ChiSoCu)
                    return BadRequest(new { success = false, message = "Chỉ số mới phải lớn hơn hoặc bằng chỉ số cũ" });

                var entity = await _context.ChiSoDienNuocs
                    .Include(x => x.IdCanHoNavigation)
                    .Include(x => x.IdLoaiPhiNavigation)
                    .FirstOrDefaultAsync(x => x.Id == id);

                if (entity == null)
                    return NotFound(new { success = false, message = "Không tìm thấy bản ghi" });

                var nguoiDungId = await User.LayIdNguoiDungAsync(_context);

                entity.ChiSoCu = dto.ChiSoCu;
                entity.ChiSoMoi = dto.ChiSoMoi;
                entity.SoLuongTieuThu = dto.ChiSoMoi - dto.ChiSoCu;
                entity.NguoiGhiNhan = nguoiDungId;
                entity.NgayGhiNhan = VnTime.Now;

                _context.NhatKyHeThongs.Add(new NhatKyHeThong
                {
                    HanhDong = "UPDATE",
                    TenDoiTuong = "ChiSoDienNuoc", IdDoiTuong = 0,
                    MoTa = $"Cập nhật chỉ số {entity.IdLoaiPhiNavigation?.TenPhi} tháng {entity.Thang}/{entity.Nam} căn hộ {entity.IdCanHoNavigation?.MaCanHo}",
                    IdNguoiDung = nguoiDungId ?? 0,
                    NgayTao = VnTime.Now
                });

                await _context.SaveChangesAsync();

                // Reload
                var updated = await _context.ChiSoDienNuocs
                    .Include(x => x.IdCanHoNavigation)
                    .Include(x => x.IdLoaiPhiNavigation)
                    .Include(x => x.NguoiGhiNhanNavigation)
                    .FirstOrDefaultAsync(x => x.Id == id);

                var result = MapToDTO(
                    updated!,
                    updated!.IdCanHoNavigation?.MaCanHo ?? "",
                    updated.IdLoaiPhiNavigation?.TenPhi ?? "",
                    updated.IdLoaiPhiNavigation?.DonViTinh,
                    updated.NguoiGhiNhanNavigation?.HoVaTen,
                    updated.IdLoaiPhiNavigation?.DonGia ?? 0
                );

                return Ok(new { success = true, data = result, message = "Cập nhật chỉ số thành công" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi cập nhật chỉ số id={Id}", id);
                return StatusCode(500, new { success = false, message = "Lỗi server" });
            }
        }

        // DELETE /api/chisodiennuoc/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> Xoa(int id)
        {
            try
            {
                var entity = await _context.ChiSoDienNuocs
                    .Include(x => x.IdCanHoNavigation)
                    .Include(x => x.IdLoaiPhiNavigation)
                    .FirstOrDefaultAsync(x => x.Id == id);

                if (entity == null)
                    return NotFound(new { success = false, message = "Không tìm thấy bản ghi" });

                var nguoiDungId = await User.LayIdNguoiDungAsync(_context);

                _context.NhatKyHeThongs.Add(new NhatKyHeThong
                {
                    HanhDong = "DELETE",
                    TenDoiTuong = "ChiSoDienNuoc", IdDoiTuong = 0,
                    MoTa = $"Xóa chỉ số {entity.IdLoaiPhiNavigation?.TenPhi} tháng {entity.Thang}/{entity.Nam} căn hộ {entity.IdCanHoNavigation?.MaCanHo}",
                    IdNguoiDung = nguoiDungId ?? 0,
                    NgayTao = VnTime.Now
                });

                _context.ChiSoDienNuocs.Remove(entity);
                await _context.SaveChangesAsync();

                return Ok(new { success = true, message = "Xóa chỉ số thành công" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xóa chỉ số id={Id}", id);
                return StatusCode(500, new { success = false, message = "Lỗi server" });
            }
        }
    }
}

