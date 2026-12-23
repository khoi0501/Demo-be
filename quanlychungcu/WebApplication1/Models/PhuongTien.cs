using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("PhuongTien")]
[Index("BienSo", Name = "UQ__PhuongTi__F7052EB6ECED8540", IsUnique = true)]
public partial class PhuongTien
{
    [Key]
    public int Id { get; set; }

    public int IdCanHo { get; set; }

    public int? IdNguoiDung { get; set; }

    public int IdLoaiPhuongTien { get; set; }

    [StringLength(20)]
    public string BienSo { get; set; } = null!;

    [StringLength(100)]
    public string? HangXe { get; set; }

    [StringLength(50)]
    public string? MauXe { get; set; }

    [StringLength(500)]
    public string? AnhXe { get; set; }

    public byte TrangThai { get; set; }

    public DateTime NgayDangKy { get; set; }

    public int? IdKhuVuc { get; set; }

    [InverseProperty("IdPhuongTienNavigation")]
    public virtual ICollection<DonDangKyGuiXe> DonDangKyGuiXes { get; set; } = new List<DonDangKyGuiXe>();

    [ForeignKey("IdCanHo")]
    [InverseProperty("PhuongTiens")]
    public virtual CanHo IdCanHoNavigation { get; set; } = null!;

    [ForeignKey("IdKhuVuc")]
    [InverseProperty("PhuongTiens")]
    public virtual KhuVucGuiXe? IdKhuVucNavigation { get; set; }

    [ForeignKey("IdLoaiPhuongTien")]
    [InverseProperty("PhuongTiens")]
    public virtual LoaiPhuongTien IdLoaiPhuongTienNavigation { get; set; } = null!;

    [ForeignKey("IdNguoiDung")]
    [InverseProperty("PhuongTiens")]
    public virtual NguoiDung? IdNguoiDungNavigation { get; set; }
}
