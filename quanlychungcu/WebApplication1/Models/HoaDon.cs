using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("HoaDon")]
[Index("SoHoaDon", Name = "UQ__HoaDon__012E9E53C8D21B27", IsUnique = true)]
public partial class HoaDon
{
    [Key]
    public int Id { get; set; }

    [StringLength(30)]
    public string SoHoaDon { get; set; } = null!;

    public int IdToaNha { get; set; }

    public int IdCanHo { get; set; }

    public byte Thang { get; set; }

    public short Nam { get; set; }

    public DateOnly NgayLap { get; set; }

    public DateOnly? HanThanhToan { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal TongTien { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal SoTienDaTra { get; set; }

    public byte TrangThai { get; set; }

    [StringLength(500)]
    public string? GhiChu { get; set; }

    public int? NguoiTao { get; set; }

    public DateTime NgayTao { get; set; }

    [InverseProperty("IdHoaDonNavigation")]
    public virtual ICollection<ChiTietHoaDon> ChiTietHoaDons { get; set; } = new List<ChiTietHoaDon>();

    [ForeignKey("IdCanHo")]
    [InverseProperty("HoaDons")]
    public virtual CanHo IdCanHoNavigation { get; set; } = null!;

    [ForeignKey("IdToaNha")]
    [InverseProperty("HoaDons")]
    public virtual ToaNha IdToaNhaNavigation { get; set; } = null!;

    [ForeignKey("NguoiTao")]
    [InverseProperty("HoaDons")]
    public virtual NguoiDung? NguoiTaoNavigation { get; set; }

    [InverseProperty("IdHoaDonNavigation")]
    public virtual ICollection<ThanhToan> ThanhToans { get; set; } = new List<ThanhToan>();
}
