using System.Collections.Generic;

namespace WebApplication1.DTOs.PhanQuyen
{
    public class HanhDongDTO
    {
        public int Id { get; set; }
        public int IdChucNang { get; set; }
        public string MaHanhDong { get; set; } = null!;
        public string TenHanhDong { get; set; } = null!;
        public string LoaiHanhDong { get; set; } = "CRUD";
        public int ThuTu { get; set; }
        public string? MoTa { get; set; }
    }

    public class ChucNangDTO
    {
        public int Id { get; set; }
        public string MaChucNang { get; set; } = null!;
        public string TenChucNang { get; set; } = null!;
        public string? MoTa { get; set; }
        public List<HanhDongDTO> HanhDongs { get; set; } = new();
    }

    public class CapNhatPhanQuyenRequest
    {
        public List<int> ActionIds { get; set; } = new();
    }

    public class PhanQuyenTaiKhoanResponse
    {
        public int IdTaiKhoan { get; set; }
        public string Email { get; set; } = null!;
        public string? HoVaTen { get; set; }
        public string? AnhDaiDien { get; set; }
        public bool IsAdmin { get; set; }
        public bool CoToanQuyen { get; set; }
        public int? IdPhanLoaiNguoiDung { get; set; }
        public string? TenPhanLoai { get; set; }
        public List<int> ActionIds { get; set; } = new();
        public List<string> ActionCodes { get; set; } = new();
    }

    public class TaiKhoanPhanQuyenItemDTO
    {
        public int Id { get; set; }
        public string Email { get; set; } = null!;
        public string? HoVaTen { get; set; }
        public string? AnhDaiDien { get; set; }
        public int? IdPhanLoaiNguoiDung { get; set; }
        public string? TenPhanLoai { get; set; }
        public bool IsAdmin { get; set; }
        public bool CoToanQuyen { get; set; }
        public bool TrangThaiHoatDong { get; set; }
        public int SoLuongQuyen { get; set; }
    }
}
