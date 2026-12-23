using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("LoaiPhanAnh")]
public partial class LoaiPhanAnh
{
    [Key]
    public int Id { get; set; }

    [StringLength(100)]
    public string TenLoai { get; set; } = null!;

    [StringLength(300)]
    public string? MoTa { get; set; }

    public int? SoGioCamKetXuLy { get; set; }

    public bool TrangThaiHoatDong { get; set; }

    [InverseProperty("IdLoaiPhanAnhNavigation")]
    public virtual ICollection<PhanAnh> PhanAnhs { get; set; } = new List<PhanAnh>();
}
