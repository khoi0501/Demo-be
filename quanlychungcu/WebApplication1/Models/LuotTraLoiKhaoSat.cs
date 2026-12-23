using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("LuotTraLoiKhaoSat")]
public partial class LuotTraLoiKhaoSat
{
    [Key]
    public int Id { get; set; }

    public int IdKhaoSat { get; set; }

    public int? IdNguoiDung { get; set; }

    public int? IdCanHo { get; set; }

    public DateTime NgayGui { get; set; }

    [InverseProperty("IdLuotTraLoiNavigation")]
    public virtual ICollection<ChiTietCauTraLoi> ChiTietCauTraLois { get; set; } = new List<ChiTietCauTraLoi>();

    [ForeignKey("IdCanHo")]
    [InverseProperty("LuotTraLoiKhaoSats")]
    public virtual CanHo? IdCanHoNavigation { get; set; }

    [ForeignKey("IdKhaoSat")]
    [InverseProperty("LuotTraLoiKhaoSats")]
    public virtual KhaoSat IdKhaoSatNavigation { get; set; } = null!;

    [ForeignKey("IdNguoiDung")]
    [InverseProperty("LuotTraLoiKhaoSats")]
    public virtual NguoiDung? IdNguoiDungNavigation { get; set; }
}
