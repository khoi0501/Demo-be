using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("DaXemThongBao")]
[Index("IdThongBao", "IdNguoiDung", Name = "UQ_DaXemThongBao", IsUnique = true)]
public partial class DaXemThongBao
{
    [Key]
    public long Id { get; set; }

    public int IdThongBao { get; set; }

    public int IdNguoiDung { get; set; }

    public DateTime NgayDoc { get; set; }

    [ForeignKey("IdNguoiDung")]
    [InverseProperty("DaXemThongBaos")]
    public virtual NguoiDung IdNguoiDungNavigation { get; set; } = null!;

    [ForeignKey("IdThongBao")]
    [InverseProperty("DaXemThongBaos")]
    public virtual ThongBao IdThongBaoNavigation { get; set; } = null!;
}
