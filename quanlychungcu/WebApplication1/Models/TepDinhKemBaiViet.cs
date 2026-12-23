using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("TepDinhKemBaiViet")]
public partial class TepDinhKemBaiViet
{
    [Key]
    public int Id { get; set; }

    public int IdBaiViet { get; set; }

    [StringLength(500)]
    public string DuongDanTep { get; set; } = null!;

    [StringLength(250)]
    public string? TenTep { get; set; }

    [StringLength(100)]
    public string? LoaiTep { get; set; }

    [ForeignKey("IdBaiViet")]
    [InverseProperty("TepDinhKemBaiViets")]
    public virtual BaiViet IdBaiVietNavigation { get; set; } = null!;
}
