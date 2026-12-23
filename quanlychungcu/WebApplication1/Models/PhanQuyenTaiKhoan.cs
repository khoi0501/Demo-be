using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Services;

namespace WebApplication1.Models;

[Table("PhanQuyenTaiKhoan")]
[Index("IdTaiKhoan", "IdHanhDong", Name = "UQ_PhanQuyenTaiKhoan", IsUnique = true)]
public partial class PhanQuyenTaiKhoan
{
    [Key]
    public int Id { get; set; }

    public int IdTaiKhoan { get; set; }

    public int IdHanhDong { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime NgayCap { get; set; } = VnTime.Now;

    [StringLength(100)]
    public string? NguoiCap { get; set; }

    [ForeignKey("IdHanhDong")]
    [InverseProperty("PhanQuyenTaiKhoans")]
    public virtual HanhDong IdHanhDongNavigation { get; set; } = null!;

    [ForeignKey("IdTaiKhoan")]
    [InverseProperty("PhanQuyenTaiKhoans")]
    public virtual TaiKhoan IdTaiKhoanNavigation { get; set; } = null!;
}
