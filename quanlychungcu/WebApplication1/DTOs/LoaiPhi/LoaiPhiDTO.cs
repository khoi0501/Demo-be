namespace WebApplication1.DTOs.LoaiPhi
{
    // ---- Trả về danh sách / chi tiết ----
    public class LoaiPhiDTO
    {
        public int Id { get; set; }
        public string MaPhi { get; set; } = null!;
        public string TenPhi { get; set; } = null!;

        /// <summary>0=Cố định, 1=Theo m², 2=Theo chỉ số tiêu thụ, 3=Theo phương tiện</summary>
        public byte CachTinh { get; set; }
        public string TenCachTinh => CachTinh switch
        {
            0 => "Cố định",
            1 => "Theo m²",
            2 => "Theo chỉ số tiêu thụ",
            3 => "Theo phương tiện",
            _ => "Không xác định"
        };

        public decimal DonGia { get; set; }
        public string? DonViTinh { get; set; }
        public bool LaPhiDinhKy { get; set; }
        public bool TrangThaiHoatDong { get; set; }

        // Thống kê số hóa đơn đang dùng loại phí này
        public int SoHoaDonDungToi { get; set; }
    }

    // ---- Tạo mới ----
    public class LoaiPhiCreateDTO
    {
        public string? MaPhi { get; set; }
        public string TenPhi { get; set; } = null!;
        public byte CachTinh { get; set; }
        public decimal DonGia { get; set; }
        public string? DonViTinh { get; set; }
        public bool LaPhiDinhKy { get; set; } = true;
        public bool TrangThaiHoatDong { get; set; } = true;
    }

    // ---- Cập nhật ----
    public class LoaiPhiUpdateDTO
    {
        public string TenPhi { get; set; } = null!;
        public byte CachTinh { get; set; }
        public decimal DonGia { get; set; }
        public string? DonViTinh { get; set; }
        public bool LaPhiDinhKy { get; set; }
        public bool TrangThaiHoatDong { get; set; }
    }
}
