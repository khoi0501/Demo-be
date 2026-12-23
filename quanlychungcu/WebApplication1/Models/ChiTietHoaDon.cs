using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("ChiTietHoaDon")]
public partial class ChiTietHoaDon
{
    [Key]
    public int Id { get; set; }

    public int IdHoaDon { get; set; }

    public int IdLoaiPhi { get; set; }

    [StringLength(300)]
    public string? DienGiai { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal SoLuong { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal DonGia { get; set; }

    [Column(TypeName = "decimal(37, 4)")]
    public decimal? ThanhTien { get; set; }

    [ForeignKey("IdHoaDon")]
    [InverseProperty("ChiTietHoaDons")]
    public virtual HoaDon IdHoaDonNavigation { get; set; } = null!;

    [ForeignKey("IdLoaiPhi")]
    [InverseProperty("ChiTietHoaDons")]
    public virtual LoaiPhi IdLoaiPhiNavigation { get; set; } = null!;
}
