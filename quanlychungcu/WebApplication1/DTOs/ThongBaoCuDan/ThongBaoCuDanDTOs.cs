namespace WebApplication1.DTOs.ThongBaoCuDan
{
    public class ThongBaoCuDanDTO
    {
        public int Id { get; set; }
        public string TieuDe { get; set; } = null!;
        public string TomTat { get; set; } = null!;
        public byte MucDoUuTien { get; set; }   // 0: Bình thường, 1: Quan trọng, 2: Khẩn cấp
        public bool GhimThongBao { get; set; }
        public DateTime NgayDang { get; set; }
        public string? TenLoai { get; set; }
        public string? MaMauLoai { get; set; }
        public bool DaDoc { get; set; }
        public int SoTep { get; set; }
    }

    public class TepDinhKemCuDanDTO
    {
        public int Id { get; set; }
        public string TenTep { get; set; } = null!;
        public string DuongDanTep { get; set; } = null!;
        public long? DungLuong { get; set; }
        public string? LoaiTep { get; set; }
    }

    public class ThongBaoCuDanChiTietDTO : ThongBaoCuDanDTO
    {
        public string NoiDung { get; set; } = null!;
        public string TenNguoiTao { get; set; } = null!;
        public DateTime? NgayHetHan { get; set; }
        public List<TepDinhKemCuDanDTO> TepDinhKem { get; set; } = new List<TepDinhKemCuDanDTO>();
    }
}