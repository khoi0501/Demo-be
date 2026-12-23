using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("PhanLoaiNguoiDung")]
public partial class PhanLoaiNguoiDung
{
    [Key]
    public int Id { get; set; }

    [StringLength(100)]
    public string TenPhanLoai { get; set; } = null!;

    [InverseProperty("IdPhanLoaiNguoiDungNavigation")]
    public virtual ICollection<TaiKhoan> TaiKhoans { get; set; } = new List<TaiKhoan>();
}
