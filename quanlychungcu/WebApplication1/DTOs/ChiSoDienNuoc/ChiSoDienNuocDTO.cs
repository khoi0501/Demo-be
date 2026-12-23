namespace WebApplication1.DTOs.ChiSoDienNuoc
{
    public class ChiSoDienNuocDTO
    {
        public int Id { get; set; }
        public int IdCanHo { get; set; }
        public string MaCanHo { get; set; } = "";
        public int IdLoaiPhi { get; set; }
        public string TenPhi { get; set; } = "";
        public string? DonViTinh { get; set; }
        public int Thang { get; set; }
        public int Nam { get; set; }
        public decimal ChiSoCu { get; set; }
        public decimal ChiSoMoi { get; set; }
        public decimal SoLuongTieuThu { get; set; }  // ChiSoMoi - ChiSoCu
        public string? NguoiGhiNhan { get; set; }
        public DateTime NgayGhiNhan { get; set; }
        public decimal ThanhTien { get; set; }  // SoLuongTieuThu * DonGia
    }

    public class ChiSoCreateDTO
    {
        public int IdCanHo { get; set; }
        public int IdLoaiPhi { get; set; }
        public int Thang { get; set; }
        public int Nam { get; set; }
        public decimal ChiSoCu { get; set; }
        public decimal ChiSoMoi { get; set; }
    }

    public class ChiSoUpdateDTO
    {
        public decimal ChiSoCu { get; set; }
        public decimal ChiSoMoi { get; set; }
    }

    public class ChiSoBulkCreateDTO
    {
        public int Thang { get; set; }
        public int Nam { get; set; }
        public int IdLoaiPhi { get; set; }
        public List<ChiSoItemDTO> DanhSach { get; set; } = new();
    }

    public class ChiSoItemDTO
    {
        public int IdCanHo { get; set; }
        public decimal ChiSoCu { get; set; }
        public decimal ChiSoMoi { get; set; }
    }
}
