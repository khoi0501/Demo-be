using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("LichSuXuLyPhanAnh")]
public partial class LichSuXuLyPhanAnh
{
    [Key]
    public long Id { get; set; }

    public int IdPhanAnh { get; set; }

    public int IdNguoiDung { get; set; }

    public byte? TrangThaiCu { get; set; }

    public byte? TrangThaiMoi { get; set; }

    public string? NoiDungGhiChu { get; set; }

    public bool GhiChuNoiBo { get; set; }

    public DateTime NgayTao { get; set; }

    [ForeignKey("IdNguoiDung")]
    [InverseProperty("LichSuXuLyPhanAnhs")]
    public virtual NguoiDung IdNguoiDungNavigation { get; set; } = null!;

    [ForeignKey("IdPhanAnh")]
    [InverseProperty("LichSuXuLyPhanAnhs")]
    public virtual PhanAnh IdPhanAnhNavigation { get; set; } = null!;
}
