using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("NhatKyHeThong")]
public partial class NhatKyHeThong
{
    [Key]
    public long Id { get; set; }

    public int IdNguoiDung { get; set; }

    [StringLength(50)]
    public string HanhDong { get; set; } = null!;

    [StringLength(100)]
    public string TenDoiTuong { get; set; } = null!;

    public int IdDoiTuong { get; set; }

    [StringLength(500)]
    public string? MoTa { get; set; }

    public DateTime NgayTao { get; set; }

    [ForeignKey("IdNguoiDung")]
    [InverseProperty("NhatKyHeThongs")]
    public virtual NguoiDung IdNguoiDungNavigation { get; set; } = null!;
}
