using System.ComponentModel.DataAnnotations;

namespace WebApplication1.DTOs.CanHo
{
    // DTO trả về cho CanHo (GET danh sách)
    public class CanHoDTO
    {
        public int Id { get; set; }
        public int IdToaNha { get; set; }
        public string MaCanHo { get; set; } = null!;
        public int SoTang { get; set; }
        public decimal? DienTich { get; set; }
        public int? PhongNgu { get; set; }
        public int? NhaVeSinh { get; set; }
        public byte TrangThai { get; set; }
        public string? GhiChu { get; set; }
        public DateOnly? NgayBanGiao { get; set; }
        public DateTime NgayTao { get; set; }
        public DateTime? NgayCapNhat { get; set; }
        // Số cư dân đang ở (đếm từ CanHoCuDan có TrangThaiHoatDong = true)
        public int SoCuDanDangO { get; set; }
        public bool DaCoChuHo { get; set; }
    }

    // DTO trả về cho GET /api/canho (danh sách có phân trang)
    public class CanHoDanhSachResponse
    {
        public int TotalRecords { get; set; }
        public List<CanHoDTO> Items { get; set; } = new List<CanHoDTO>();
    }

    // DTO cho cư dân đang ở (trả về trong GET chi tiết)
    public class CuDanDTO
    {
        public int IdNguoiDung { get; set; }
        public string HoVaTen { get; set; } = null!;
        public string? AnhDaiDien { get; set; }
        public byte LoaiQuanHe { get; set; }
        public bool LaNguoiDaiDien { get; set; }
        public DateOnly? NgayChuyenDen { get; set; }
    }

    // DTO chi tiết CanHo (GET /api/canho/{id})
    public class CanHoChiTietDTO : CanHoDTO
    {
        public List<CuDanDTO> DanhSachCuDan { get; set; } = new List<CuDanDTO>();
    }

    // DTO dùng cho tạo mới (POST /api/canho) - KHÔNG có IdToaNha, TrangThai (mặc định 0 = Trống)
    public class CanHoCreateDTO
    {
        [Required(ErrorMessage = "Mã căn hộ là bắt buộc")]
        [StringLength(30, ErrorMessage = "Mã căn hộ không được vượt quá 30 ký tự")]
        public string MaCanHo { get; set; } = null!;

        [Required(ErrorMessage = "Số tầng là bắt buộc")]
        [Range(1, int.MaxValue, ErrorMessage = "Số tầng phải là số nguyên dương")]
        public int SoTang { get; set; }

        [Range(0.01, double.MaxValue, ErrorMessage = "Diện tích phải lớn hơn 0")]
        public decimal? DienTich { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Số phòng ngủ phải là số nguyên dương")]
        public int? PhongNgu { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Số nhà vệ sinh phải là số nguyên dương")]
        public int? NhaVeSinh { get; set; }

        [StringLength(500, ErrorMessage = "Ghi chú không được vượt quá 500 ký tự")]
        public string? GhiChu { get; set; }

        public DateOnly? NgayBanGiao { get; set; }
    }

    // DTO dùng cho cập nhật (PUT /api/canho/{id}) - CÓ TrangThai
    public class CanHoUpdateDTO
    {
        [Required(ErrorMessage = "Mã căn hộ là bắt buộc")]
        [StringLength(30, ErrorMessage = "Mã căn hộ không được vượt quá 30 ký tự")]
        public string MaCanHo { get; set; } = null!;

        [Required(ErrorMessage = "Số tầng là bắt buộc")]
        [Range(1, int.MaxValue, ErrorMessage = "Số tầng phải là số nguyên dương")]
        public int SoTang { get; set; }

        [Range(0.01, double.MaxValue, ErrorMessage = "Diện tích phải lớn hơn 0")]
        public decimal? DienTich { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Số phòng ngủ phải là số nguyên dương")]
        public int? PhongNgu { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Số nhà vệ sinh phải là số nguyên dương")]
        public int? NhaVeSinh { get; set; }

        [Range(0, 3, ErrorMessage = "Trạng thái không hợp lệ (0-3)")]
        public byte TrangThai { get; set; }

        [StringLength(500, ErrorMessage = "Ghi chú không được vượt quá 500 ký tự")]
        public string? GhiChu { get; set; }

        public DateOnly? NgayBanGiao { get; set; }
    }

    // DTO cho danh sách cư dân (dùng trong response)
    public class CuDanResponseDTO
    {
        public int IdNguoiDung { get; set; }
        public string HoVaTen { get; set; } = null!;
        public string? AnhDaiDien { get; set; }
        public byte LoaiQuanHe { get; set; }
        public bool LaNguoiDaiDien { get; set; }
        public DateOnly? NgayChuyenDen { get; set; }
    }
}