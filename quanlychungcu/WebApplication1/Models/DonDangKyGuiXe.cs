using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("DonDangKyGuiXe")]
public partial class DonDangKyGuiXe
{
    [Key]
    public int Id { get; set; }

    public int IdCanHo { get; set; }

    public int IdNguoiDung { get; set; }

    public int IdLoaiPhuongTien { get; set; }

    [StringLength(20)]
    public string BienSo { get; set; } = null!;

    [StringLength(100)]
    public string? HangXe { get; set; }

    [StringLength(50)]
    public string? MauXe { get; set; }

    [StringLength(500)]
    public string? AnhXe { get; set; }

    [StringLength(500)]
    public string? TepMinhChung { get; set; }

    public DateTime NgayYeuCau { get; set; }

    public byte TrangThai { get; set; }

    public int? NguoiXuLy { get; set; }

    public DateTime? NgayXuLy { get; set; }

    [StringLength(500)]
    public string? LyDoTuChoi { get; set; }

    public int? IdPhuongTien { get; set; }

    public int? IdKhuVuc { get; set; }

    [ForeignKey("IdCanHo")]
    [InverseProperty("DonDangKyGuiXes")]
    public virtual CanHo IdCanHoNavigation { get; set; } = null!;

    [ForeignKey("IdKhuVuc")]
    [InverseProperty("DonDangKyGuiXes")]
    public virtual KhuVucGuiXe? IdKhuVucNavigation { get; set; }

    [ForeignKey("IdLoaiPhuongTien")]
    [InverseProperty("DonDangKyGuiXes")]
    public virtual LoaiPhuongTien IdLoaiPhuongTienNavigation { get; set; } = null!;

    [ForeignKey("IdNguoiDung")]
    [InverseProperty("DonDangKyGuiXeIdNguoiDungNavigations")]
    public virtual NguoiDung IdNguoiDungNavigation { get; set; } = null!;

    [ForeignKey("IdPhuongTien")]
    [InverseProperty("DonDangKyGuiXes")]
    public virtual PhuongTien? IdPhuongTienNavigation { get; set; }

    [ForeignKey("NguoiXuLy")]
    [InverseProperty("DonDangKyGuiXeNguoiXuLyNavigations")]
    public virtual NguoiDung? NguoiXuLyNavigation { get; set; }
}
