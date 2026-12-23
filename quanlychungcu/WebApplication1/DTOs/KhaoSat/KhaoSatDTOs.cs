namespace WebApplication1.DTOs.KhaoSat
{
    // ─── Admin: Tạo / cập nhật khảo sát ───────────────────────────────────────

    public class TaoKhaoSatRequest
    {
        public string TieuDe { get; set; } = null!;
        public string? MoTa { get; set; }
        public DateTime? NgayBatDau { get; set; }
        public DateTime? NgayKetThuc { get; set; }
        public bool KhaoSatAnDanh { get; set; } = false;
        public bool ChoPhepGuiNhieuLan { get; set; } = false;
        public List<TaoCauHoiRequest> CauHois { get; set; } = new();
    }

    public class TaoCauHoiRequest
    {
        public string NoiDungCauHoi { get; set; } = null!;
        /// <summary>1=TuLuan, 2=MotLuaChon, 3=NhieuLuaChon, 4=ThangDiem</summary>
        public byte LoaiCauHoi { get; set; }
        public bool BatBuocTraLoi { get; set; }
        public int ThuTuHienThi { get; set; }
        public List<TaoLuaChonRequest>? LuaChons { get; set; }
    }

    public class TaoLuaChonRequest
    {
        public string NoiDungLuaChon { get; set; } = null!;
        public int ThuTuHienThi { get; set; }
    }

    // ─── Admin: Danh sách (summary) ───────────────────────────────────────────

    public class KhaoSatSummaryDTO
    {
        public int Id { get; set; }
        public string TieuDe { get; set; } = null!;
        public string? MoTa { get; set; }
        public DateTime? NgayBatDau { get; set; }
        public DateTime? NgayKetThuc { get; set; }
        /// <summary>0=NhapNhay, 1=DangMo, 2=DaDong</summary>
        public byte TrangThai { get; set; }
        public int SoCauHoi { get; set; }
        public int SoLuotThamGia { get; set; }
        public DateTime NgayTao { get; set; }
        /// <summary>true nếu cư dân hiện tại đã tham gia khảo sát</summary>
        public bool DaLamKhaoSat { get; set; }
    }

    // ─── Admin + Cư dân: Chi tiết ─────────────────────────────────────────────

    public class KhaoSatChiTietDTO
    {
        public int Id { get; set; }
        public string TieuDe { get; set; } = null!;
        public string? MoTa { get; set; }
        public DateTime? NgayBatDau { get; set; }
        public DateTime? NgayKetThuc { get; set; }
        public bool KhaoSatAnDanh { get; set; }
        public byte TrangThai { get; set; }
        public List<CauHoiDTO> CauHois { get; set; } = new();
        /// <summary>true nếu người dùng hiện tại đã nộp bài rồi</summary>
        public bool DaLamKhaoSat { get; set; }
    }

    public class CauHoiDTO
    {
        public int Id { get; set; }
        public string NoiDungCauHoi { get; set; } = null!;
        public byte LoaiCauHoi { get; set; }
        public bool BatBuocTraLoi { get; set; }
        public int ThuTuHienThi { get; set; }
        public List<LuaChonDTO>? LuaChons { get; set; }
    }

    public class LuaChonDTO
    {
        public int Id { get; set; }
        public string NoiDungLuaChon { get; set; } = null!;
        public int ThuTuHienThi { get; set; }
    }

    // ─── Cư dân: Nộp bài ──────────────────────────────────────────────────────

    public class NopKhaoSatRequest
    {
        public int IdKhaoSat { get; set; }
        public List<TraLoiCauHoiRequest> DsTraLoi { get; set; } = new();
    }

    public class TraLoiCauHoiRequest
    {
        public int IdCauHoi { get; set; }
        /// <summary>Cho loại MotLuaChon (2)</summary>
        public int? IdLuaChon { get; set; }
        /// <summary>Cho loại NhieuLuaChon (3)</summary>
        public List<int>? DsIdLuaChon { get; set; }
        /// <summary>Cho loại TuLuan (1)</summary>
        public string? NoiDungTraLoi { get; set; }
        /// <summary>Cho loại ThangDiem (4) – giá trị 1-5</summary>
        public byte? GiaTriThangDiem { get; set; }
    }

    // ─── Admin: Kết quả thống kê ──────────────────────────────────────────────

    public class KetQuaKhaoSatDTO
    {
        public int IdKhaoSat { get; set; }
        public string TieuDe { get; set; } = null!;
        public int TongSoLuot { get; set; }
        public List<KetQuaCauHoiDTO> KetQuaCauHois { get; set; } = new();
    }

    public class KetQuaCauHoiDTO
    {
        public int IdCauHoi { get; set; }
        public string NoiDungCauHoi { get; set; } = null!;
        public byte LoaiCauHoi { get; set; }
        public int TongSoTraLoi { get; set; }
        public List<KetQuaLuaChonDTO>? KetQuaLuaChons { get; set; }
        public List<string>? DsTraLoiTuLuan { get; set; }
        public double? DiemTrungBinh { get; set; }
    }

    public class KetQuaLuaChonDTO
    {
        public int IdLuaChon { get; set; }
        public string NoiDungLuaChon { get; set; } = null!;
        public int SoLuotChon { get; set; }
        public double TiLePhanTram { get; set; }
    }

    // ─── Đổi trạng thái ───────────────────────────────────────────────────────

    public class DoiTrangThaiRequest
    {
        /// <summary>0=NhapNhay, 1=DangMo, 2=DaDong</summary>
        public byte TrangThai { get; set; }
    }
}
