using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("ChiTietCauTraLoi")]
public partial class ChiTietCauTraLoi
{
    [Key]
    public long Id { get; set; }

    public int IdLuotTraLoi { get; set; }

    public int IdCauHoi { get; set; }

    public int? IdLuaChon { get; set; }

    public string? NoiDungTraLoi { get; set; }

    public byte? GiaTriThangDiem { get; set; }

    [ForeignKey("IdCauHoi")]
    [InverseProperty("ChiTietCauTraLois")]
    public virtual CauHoiKhaoSat IdCauHoiNavigation { get; set; } = null!;

    [ForeignKey("IdLuaChon")]
    [InverseProperty("ChiTietCauTraLois")]
    public virtual LuaChonCauHoi? IdLuaChonNavigation { get; set; }

    [ForeignKey("IdLuotTraLoi")]
    [InverseProperty("ChiTietCauTraLois")]
    public virtual LuotTraLoiKhaoSat IdLuotTraLoiNavigation { get; set; } = null!;
}
