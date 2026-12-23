using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("ToaNha")]
[Index("MaToaNha", Name = "UQ__ToaNha__BD2DD1609B7FADC2", IsUnique = true)]
public partial class ToaNha
{
    [Key]
    public int Id { get; set; }

    [StringLength(30)]
    public string MaToaNha { get; set; } = null!;

    [StringLength(200)]
    public string TenToaNha { get; set; } = null!;

    [StringLength(300)]
    public string DiaChi { get; set; } = null!;

    [StringLength(100)]
    public string? Phuong { get; set; }

    [StringLength(100)]
    public string? Quan { get; set; }

    [StringLength(100)]
    public string? TinhThanh { get; set; }

    public int? TongSoTang { get; set; }

    public int? SoTangHam { get; set; }

    [StringLength(20)]
    public string? SoHotline { get; set; }

    [StringLength(500)]
    public string? AnhDaiDien { get; set; }

    public string? MoTa { get; set; }

    public bool TrangThaiHoatDong { get; set; }

    public DateTime NgayTao { get; set; }

    public DateTime? NgayCapNhat { get; set; }

    [InverseProperty("IdToaNhaNavigation")]
    public virtual ICollection<BaiViet> BaiViets { get; set; } = new List<BaiViet>();

    [InverseProperty("IdToaNhaNavigation")]
    public virtual ICollection<CanHo> CanHos { get; set; } = new List<CanHo>();

    [InverseProperty("IdToaNhaNavigation")]
    public virtual ICollection<HoaDon> HoaDons { get; set; } = new List<HoaDon>();

    [InverseProperty("IdToaNhaNavigation")]
    public virtual ICollection<KhaoSat> KhaoSats { get; set; } = new List<KhaoSat>();

    [InverseProperty("IdToaNhaNavigation")]
    public virtual ICollection<KhuVucGuiXe> KhuVucGuiXes { get; set; } = new List<KhuVucGuiXe>();

    [InverseProperty("IdToaNhaNavigation")]
    public virtual ICollection<LoaiPhi> LoaiPhis { get; set; } = new List<LoaiPhi>();

    [InverseProperty("IdToaNhaNavigation")]
    public virtual ICollection<PhanAnh> PhanAnhs { get; set; } = new List<PhanAnh>();

    [InverseProperty("IdToaNhaNavigation")]
    public virtual ICollection<TaiKhoan> TaiKhoans { get; set; } = new List<TaiKhoan>();

    [InverseProperty("IdToaNhaNavigation")]
    public virtual ICollection<ThongBao> ThongBaos { get; set; } = new List<ThongBao>();
}
