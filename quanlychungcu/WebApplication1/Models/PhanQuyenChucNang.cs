using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("PhanQuyenChucNang")]
[Index("IdTaiKhoan", "IdChucNang", Name = "UQ_PhanQuyen", IsUnique = true)]
public partial class PhanQuyenChucNang
{
    [Key]
    public int Id { get; set; }

    public int IdTaiKhoan { get; set; }

    public int IdChucNang { get; set; }

    public bool QuyenXem { get; set; }

    public bool QuyenThem { get; set; }

    public bool QuyenSua { get; set; }

    public bool QuyenXoa { get; set; }

    [ForeignKey("IdChucNang")]
    [InverseProperty("PhanQuyenChucNangs")]
    public virtual ChucNang IdChucNangNavigation { get; set; } = null!;

    [ForeignKey("IdTaiKhoan")]
    [InverseProperty("PhanQuyenChucNangs")]
    public virtual TaiKhoan IdTaiKhoanNavigation { get; set; } = null!;
}
