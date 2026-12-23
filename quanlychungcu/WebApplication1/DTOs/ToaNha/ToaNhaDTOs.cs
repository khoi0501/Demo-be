using System.ComponentModel.DataAnnotations;

namespace WebApplication1.DTOs.ToaNha
{
    // DTO trả về cho ToaNha (GET)
    public class ToaNhaDTO
    {
        public int Id { get; set; }
        public string MaToaNha { get; set; } = null!;
        public string TenToaNha { get; set; } = null!;
        public string DiaChi { get; set; } = null!;
        public string? Phuong { get; set; }
        public string? Quan { get; set; }
        public string? TinhThanh { get; set; }
        public int? TongSoTang { get; set; }
        public int? SoTangHam { get; set; }
        public string? SoHotline { get; set; }
        public string? AnhDaiDien { get; set; }
        public string? MoTa { get; set; }
        public bool TrangThaiHoatDong { get; set; }
        public DateTime NgayTao { get; set; }
        public DateTime? NgayCapNhat { get; set; }
    }

    // DTO response cho GET /api/toanha - bao gồm flag daKhoiTao
    public class ToaNhaResponse
    {
        public bool DaKhoiTao { get; set; }
        public ToaNhaDTO? Data { get; set; }
    }

    // DTO dùng cho khởi tạo (POST /api/toanha/khoi-tao) - KHÔNG có TrangThaiHoatDong (mặc định true)
    public class ToaNhaKhoiTaoRequestDTO
    {
        [Required(ErrorMessage = "Mã tòa nhà là bắt buộc")]
        [StringLength(30, ErrorMessage = "Mã tòa nhà không được vượt quá 30 ký tự")]
        public string MaToaNha { get; set; } = null!;

        [Required(ErrorMessage = "Tên tòa nhà là bắt buộc")]
        [StringLength(200, ErrorMessage = "Tên tòa nhà không được vượt quá 200 ký tự")]
        public string TenToaNha { get; set; } = null!;

        [Required(ErrorMessage = "Địa chỉ là bắt buộc")]
        [StringLength(300, ErrorMessage = "Địa chỉ không được vượt quá 300 ký tự")]
        public string DiaChi { get; set; } = null!;

        [StringLength(100, ErrorMessage = "Phường không được vượt quá 100 ký tự")]
        public string? Phuong { get; set; }

        [StringLength(100, ErrorMessage = "Quận không được vượt quá 100 ký tự")]
        public string? Quan { get; set; }

        [StringLength(100, ErrorMessage = "Tỉnh/Thành phố không được vượt quá 100 ký tự")]
        public string? TinhThanh { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "Tổng số tầng phải là số nguyên không âm")]
        public int? TongSoTang { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "Số tầng hầm phải là số nguyên không âm")]
        public int? SoTangHam { get; set; }

        [StringLength(20, ErrorMessage = "Số hotline không được vượt quá 20 ký tự")]
        public string? SoHotline { get; set; }

        [StringLength(500, ErrorMessage = "Link ảnh đại diện quá dài")]
        public string? AnhDaiDien { get; set; }

        public string? MoTa { get; set; }
    }

    // DTO dùng cho cập nhật (PUT /api/toanha/{id}) - CÓ TrangThaiHoatDong
    public class ToaNhaCapNhatRequestDTO
    {
        [Required(ErrorMessage = "Mã tòa nhà là bắt buộc")]
        [StringLength(30, ErrorMessage = "Mã tòa nhà không được vượt quá 30 ký tự")]
        public string MaToaNha { get; set; } = null!;

        [Required(ErrorMessage = "Tên tòa nhà là bắt buộc")]
        [StringLength(200, ErrorMessage = "Tên tòa nhà không được vượt quá 200 ký tự")]
        public string TenToaNha { get; set; } = null!;

        [Required(ErrorMessage = "Địa chỉ là bắt buộc")]
        [StringLength(300, ErrorMessage = "Địa chỉ không được vượt quá 300 ký tự")]
        public string DiaChi { get; set; } = null!;

        [StringLength(100, ErrorMessage = "Phường không được vượt quá 100 ký tự")]
        public string? Phuong { get; set; }

        [StringLength(100, ErrorMessage = "Quận không được vượt quá 100 ký tự")]
        public string? Quan { get; set; }

        [StringLength(100, ErrorMessage = "Tỉnh/Thành phố không được vượt quá 100 ký tự")]
        public string? TinhThanh { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "Tổng số tầng phải là số nguyên không âm")]
        public int? TongSoTang { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "Số tầng hầm phải là số nguyên không âm")]
        public int? SoTangHam { get; set; }

        [StringLength(20, ErrorMessage = "Số hotline không được vượt quá 20 ký tự")]
        public string? SoHotline { get; set; }

        [StringLength(500, ErrorMessage = "Link ảnh đại diện quá dài")]
        public string? AnhDaiDien { get; set; }

        public string? MoTa { get; set; }

        public bool TrangThaiHoatDong { get; set; }
    }
}