using System.ComponentModel.DataAnnotations;

namespace WebApplication1.DTOs.QuanLyThongTin
{
    // DTO trả về cho NguoiDung (danh sách và chi tiết)
    public class NguoiDungDTO
    {
        public int Id { get; set; }
        public string HoVaTen { get; set; } = null!;
        public string? SoDienThoai { get; set; }
        public string? AnhDaiDien { get; set; }
        public byte? GioiTinh { get; set; }
        public DateOnly? NgaySinh { get; set; }
        public string? SoCccd { get; set; }
        public string? DiaChi { get; set; }
        public string? QueQuan { get; set; }
        public string? QuocTich { get; set; }
        public string? TrangThai { get; set; }
        public string? GhiChu { get; set; }
        public DateTime NgayTao { get; set; }
        public DateTime? NgayCapNhat { get; set; }

        // Thông tin tài khoản liên kết (nếu có)
        public TaiKhoanRutGonDTO? TaiKhoan { get; set; }

        // [MỚI] Các căn hộ người này đang ở (chỉ được điền ở API chi tiết)
        public List<CanHoCuTruDTO> DanhSachCanHo { get; set; } = new List<CanHoCuTruDTO>();
    }

    // DTO rút gọn thông tin TaiKhoan
    public class TaiKhoanRutGonDTO
    {
        public string Email { get; set; } = null!;
        public bool IsAdmin { get; set; }
        public string? TenPhanLoai { get; set; } // Lấy từ PhanLoaiNguoiDung
    }

    // [MỚI] DTO rút gọn thông tin căn hộ mà người dùng đang cư trú
    public class CanHoCuTruDTO
    {
        public int IdCanHo { get; set; }
        public string MaCanHo { get; set; } = null!;
        public int SoTang { get; set; }
        public byte LoaiQuanHe { get; set; }
        public string TenLoaiQuanHe { get; set; } = null!; // "Chủ hộ", "Người thuê", "Thành viên"
        public bool LaNguoiDaiDien { get; set; }
        public DateOnly? NgayChuyenDen { get; set; }
    }

    // DTO dùng cho việc Create và Update NguoiDung
    public class NguoiDungRequestDTO
    {
        [Required(ErrorMessage = "Họ và tên là bắt buộc")]
        [StringLength(150, ErrorMessage = "Họ và tên không được vượt quá 150 ký tự")]
        public string HoVaTen { get; set; } = null!;

        [Required(ErrorMessage = "Số điện thoại là bắt buộc")]
        [RegularExpression(@"^\d{9,11}$", ErrorMessage = "Số điện thoại phải gồm 9–11 chữ số")]
        public string? SoDienThoai { get; set; }

        [StringLength(500, ErrorMessage = "Link ảnh đại diện quá dài")]
        public string? AnhDaiDien { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn giới tính")]
        [Range(0, 1, ErrorMessage = "Giới tính không hợp lệ")]
        public byte? GioiTinh { get; set; }

        [Required(ErrorMessage = "Ngày sinh là bắt buộc")]
        public DateOnly? NgaySinh { get; set; }

        [Required(ErrorMessage = "Số CCCD là bắt buộc")]
        [RegularExpression(@"^\d{12}$", ErrorMessage = "Số CCCD phải có đủ 12 chữ số")]
        public string? SoCccd { get; set; }

        [Required(ErrorMessage = "Địa chỉ là bắt buộc")]
        [StringLength(300, ErrorMessage = "Địa chỉ không được vượt quá 300 ký tự")]
        public string? DiaChi { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn quê quán")]
        [StringLength(300, ErrorMessage = "Quê quán không được vượt quá 300 ký tự")]
        public string? QueQuan { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn quốc tịch")]
        [StringLength(100, ErrorMessage = "Quốc tịch không được vượt quá 100 ký tự")]
        public string? QuocTich { get; set; }

        [StringLength(50, ErrorMessage = "Trạng thái không được vượt quá 50 ký tự")]
        public string? TrangThai { get; set; }

        [StringLength(500, ErrorMessage = "Ghi chú không được vượt quá 500 ký tự")]
        public string? GhiChu { get; set; }

        // Tùy chọn gắn ngay vào căn hộ khi tạo người dùng mới
        public GanCanHoDTO? GanCanHo { get; set; }

        // Tùy chọn cập nhật / chuyển / gỡ căn hộ khi sửa người dùng
        public CapNhatCanHoCuTruDTO? CapNhatCanHo { get; set; }
    }

    public class GanCanHoDTO
    {
        [Range(1, int.MaxValue, ErrorMessage = "Căn hộ không hợp lệ")]
        public int IdCanHo { get; set; }

        [Range(0, 2, ErrorMessage = "Loại quan hệ không hợp lệ (0: Chủ hộ, 1: Người thuê, 2: Thành viên)")]
        public byte LoaiQuanHe { get; set; } = 2;

        public bool LaNguoiDaiDien { get; set; }

        public DateOnly? NgayChuyenDen { get; set; }
    }

    public class CapNhatCanHoCuTruDTO
    {
        public int? IdCanHoCu { get; set; }
        public int? IdCanHoMoi { get; set; }

        [Range(0, 2, ErrorMessage = "Loại quan hệ không hợp lệ (0: Chủ hộ, 1: Người thuê, 2: Thành viên)")]
        public byte LoaiQuanHe { get; set; } = 2;

        public bool LaNguoiDaiDien { get; set; }

        public DateOnly? NgayChuyenDen { get; set; }
    }

    // DTO cho phân trang
    public class DanhSachNguoiDungResponse
    {
        public int TotalRecords { get; set; }
        public List<NguoiDungDTO> Items { get; set; } = new List<NguoiDungDTO>();
    }
}