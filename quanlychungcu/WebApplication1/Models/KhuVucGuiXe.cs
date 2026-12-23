using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("KhuVucGuiXe")]
public partial class KhuVucGuiXe
{
    [Key]
    public int Id { get; set; }

    public int IdToaNha { get; set; }

    [StringLength(100)]
    public string TenKhuVuc { get; set; } = null!;

    public int? IdLoaiPhuongTien { get; set; }

    public int SucChua { get; set; }

    public int SoChoDaDung { get; set; }

    public bool TrangThaiHoatDong { get; set; }

    [ForeignKey("IdLoaiPhuongTien")]
    [InverseProperty("KhuVucGuiXes")]
    public virtual LoaiPhuongTien? IdLoaiPhuongTienNavigation { get; set; }

    [ForeignKey("IdToaNha")]
    [InverseProperty("KhuVucGuiXes")]
    public virtual ToaNha IdToaNhaNavigation { get; set; } = null!;

    [InverseProperty("IdKhuVucNavigation")]
    public virtual ICollection<DonDangKyGuiXe> DonDangKyGuiXes { get; set; } = new List<DonDangKyGuiXe>();

    [InverseProperty("IdKhuVucNavigation")]
    public virtual ICollection<PhuongTien> PhuongTiens { get; set; } = new List<PhuongTien>();
}
