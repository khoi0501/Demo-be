using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("BinhLuan")]
public partial class BinhLuan
{
    [Key]
    public int Id { get; set; }

    public int IdBaiViet { get; set; }

    public int? IdBinhLuanCha { get; set; }

    public int IdNguoiDung { get; set; }

    public string NoiDung { get; set; } = null!;

    public bool DaAn { get; set; }

    public DateTime NgayTao { get; set; }

    [ForeignKey("IdBaiViet")]
    [InverseProperty("BinhLuans")]
    public virtual BaiViet IdBaiVietNavigation { get; set; } = null!;

    [ForeignKey("IdBinhLuanCha")]
    [InverseProperty("InverseIdBinhLuanChaNavigation")]
    public virtual BinhLuan? IdBinhLuanChaNavigation { get; set; }

    [ForeignKey("IdNguoiDung")]
    [InverseProperty("BinhLuans")]
    public virtual NguoiDung IdNguoiDungNavigation { get; set; } = null!;

    [InverseProperty("IdBinhLuanChaNavigation")]
    public virtual ICollection<BinhLuan> InverseIdBinhLuanChaNavigation { get; set; } = new List<BinhLuan>();
}
