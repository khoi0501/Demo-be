using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("LoaiThongBao")]
public partial class LoaiThongBao
{
    [Key]
    public int Id { get; set; }

    [StringLength(100)]
    public string TenLoai { get; set; } = null!;

    [StringLength(20)]
    public string? MaMau { get; set; }

    public bool TrangThaiHoatDong { get; set; }

    [InverseProperty("IdLoaiThongBaoNavigation")]
    public virtual ICollection<ThongBao> ThongBaos { get; set; } = new List<ThongBao>();
}
