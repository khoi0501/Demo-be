using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("LuaChonCauHoi")]
public partial class LuaChonCauHoi
{
    [Key]
    public int Id { get; set; }

    public int IdCauHoi { get; set; }

    [StringLength(300)]
    public string NoiDungLuaChon { get; set; } = null!;

    public int ThuTuHienThi { get; set; }

    [InverseProperty("IdLuaChonNavigation")]
    public virtual ICollection<ChiTietCauTraLoi> ChiTietCauTraLois { get; set; } = new List<ChiTietCauTraLoi>();

    [ForeignKey("IdCauHoi")]
    [InverseProperty("LuaChonCauHois")]
    public virtual CauHoiKhaoSat IdCauHoiNavigation { get; set; } = null!;
}
