using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("TepDinhKemThongBao")]
public partial class TepDinhKemThongBao
{
    [Key]
    public int Id { get; set; }

    public int IdThongBao { get; set; }

    [StringLength(250)]
    public string TenTep { get; set; } = null!;

    [StringLength(500)]
    public string DuongDanTep { get; set; } = null!;

    public long? DungLuong { get; set; }

    [StringLength(100)]
    public string? LoaiTep { get; set; }

    [ForeignKey("IdThongBao")]
    [InverseProperty("TepDinhKemThongBaos")]
    public virtual ThongBao IdThongBaoNavigation { get; set; } = null!;
}
