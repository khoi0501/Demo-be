using System.ComponentModel.DataAnnotations;

namespace WebApplication1.DTOs.QuanLyThongBao
{
    public class LoaiThongBaoDTO
    {
        public int Id { get; set; }
        public string TenLoai { get; set; } = null!;
        public string? MaMau { get; set; }
    }

    // Dùng trong màn hình quản lý loại thông báo (gồm cả loại đang tắt)
    public class LoaiThongBaoQuanLyDTO
    {
        public int Id { get; set; }
        public string TenLoai { get; set; } = null!;
        public string? MaMau { get; set; }
        public bool TrangThaiHoatDong { get; set; }
        public int SoThongBao { get; set; }
    }

    public class LoaiThongBaoRequestDTO
    {
        [Required(ErrorMessage = "Tên loại là bắt buộc")]
        [StringLength(100, ErrorMessage = "Tên loại không được vượt quá 100 ký tự")]
        public string TenLoai { get; set; } = null!;

        [StringLength(20)]
        public string? MaMau { get; set; }

        public bool TrangThaiHoatDong { get; set; } = true;
    }

    public class TepDinhKemDTO
    {
        public int Id { get; set; }
        public string TenTep { get; set; } = null!;
        public string DuongDanTep { get; set; } = null!; // URL đầy đủ để mở / tải
        public long? DungLuong { get; set; }
        public string? LoaiTep { get; set; }
    }

    // DTO dùng cho danh sách
    public class ThongBaoDTO
    {
        public int Id { get; set; }
        public string TieuDe { get; set; } = null!;
        public string NoiDung { get; set; } = null!;
        public int? IdLoaiThongBao { get; set; }
        public string? TenLoai { get; set; }
        public string? MaMauLoai { get; set; }
        public byte MucDoUuTien { get; set; }   // 0: Bình thường, 1: Quan trọng, 2: Khẩn cấp
        public byte DoiTuongNhan { get; set; }  // 0: Toàn tòa nhà, 1: Theo căn hộ, 2: Theo người dùng
        public bool GhimThongBao { get; set; }
        public DateTime? NgayDang { get; set; }
        public DateTime? NgayHetHan { get; set; }
        public byte TrangThai { get; set; }     // 0: Nháp, 1: Đã đăng, 2: Đã gỡ
        public bool DaHetHan { get; set; }
        public int NguoiTao { get; set; }
        public string TenNguoiTao { get; set; } = null!;
        public DateTime NgayTao { get; set; }
        public DateTime? NgayCapNhat { get; set; }
        public int SoLuotXem { get; set; }
        public int SoNguoiNhan { get; set; }    // số căn hộ / số người được chọn (0 nếu toàn tòa nhà)
        public int SoTep { get; set; }          // số tệp đính kèm
    }

    public class NguoiNhanDTO
    {
        public int Id { get; set; }
        public string Ten { get; set; } = null!;
        public string? Phu { get; set; }
    }

    // DTO dùng cho chi tiết (kèm danh sách nhận)
    public class ThongBaoChiTietDTO : ThongBaoDTO
    {
        public List<NguoiNhanDTO> CanHoNhan { get; set; } = new List<NguoiNhanDTO>();
        public List<NguoiNhanDTO> NguoiDungNhan { get; set; } = new List<NguoiNhanDTO>();
        public List<TepDinhKemDTO> TepDinhKem { get; set; } = new List<TepDinhKemDTO>();
    }

    // DTO dùng cho POST / PUT
    public class ThongBaoRequestDTO
    {
        [Required(ErrorMessage = "Tiêu đề là bắt buộc")]
        [StringLength(250, ErrorMessage = "Tiêu đề không được vượt quá 250 ký tự")]
        public string TieuDe { get; set; } = null!;

        [Required(ErrorMessage = "Nội dung là bắt buộc")]
        public string NoiDung { get; set; } = null!;

        public int? IdLoaiThongBao { get; set; }

        [Range(0, 2)]
        public byte MucDoUuTien { get; set; }

        [Range(0, 2)]
        public byte DoiTuongNhan { get; set; }

        public bool GhimThongBao { get; set; }

        public DateTime? NgayHetHan { get; set; }

        [Range(0, 2)]
        public byte TrangThai { get; set; }

        public List<int>? DanhSachIdCanHo { get; set; }
        public List<int>? DanhSachIdNguoiDung { get; set; }
    }

    public class DoiTrangThaiThongBaoRequest
    {
        [Range(0, 2, ErrorMessage = "Trạng thái không hợp lệ")]
        public byte TrangThai { get; set; }
    }

    public class DanhSachThongBaoResponse
    {
        public int TotalRecords { get; set; }
        public List<ThongBaoDTO> Items { get; set; } = new List<ThongBaoDTO>();
    }
}