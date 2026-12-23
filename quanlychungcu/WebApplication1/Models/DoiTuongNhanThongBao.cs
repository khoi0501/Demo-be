using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("DoiTuongNhanThongBao")]
public partial class DoiTuongNhanThongBao
{
    [Key]
    public int Id { get; set; }

    public int IdThongBao { get; set; }

    public int? IdCanHo { get; set; }

    public int? IdNguoiDung { get; set; }

    [ForeignKey("IdCanHo")]
    [InverseProperty("DoiTuongNhanThongBaos")]
    public virtual CanHo? IdCanHoNavigation { get; set; }

    [ForeignKey("IdNguoiDung")]
    [InverseProperty("DoiTuongNhanThongBaos")]
    public virtual NguoiDung? IdNguoiDungNavigation { get; set; }

    [ForeignKey("IdThongBao")]
    [InverseProperty("DoiTuongNhanThongBaos")]
    public virtual ThongBao IdThongBaoNavigation { get; set; } = null!;
}
