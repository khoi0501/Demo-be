using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("CanHoCuDan")]
public partial class CanHoCuDan
{
    [Key]
    public int Id { get; set; }

    public int IdCanHo { get; set; }

    public int IdNguoiDung { get; set; }

    public byte LoaiQuanHe { get; set; }

    public bool LaNguoiDaiDien { get; set; }

    public DateOnly? NgayChuyenDen { get; set; }

    public DateOnly? NgayChuyenDi { get; set; }

    public bool TrangThaiHoatDong { get; set; }

    [ForeignKey("IdCanHo")]
    [InverseProperty("CanHoCuDans")]
    public virtual CanHo IdCanHoNavigation { get; set; } = null!;

    [ForeignKey("IdNguoiDung")]
    [InverseProperty("CanHoCuDans")]
    public virtual NguoiDung IdNguoiDungNavigation { get; set; } = null!;

    [InverseProperty("IdCanHoCuDanNavigation")]
    public virtual ICollection<HopDong> HopDongs { get; set; } = new List<HopDong>();
}
