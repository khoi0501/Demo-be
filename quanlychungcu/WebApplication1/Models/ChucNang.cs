using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("ChucNang")]
[Index("MaChucNang", Name = "UQ__ChucNang__B26DC2563262A56C", IsUnique = true)]
public partial class ChucNang
{
    [Key]
    public int Id { get; set; }

    [StringLength(30)]
    public string MaChucNang { get; set; } = null!;

    [StringLength(150)]
    public string TenChucNang { get; set; } = null!;

    [StringLength(300)]
    public string? MoTa { get; set; }

    [InverseProperty("IdChucNangNavigation")]
    public virtual ICollection<PhanQuyenChucNang> PhanQuyenChucNangs { get; set; } = new List<PhanQuyenChucNang>();

    [InverseProperty("IdChucNangNavigation")]
    public virtual ICollection<HanhDong> HanhDongs { get; set; } = new List<HanhDong>();
}
