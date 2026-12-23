using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("TepDinhKemPhanAnh")]
public partial class TepDinhKemPhanAnh
{
    [Key]
    public int Id { get; set; }

    public int IdPhanAnh { get; set; }

    [StringLength(250)]
    public string TenTep { get; set; } = null!;

    [StringLength(500)]
    public string DuongDanTep { get; set; } = null!;

    [StringLength(100)]
    public string? LoaiTep { get; set; }

    public DateTime NgayTaiLen { get; set; }

    [ForeignKey("IdPhanAnh")]
    [InverseProperty("TepDinhKemPhanAnhs")]
    public virtual PhanAnh IdPhanAnhNavigation { get; set; } = null!;
}
