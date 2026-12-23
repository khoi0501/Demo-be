using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("LoaiPhuongTien")]
public partial class LoaiPhuongTien
{
    [Key]
    public int Id { get; set; }

    [StringLength(100)]
    public string TenLoai { get; set; } = null!;

    [Column(TypeName = "decimal(18, 2)")]
    public decimal PhiHangThang { get; set; }

    public bool TrangThaiHoatDong { get; set; }

    [InverseProperty("IdLoaiPhuongTienNavigation")]
    public virtual ICollection<DonDangKyGuiXe> DonDangKyGuiXes { get; set; } = new List<DonDangKyGuiXe>();

    [InverseProperty("IdLoaiPhuongTienNavigation")]
    public virtual ICollection<KhuVucGuiXe> KhuVucGuiXes { get; set; } = new List<KhuVucGuiXe>();

    [InverseProperty("IdLoaiPhuongTienNavigation")]
    public virtual ICollection<PhuongTien> PhuongTiens { get; set; } = new List<PhuongTien>();
}
