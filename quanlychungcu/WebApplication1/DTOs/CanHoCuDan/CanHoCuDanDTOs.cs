using System.ComponentModel.DataAnnotations;

namespace WebApplication1.DTOs.CanHoCuDan
{
    // DTO trả về cho GET danh sách cư dân đang hoạt động
    public class CanHoCuDanDTO
    {
        public int Id { get; set; }
        public int IdCanHo { get; set; }
        public string MaCanHo { get; set; } = null!;
        public int IdNguoiDung { get; set; }
        public string HoVaTen { get; set; } = null!;
        public string? SoDienThoai { get; set; }
        public string? AnhDaiDien { get; set; }
        public byte? GioiTinh { get; set; }
        public DateOnly? NgaySinh { get; set; }
        public byte LoaiQuanHe { get; set; }
        public string TenLoaiQuanHe { get; set; } = null!; // "Chủ hộ", "Người thuê", "Thành viên"
        public bool LaNguoiDaiDien { get; set; }
        public DateOnly? NgayChuyenDen { get; set; }
        public DateOnly? NgayChuyenDi { get; set; }
        public bool TrangThaiHoatDong { get; set; }
    }

    // DTO dùng cho POST /api/canhocudan - Thêm cư dân mới
    public class CanHoCuDanCreateDTO
    {
        [Required(ErrorMessage = "Căn hộ là bắt buộc")]
        public int IdCanHo { get; set; }

        [Required(ErrorMessage = "Người dùng là bắt buộc")]
        public int IdNguoiDung { get; set; }

        [Required(ErrorMessage = "Loại quan hệ là bắt buộc")]
        [Range(0, 2, ErrorMessage = "Loại quan hệ không hợp lệ (0: Chủ hộ, 1: Người thuê, 2: Thành viên)")]
        public byte LoaiQuanHe { get; set; }

        public bool LaNguoiDaiDien { get; set; }

        [Required(ErrorMessage = "Ngày chuyển đến là bắt buộc")]
        public DateOnly? NgayChuyenDen { get; set; }
    }

    // DTO dùng cho PUT /api/canhocudan/{id} - Cập nhật cư dân
    public class CanHoCuDanUpdateDTO
    {
        [Required(ErrorMessage = "Loại quan hệ là bắt buộc")]
        [Range(0, 2, ErrorMessage = "Loại quan hệ không hợp lệ (0: Chủ hộ, 1: Người thuê, 2: Thành viên)")]
        public byte LoaiQuanHe { get; set; }

        public bool LaNguoiDaiDien { get; set; }
    }

    // DTO trả về cho POST - kèm thông tin người dùng
    public class CanHoCuDanResponseDTO : CanHoCuDanDTO
    {
        // Kế thừa từ CanHoCuDanDTO
    }
}