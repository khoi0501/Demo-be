namespace WebApplication1.DTOs.HoaDon
{
    // DTO cho danh sách hóa đơn
    public class HoaDonListDTO
    {
        public int Id { get; set; }
        public string SoHoaDon { get; set; } = null!;
        public string MaCanHo { get; set; } = null!;
        public int Thang { get; set; }
        public int Nam { get; set; }
        public string NgayLap { get; set; } = null!;
        public string? HanThanhToan { get; set; }
        public decimal TongTien { get; set; }
        public decimal SoTienDaTra { get; set; }
        public decimal ConLai { get; set; } // TongTien - SoTienDaTra
        public int TrangThai { get; set; }
        public string TenTrangThai { get; set; } = null!;
        public string? GhiChu { get; set; }
        public string? NguoiTao { get; set; }
        public string NgayTao { get; set; } = null!;
    }

    // DTO chi tiết (kèm ChiTietHoaDon và ThanhToan)
    public class HoaDonChiTietDTO : HoaDonListDTO
    {
        public List<ChiTietHoaDonDTO> ChiTiet { get; set; } = new();
        public List<ThanhToanDTO> DanhSachThanhToan { get; set; } = new();
    }

    public class ChiTietHoaDonDTO
    {
        public int Id { get; set; }
        public int IdLoaiPhi { get; set; }
        public string TenPhi { get; set; } = null!;
        public string? DienGiai { get; set; }
        public decimal SoLuong { get; set; }
        public string? DonViTinh { get; set; }
        public decimal DonGia { get; set; }
        public decimal ThanhTien { get; set; }
    }

    public class ThanhToanDTO
    {
        public int Id { get; set; }
        public string MaGiaoDich { get; set; } = null!;
        public decimal SoTien { get; set; }
        public int PhuongThuc { get; set; }
        public string TenPhuongThuc { get; set; } = null!;
        public string? MaThamChieu { get; set; }
        public string NgayThanhToan { get; set; } = null!;
        public int TrangThai { get; set; }
        public string TenTrangThai { get; set; } = null!;
        public string? NguoiXacNhan { get; set; }
        public string? GhiChu { get; set; }
    }

    // Tạo hóa đơn thủ công 1 căn hộ
    public class HoaDonCreateDTO
    {
        public int IdCanHo { get; set; }
        public int Thang { get; set; }
        public int Nam { get; set; }
        public string NgayLap { get; set; } = null!;
        public string? HanThanhToan { get; set; }
        public string? GhiChu { get; set; }
        public List<ChiTietCreateDTO> ChiTiet { get; set; } = new();
    }

    public class ChiTietCreateDTO
    {
        public int IdLoaiPhi { get; set; }
        public string? DienGiai { get; set; }
        public decimal SoLuong { get; set; }
        public decimal DonGia { get; set; }
    }

    // Bulk create: tạo hóa đơn hàng loạt cho tất cả căn hộ trong 1 tháng
    public class HoaDonBulkCreateDTO
    {
        public int Thang { get; set; }
        public int Nam { get; set; }
        public string NgayLap { get; set; } = null!;
        public string? HanThanhToan { get; set; }
        public string? GhiChu { get; set; }
        public List<int>? IdLoaiPhis { get; set; }
    }

    // Ghi nhận thanh toán
    public class ThanhToanCreateDTO
    {
        public decimal SoTien { get; set; }
        public int PhuongThuc { get; set; }
        public string? MaThamChieu { get; set; }
        public string NgayThanhToan { get; set; } = null!;
        public string? GhiChu { get; set; }
    }
}
