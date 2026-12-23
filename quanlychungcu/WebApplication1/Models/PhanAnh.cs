using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("PhanAnh")]
[Index("MaPhieu", Name = "UQ__PhanAnh__2660BFE16AB7185D", IsUnique = true)]
public partial class PhanAnh
{
    [Key]
    public int Id { get; set; }

    [StringLength(30)]
    public string MaPhieu { get; set; } = null!;

    public int IdToaNha { get; set; }

    public int? IdCanHo { get; set; }

    public int IdNguoiDung { get; set; }

    public int? IdLoaiPhanAnh { get; set; }

    public byte LoaiPhieu { get; set; }

    [StringLength(250)]
    public string TieuDe { get; set; } = null!;

    public string NoiDung { get; set; } = null!;

    [StringLength(200)]
    public string? ViTri { get; set; }

    public byte MucDoUuTien { get; set; }

    public byte TrangThai { get; set; }

    public int? NguoiDuocGiao { get; set; }

    public DateTime? NgayDuKienXong { get; set; }

    public DateTime? NgayHoanThanh { get; set; }

    public string? GhiChuXuLy { get; set; }

    public byte? DiemDanhGia { get; set; }

    [StringLength(500)]
    public string? NhanXetDanhGia { get; set; }

    public DateTime NgayTao { get; set; }

    public DateTime? NgayCapNhat { get; set; }

    [ForeignKey("IdCanHo")]
    [InverseProperty("PhanAnhs")]
    public virtual CanHo? IdCanHoNavigation { get; set; }

    [ForeignKey("IdLoaiPhanAnh")]
    [InverseProperty("PhanAnhs")]
    public virtual LoaiPhanAnh? IdLoaiPhanAnhNavigation { get; set; }

    [ForeignKey("IdNguoiDung")]
    [InverseProperty("PhanAnhIdNguoiDungNavigations")]
    public virtual NguoiDung IdNguoiDungNavigation { get; set; } = null!;

    [ForeignKey("IdToaNha")]
    [InverseProperty("PhanAnhs")]
    public virtual ToaNha IdToaNhaNavigation { get; set; } = null!;

    [InverseProperty("IdPhanAnhNavigation")]
    public virtual ICollection<LichSuXuLyPhanAnh> LichSuXuLyPhanAnhs { get; set; } = new List<LichSuXuLyPhanAnh>();

    [ForeignKey("NguoiDuocGiao")]
    [InverseProperty("PhanAnhNguoiDuocGiaoNavigations")]
    public virtual NguoiDung? NguoiDuocGiaoNavigation { get; set; }

    [InverseProperty("IdPhanAnhNavigation")]
    public virtual ICollection<TepDinhKemPhanAnh> TepDinhKemPhanAnhs { get; set; } = new List<TepDinhKemPhanAnh>();
}
