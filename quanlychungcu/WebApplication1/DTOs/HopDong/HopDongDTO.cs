using System;
using System.ComponentModel.DataAnnotations;

namespace WebApplication1.DTOs.HopDong
{
    public class HopDongDTO
    {
        public int Id { get; set; }
        public string MaHopDong { get; set; } = null!;

        // Thong tin can ho
        public int IdCanHo { get; set; }
        public string MaCanHo { get; set; } = null!;
        public int SoTang { get; set; }
        public decimal? DienTich { get; set; }
        public string TenToaNha { get; set; } = string.Empty;
        public int? PhongNgu { get; set; }
        public int? NhaVeSinh { get; set; }

        // Thong tin cu dan / nguoi thue / mua
        public int IdNguoiDung { get; set; }
        public string HoVaTen { get; set; } = null!;
        public string? SoDienThoai { get; set; }
        public string? SoCccd { get; set; }
        public string? DiaChi { get; set; }
        public string? QueQuan { get; set; }
        public DateOnly? NgaySinh { get; set; }
        public byte? GioiTinh { get; set; }

        public int? IdCanHoCuDan { get; set; }
        public byte LoaiHopDong { get; set; } // 0: Mua ban, 1: Thue
        public string TenLoaiHopDong => LoaiHopDong == 0 ? "Hợp đồng mua bán căn hộ" : "Hợp đồng thuê căn hộ";

        public string TieuDe { get; set; } = null!;
        public decimal GiaTri { get; set; }
        public decimal? TienDatCoc { get; set; }
        public int ChuKyThanhToan { get; set; } // thang
        public DateOnly NgayHieuLuc { get; set; }
        public DateOnly? NgayHetHan { get; set; }

        public byte TrangThai { get; set; } // 0: Chua ky, 1: Da ky & Luu, 2: Da thanh ly
        
        public bool DaHetHan { get; set; }
        public bool SapHetHan { get; set; }
        public int? SoNgayConLai { get; set; }

        public string TenTrangThai => TrangThai switch
        {
            0 => "Chưa ký",
            1 when DaHetHan => "Đã hết hạn",
            1 when SapHetHan => $"Sắp hết hạn ({SoNgayConLai} ngày)",
            1 => "Đang hiệu lực",
            2 => "Đã thanh lý",
            _ => "Khác"
        };

        public DateTime? NgayKy { get; set; }
        public string? ChuKyAnh { get; set; }
        public string? ChuKySoRsa { get; set; }
        public string? HashHopDong { get; set; }
        public string? MaXacThuc { get; set; }
        public string? DieuKhoan { get; set; }
        public string? GhiChu { get; set; }
        public DateTime NgayTao { get; set; }
        public DateTime? NgayCapNhat { get; set; }
        public int? NguoiTao { get; set; }
    }

    public class HopDongCreateDTO
    {
        [Required(ErrorMessage = "Vui lòng chọn căn hộ")]
        public int IdCanHo { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn người dùng")]
        public int IdNguoiDung { get; set; }

        public int? IdCanHoCuDan { get; set; }

        public byte LoaiHopDong { get; set; } = 1; // 0: Mua ban, 1: Thue

        public string? TieuDe { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "Giá trị hợp đồng không hợp lệ")]
        public decimal GiaTri { get; set; } = 0;

        public decimal? TienDatCoc { get; set; } = 0;

        public int ChuKyThanhToan { get; set; } = 1;

        [Required(ErrorMessage = "Ngày hiệu lực là bắt buộc")]
        public DateOnly NgayHieuLuc { get; set; }

        public DateOnly? NgayHetHan { get; set; }

        public string? DieuKhoan { get; set; }

        public string? GhiChu { get; set; }

        /// <summary>
        /// Nếu chọn true và người dùng chưa có trong CanHoCuDan, tự động add vào CanHoCuDan
        /// </summary>
        public bool TuDongLienKetCuDan { get; set; } = true;
    }

    public class HopDongUpdateDTO
    {
        public string? TieuDe { get; set; }
        public decimal? GiaTri { get; set; }
        public decimal? TienDatCoc { get; set; }
        public int? ChuKyThanhToan { get; set; }
        public DateOnly? NgayHieuLuc { get; set; }
        public DateOnly? NgayHetHan { get; set; }
        public string? DieuKhoan { get; set; }
        public string? GhiChu { get; set; }
        public byte? TrangThai { get; set; }
    }

    public class HopDongKyDTO
    {
        [Required(ErrorMessage = "Chữ ký hình ảnh không được để trống")]
        public string ChuKyAnh { get; set; } = null!; // Base64 data URL
    }

    public class HopDongXacNhanAdminDTO
    {
        public byte TrangThai { get; set; } = 1; // 1: Da ky & Luu
        public string? GhiChu { get; set; }
    }
}
