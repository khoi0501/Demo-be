using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("ThanhToan")]
[Index("MaGiaoDich", Name = "UQ__ThanhToa__0A2A24EAA378B672", IsUnique = true)]
public partial class ThanhToan
{
    [Key]
    public int Id { get; set; }

    [StringLength(40)]
    public string MaGiaoDich { get; set; } = null!;

    public int IdHoaDon { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal SoTien { get; set; }

    public byte PhuongThuc { get; set; }

    [StringLength(100)]
    public string? MaThamChieu { get; set; }

    public DateTime NgayThanhToan { get; set; }

    public byte TrangThai { get; set; }

    public int? NguoiXacNhan { get; set; }

    public DateTime? NgayXacNhan { get; set; }

    [StringLength(500)]
    public string? GhiChu { get; set; }

    [ForeignKey("IdHoaDon")]
    [InverseProperty("ThanhToans")]
    public virtual HoaDon IdHoaDonNavigation { get; set; } = null!;

    [ForeignKey("NguoiXacNhan")]
    [InverseProperty("ThanhToans")]
    public virtual NguoiDung? NguoiXacNhanNavigation { get; set; }
}
