using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("TaiKhoan")]
[Index("Email", Name = "UQ__TaiKhoan__A9D105348710977E", IsUnique = true)]
[Index("IdNguoiDung", Name = "UQ__TaiKhoan__FEE82D41A94E9BFF", IsUnique = true)]
public partial class TaiKhoan
{
    [Key]
    public int Id { get; set; }

    public int IdNguoiDung { get; set; }

    [StringLength(150)]
    public string Email { get; set; } = null!;

    [StringLength(300)]
    public string MatKhau { get; set; } = null!;

    public bool IsAdmin { get; set; }

    public int? IdPhanLoaiNguoiDung { get; set; }

    public int? IdToaNha { get; set; }

    public int SoLanNhapSaiMatKhau { get; set; }

    public DateTime? ThoiGianKhoaMatKhau { get; set; }

    [StringLength(20)]
    public string? EmailCode { get; set; }

    public DateTime? LanDangNhapCuoi { get; set; }

    public bool TrangThaiHoatDong { get; set; }

    public DateTime NgayTao { get; set; }

    public DateTime? NgayCapNhat { get; set; }

    public DateTime? NgayHetHanOtp { get; set; }

    [ForeignKey("IdNguoiDung")]
    [InverseProperty("TaiKhoan")]
    public virtual NguoiDung IdNguoiDungNavigation { get; set; } = null!;

    [ForeignKey("IdPhanLoaiNguoiDung")]
    [InverseProperty("TaiKhoans")]
    public virtual PhanLoaiNguoiDung? IdPhanLoaiNguoiDungNavigation { get; set; }

    [ForeignKey("IdToaNha")]
    [InverseProperty("TaiKhoans")]
    public virtual ToaNha? IdToaNhaNavigation { get; set; }

    [InverseProperty("IdTaiKhoanNavigation")]
    public virtual ICollection<PhanQuyenChucNang> PhanQuyenChucNangs { get; set; } = new List<PhanQuyenChucNang>();

    [InverseProperty("IdTaiKhoanNavigation")]
    public virtual ICollection<PhanQuyenTaiKhoan> PhanQuyenTaiKhoans { get; set; } = new List<PhanQuyenTaiKhoan>();
}
