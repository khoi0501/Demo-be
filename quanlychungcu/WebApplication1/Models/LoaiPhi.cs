using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("LoaiPhi")]
[Index("MaPhi", Name = "UQ__LoaiPhi__3AE0AA64BFE50531", IsUnique = true)]
public partial class LoaiPhi
{
    [Key]
    public int Id { get; set; }

    public int? IdToaNha { get; set; }

    [StringLength(30)]
    public string MaPhi { get; set; } = null!;

    [StringLength(150)]
    public string TenPhi { get; set; } = null!;

    public byte CachTinh { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal DonGia { get; set; }

    [StringLength(30)]
    public string? DonViTinh { get; set; }

    public bool LaPhiDinhKy { get; set; }

    public bool TrangThaiHoatDong { get; set; }

    [InverseProperty("IdLoaiPhiNavigation")]
    public virtual ICollection<ChiSoDienNuoc> ChiSoDienNuocs { get; set; } = new List<ChiSoDienNuoc>();

    [InverseProperty("IdLoaiPhiNavigation")]
    public virtual ICollection<ChiTietHoaDon> ChiTietHoaDons { get; set; } = new List<ChiTietHoaDon>();

    [ForeignKey("IdToaNha")]
    [InverseProperty("LoaiPhis")]
    public virtual ToaNha? IdToaNhaNavigation { get; set; }
}
