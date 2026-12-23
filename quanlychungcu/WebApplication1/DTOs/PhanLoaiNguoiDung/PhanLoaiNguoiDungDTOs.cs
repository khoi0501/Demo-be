using System.ComponentModel.DataAnnotations;

namespace WebApplication1.DTOs.PhanLoaiNguoiDung
{
    // DTO trả về
    public class PhanLoaiNguoiDungDTO
    {
        public int Id { get; set; }
        public string TenPhanLoai { get; set; } = null!;
        public int SoLuongTaiKhoan { get; set; } // Số tài khoản đang dùng phân loại này
    }

    // DTO dùng cho tạo mới
    public class PhanLoaiNguoiDungCreateDTO
    {
        [Required(ErrorMessage = "Tên phân loại là bắt buộc")]
        [StringLength(100, ErrorMessage = "Tên phân loại không được vượt quá 100 ký tự")]
        public string TenPhanLoai { get; set; } = null!;
    }

    // DTO dùng cho cập nhật
    public class PhanLoaiNguoiDungUpdateDTO
    {
        [Required(ErrorMessage = "Tên phân loại là bắt buộc")]
        [StringLength(100, ErrorMessage = "Tên phân loại không được vượt quá 100 ký tự")]
        public string TenPhanLoai { get; set; } = null!;
    }
}