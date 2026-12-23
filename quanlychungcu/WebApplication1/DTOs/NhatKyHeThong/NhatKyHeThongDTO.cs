using System;
using System.Collections.Generic;

namespace WebApplication1.DTOs.NhatKyHeThong
{
    public class NhatKyHeThongItemDTO
    {
        public long Id { get; set; }
        public int IdNguoiDung { get; set; }
        public string TenNguoiDung { get; set; } = "";
        public string? Email { get; set; }
        public string? SoDienThoai { get; set; }
        public string? AnhDaiDien { get; set; }
        public string HanhDong { get; set; } = null!;
        public string TenDoiTuong { get; set; } = null!;
        public int IdDoiTuong { get; set; }
        public string? MoTa { get; set; }
        public DateTime NgayTao { get; set; }
        // TenDangNhap không có trong TaiKhoan, dùng Email thay thế
    }

    public class NhatKyFilterRequest
    {
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public string? Keyword { get; set; }
        public string? HanhDong { get; set; }
        public string? TenDoiTuong { get; set; }
        public DateTime? TuNgay { get; set; }
        public DateTime? DenNgay { get; set; }
    }

    public class NhatKySummaryDTO
    {
        public int TotalLogs { get; set; }
        public int TotalThem { get; set; }
        public int TotalSua { get; set; }
        public int TotalXoa { get; set; }
        public int TotalKhac { get; set; }
    }

    public class NhatKyListResponse
    {
        public List<NhatKyHeThongItemDTO> Items { get; set; } = new();
        public int Total { get; set; }
        public int PageNumber { get; set; }
        public int PageSize { get; set; }
        public int TotalPages { get; set; }
        public NhatKySummaryDTO Summary { get; set; } = new();
    }

    public class NhatKyMetaResponse
    {
        public List<string> HanhDongs { get; set; } = new();
        public List<string> DoiTuongs { get; set; } = new();
    }
}
