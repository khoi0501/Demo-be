using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("KhaoSat")]
public partial class KhaoSat
{
    [Key]
    public int Id { get; set; }

    public int IdToaNha { get; set; }

    [StringLength(250)]
    public string TieuDe { get; set; } = null!;

    public string? MoTa { get; set; }

    public DateTime? NgayBatDau { get; set; }

    public DateTime? NgayKetThuc { get; set; }

    public bool KhaoSatAnDanh { get; set; }

    public bool ChoPhepGuiNhieuLan { get; set; }

    public byte TrangThai { get; set; }

    public int NguoiTao { get; set; }

    public DateTime NgayTao { get; set; }

    [InverseProperty("IdKhaoSatNavigation")]
    public virtual ICollection<CauHoiKhaoSat> CauHoiKhaoSats { get; set; } = new List<CauHoiKhaoSat>();

    [ForeignKey("IdToaNha")]
    [InverseProperty("KhaoSats")]
    public virtual ToaNha IdToaNhaNavigation { get; set; } = null!;

    [InverseProperty("IdKhaoSatNavigation")]
    public virtual ICollection<LuotTraLoiKhaoSat> LuotTraLoiKhaoSats { get; set; } = new List<LuotTraLoiKhaoSat>();

    [ForeignKey("NguoiTao")]
    [InverseProperty("KhaoSats")]
    public virtual NguoiDung NguoiTaoNavigation { get; set; } = null!;
}
