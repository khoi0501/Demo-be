using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("CauHoiKhaoSat")]
public partial class CauHoiKhaoSat
{
    [Key]
    public int Id { get; set; }

    public int IdKhaoSat { get; set; }

    [StringLength(500)]
    public string NoiDungCauHoi { get; set; } = null!;

    public byte LoaiCauHoi { get; set; }

    public bool BatBuocTraLoi { get; set; }

    public int ThuTuHienThi { get; set; }

    [InverseProperty("IdCauHoiNavigation")]
    public virtual ICollection<ChiTietCauTraLoi> ChiTietCauTraLois { get; set; } = new List<ChiTietCauTraLoi>();

    [ForeignKey("IdKhaoSat")]
    [InverseProperty("CauHoiKhaoSats")]
    public virtual KhaoSat IdKhaoSatNavigation { get; set; } = null!;

    [InverseProperty("IdCauHoiNavigation")]
    public virtual ICollection<LuaChonCauHoi> LuaChonCauHois { get; set; } = new List<LuaChonCauHoi>();
}
