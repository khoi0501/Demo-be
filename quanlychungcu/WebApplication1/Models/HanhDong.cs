using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("HanhDong")]
[Index("MaHanhDong", Name = "UQ__HanhDong__MaHanhDong", IsUnique = true)]
public partial class HanhDong
{
    [Key]
    public int Id { get; set; }

    public int IdChucNang { get; set; }

    [StringLength(60)]
    public string MaHanhDong { get; set; } = null!;

    [StringLength(150)]
    public string TenHanhDong { get; set; } = null!;

    [StringLength(30)]
    public string LoaiHanhDong { get; set; } = "CRUD";

    public int ThuTu { get; set; }

    [StringLength(300)]
    public string? MoTa { get; set; }

    [ForeignKey("IdChucNang")]
    [InverseProperty("HanhDongs")]
    public virtual ChucNang IdChucNangNavigation { get; set; } = null!;

    [InverseProperty("IdHanhDongNavigation")]
    public virtual ICollection<PhanQuyenTaiKhoan> PhanQuyenTaiKhoans { get; set; } = new List<PhanQuyenTaiKhoan>();
}
