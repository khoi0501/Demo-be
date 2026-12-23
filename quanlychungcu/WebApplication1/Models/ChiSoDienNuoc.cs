using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("ChiSoDienNuoc")]
[Index("IdCanHo", "IdLoaiPhi", "Thang", "Nam", Name = "UQ_ChiSo", IsUnique = true)]
public partial class ChiSoDienNuoc
{
    [Key]
    public int Id { get; set; }

    public int IdCanHo { get; set; }

    public int IdLoaiPhi { get; set; }

    public byte Thang { get; set; }

    public short Nam { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal ChiSoCu { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal ChiSoMoi { get; set; }

    [Column(TypeName = "decimal(19, 2)")]
    public decimal? SoLuongTieuThu { get; set; }

    public int? NguoiGhiNhan { get; set; }

    public DateTime NgayGhiNhan { get; set; }

    [ForeignKey("IdCanHo")]
    [InverseProperty("ChiSoDienNuocs")]
    public virtual CanHo IdCanHoNavigation { get; set; } = null!;

    [ForeignKey("IdLoaiPhi")]
    [InverseProperty("ChiSoDienNuocs")]
    public virtual LoaiPhi IdLoaiPhiNavigation { get; set; } = null!;

    [ForeignKey("NguoiGhiNhan")]
    [InverseProperty("ChiSoDienNuocs")]
    public virtual NguoiDung? NguoiGhiNhanNavigation { get; set; }
}
