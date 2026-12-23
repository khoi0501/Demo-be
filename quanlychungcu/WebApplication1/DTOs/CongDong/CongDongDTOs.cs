namespace WebApplication1.DTOs.CongDong
{
    public class NguoiDangDTO
    {
        public int Id { get; set; }
        public string HoVaTen { get; set; } = "";
        public string AnhDaiDien { get; set; } = "";
        // Chỉ trả về cho admin
        public string? CanHo { get; set; }
    }

    public class TepDinhKemBaiVietDTO
    {
        public int Id { get; set; }
        public string Ten { get; set; } = "";
        public string Url { get; set; } = "";
        public string Loai { get; set; } = "";
    }

    public class BinhLuanDTO
    {
        public int Id { get; set; }
        public int? IdBinhLuanCha { get; set; }
        public NguoiDangDTO NguoiBinhLuan { get; set; } = new();
        public string NoiDung { get; set; } = "";
        public DateTime NgayTao { get; set; }
        public bool LaCuaToi { get; set; }
    }

    public class BaiVietDTO
    {
        public int Id { get; set; }
        public string TieuDe { get; set; } = "";
        public string NoiDung { get; set; } = "";
        public int? IdLoaiBaiViet { get; set; }
        public string TenLoaiBaiViet { get; set; } = "";
        public NguoiDangDTO NguoiDang { get; set; } = new();
        // 0 = Chờ duyệt, 1 = Đã duyệt, 2 = Từ chối
        public int TrangThai { get; set; }
        public bool GhimBaiViet { get; set; }
        public int LuotXem { get; set; }
        public int SoBinhLuan { get; set; }
        public int SoLuotTuongTac { get; set; }
        public bool DaThich { get; set; }
        public bool LaCuaToi { get; set; }
        public DateTime NgayTao { get; set; }
        public DateTime? NgayDuyet { get; set; }
        public string? NguoiDuyet { get; set; }
        public List<TepDinhKemBaiVietDTO> TepDinhKem { get; set; } = new();
        // Chỉ có ở API chi tiết
        public List<BinhLuanDTO> BinhLuan { get; set; } = new();
    }

    // multipart/form-data khi cư dân đăng bài
    public class TaoBaiVietForm
    {
        public string? TieuDe { get; set; }
        public string? NoiDung { get; set; }
        public string? TenLoaiBaiViet { get; set; }
        public List<IFormFile>? Images { get; set; }
    }

    public class GuiBinhLuanRequest
    {
        public string? NoiDung { get; set; }
        public int? IdBinhLuanCha { get; set; }
    }
}