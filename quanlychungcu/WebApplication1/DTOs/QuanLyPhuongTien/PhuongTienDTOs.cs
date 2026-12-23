using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace WebApplication1.DTOs.QuanLyPhuongTien
{
    // ---------- 1. Loại phương tiện ----------
    public class LoaiPhuongTienDTO
    {
        public int Id { get; set; }
        public string TenLoai { get; set; } = null!;
        public decimal PhiHangThang { get; set; }
        public bool TrangThaiHoatDong { get; set; }
        public int SoLuongXe { get; set; }
    }

    public class LoaiPhuongTienRequestDTO
    {
        [Required(ErrorMessage = "Tên loại phương tiện là bắt buộc")]
        [StringLength(100, ErrorMessage = "Tên loại tối đa 100 ký tự")]
        public string TenLoai { get; set; } = null!;

        [Range(0, 100_000_000, ErrorMessage = "Phí hàng tháng phải từ 0 đến 100.000.000 VNĐ")]
        public decimal PhiHangThang { get; set; }

        public bool TrangThaiHoatDong { get; set; } = true;
    }

    // ---------- 2. Khu vực gửi xe ----------
    public class KhuVucGuiXeDTO
    {
        public int Id { get; set; }
        public int IdToaNha { get; set; }
        public string TenToaNha { get; set; } = "";
        public string TenKhuVuc { get; set; } = null!;
        public int? IdLoaiPhuongTien { get; set; }
        public string? TenLoaiPhuongTien { get; set; }
        public int SucChua { get; set; }
        public int SoChoDaDung { get; set; }
        public int SoChoTrong => Math.Max(0, SucChua - SoChoDaDung);
        public bool TrangThaiHoatDong { get; set; }
    }

    public class KhuVucGuiXeRequestDTO
    {
        public int? IdToaNha { get; set; }

        [Required(ErrorMessage = "Tên khu vực là bắt buộc")]
        [StringLength(100, ErrorMessage = "Tên khu vực tối đa 100 ký tự")]
        public string TenKhuVuc { get; set; } = null!;

        public int? IdLoaiPhuongTien { get; set; }

        [Range(1, 10000, ErrorMessage = "Sức chứa phải lớn hơn 0")]
        public int SucChua { get; set; }

        [Range(0, 10000, ErrorMessage = "Số chỗ đã dùng không hợp lệ")]
        public int SoChoDaDung { get; set; } = 0;

        public bool TrangThaiHoatDong { get; set; } = true;
    }

    // ---------- 3. Đơn đăng ký gửi xe ----------
    public class DonDangKyGuiXeDTO
    {
        public int Id { get; set; }
        public int IdCanHo { get; set; }
        public string MaCanHo { get; set; } = "";
        public int IdNguoiDung { get; set; }
        public string HoVaTenNguoiDung { get; set; } = "";
        public string? SoDienThoaiNguoiDung { get; set; }
        public int IdLoaiPhuongTien { get; set; }
        public string TenLoaiPhuongTien { get; set; } = "";
        public decimal PhiHangThang { get; set; }
        public string BienSo { get; set; } = null!;
        public string? HangXe { get; set; }
        public string? MauXe { get; set; }
        public string? AnhXe { get; set; }
        public string? TepMinhChung { get; set; }
        public DateTime NgayYeuCau { get; set; }
        public byte TrangThai { get; set; } // 0: Chờ duyệt, 1: Đã duyệt, 2: Từ chối, 3: Đã hủy
        public string TenTrangThai => TrangThai switch
        {
            0 => "Chờ duyệt",
            1 => "Đã duyệt",
            2 => "Từ chối",
            3 => "Đã hủy",
            _ => "Không xác định"
        };
        public int? NguoiXuLy { get; set; }
        public string? TenNguoiXuLy { get; set; }
        public DateTime? NgayXuLy { get; set; }
        public string? LyDoTuChoi { get; set; }
        public int? IdPhuongTien { get; set; }
        public int? IdKhuVuc { get; set; }
        public string? TenKhuVuc { get; set; }
    }

    public class TaoDonDangKyGuiXeForm
    {
        [Required(ErrorMessage = "Căn hộ là bắt buộc")]
        public int IdCanHo { get; set; }

        [Required(ErrorMessage = "Loại phương tiện là bắt buộc")]
        public int IdLoaiPhuongTien { get; set; }

        public int? IdKhuVuc { get; set; }

        [Required(ErrorMessage = "Biển số xe là bắt buộc")]
        [StringLength(20, ErrorMessage = "Biển số xe tối đa 20 ký tự")]
        public string BienSo { get; set; } = null!;

        [StringLength(100, ErrorMessage = "Hãng xe tối đa 100 ký tự")]
        public string? HangXe { get; set; }

        [StringLength(50, ErrorMessage = "Màu xe tối đa 50 ký tự")]
        public string? MauXe { get; set; }

        public IFormFile? AnhXe { get; set; }

        public IFormFile? TepMinhChung { get; set; }
    }

    public class DuyetDonDangKyRequest
    {
        // Tùy chọn: nếu null sẽ mặc định lấy IdKhuVuc cư dân đã chọn trong đơn
        public int? IdKhuVuc { get; set; }
    }

    public class TuChoiDonDangKyRequest
    {
        [Required(ErrorMessage = "Lý do từ chối là bắt buộc")]
        [StringLength(500, ErrorMessage = "Lý do từ chối tối đa 500 ký tự")]
        public string LyDoTuChoi { get; set; } = null!;
    }

    // ---------- 4. Phương tiện ----------
    public class PhuongTienDTO
    {
        public int Id { get; set; }
        public int IdCanHo { get; set; }
        public string MaCanHo { get; set; } = "";
        public int? IdNguoiDung { get; set; }
        public string? HoVaTenChuXe { get; set; }
        public string? SoDienThoaiChuXe { get; set; }
        public int IdLoaiPhuongTien { get; set; }
        public string TenLoaiPhuongTien { get; set; } = "";
        public decimal PhiHangThang { get; set; }
        public string BienSo { get; set; } = null!;
        public string? HangXe { get; set; }
        public string? MauXe { get; set; }
        public string? AnhXe { get; set; }
        public int? IdKhuVuc { get; set; }
        public string? TenKhuVuc { get; set; }
        public byte TrangThai { get; set; } = 1;
        public string TenTrangThai => "Đang sử dụng";
        public DateTime NgayDangKy { get; set; }
    }

    public class DangKyGiupCuDanForm
    {
        [Required(ErrorMessage = "Căn hộ là bắt buộc")]
        public int IdCanHo { get; set; }

        public int? IdNguoiDung { get; set; }

        [Required(ErrorMessage = "Loại phương tiện là bắt buộc")]
        public int IdLoaiPhuongTien { get; set; }

        [Required(ErrorMessage = "Khu vực gửi xe là bắt buộc")]
        public int IdKhuVuc { get; set; }

        [Required(ErrorMessage = "Biển số xe là bắt buộc")]
        [StringLength(20, ErrorMessage = "Biển số xe tối đa 20 ký tự")]
        public string BienSo { get; set; } = null!;

        [StringLength(100, ErrorMessage = "Hãng xe tối đa 100 ký tự")]
        public string? HangXe { get; set; }

        [StringLength(50, ErrorMessage = "Màu xe tối đa 50 ký tự")]
        public string? MauXe { get; set; }

        public IFormFile? AnhXe { get; set; }
    }

    public class CapNhatPhuongTienDTO
    {
        [Required(ErrorMessage = "Biển số xe là bắt buộc")]
        [StringLength(20, ErrorMessage = "Biển số xe tối đa 20 ký tự")]
        public string BienSo { get; set; } = null!;

        public int IdLoaiPhuongTien { get; set; }

        public int? IdKhuVuc { get; set; }

        [StringLength(100, ErrorMessage = "Hãng xe tối đa 100 ký tự")]
        public string? HangXe { get; set; }

        [StringLength(50, ErrorMessage = "Màu xe tối đa 50 ký tự")]
        public string? MauXe { get; set; }

        public byte TrangThai { get; set; } = 1;
    }

    // ---------- 5. Phân trang ----------
    public class DanhSachDonDangKyResponse
    {
        public int TotalRecords { get; set; }
        public List<DonDangKyGuiXeDTO> Items { get; set; } = new();
    }

    public class DanhSachPhuongTienResponse
    {
        public int TotalRecords { get; set; }
        public List<PhuongTienDTO> Items { get; set; } = new();
    }
}
