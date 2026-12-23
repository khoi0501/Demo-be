using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("LuotTuongTacBaiViet")]
[Index("IdBaiViet", "IdNguoiDung", Name = "UQ_TuongTacBaiViet", IsUnique = true)]
public partial class LuotTuongTacBaiViet
{
    [Key]
    public long Id { get; set; }

    public int IdBaiViet { get; set; }

    public int IdNguoiDung { get; set; }

    public byte LoaiTuongTac { get; set; }

    public DateTime NgayTao { get; set; }

    [ForeignKey("IdBaiViet")]
    [InverseProperty("LuotTuongTacBaiViets")]
    public virtual BaiViet IdBaiVietNavigation { get; set; } = null!;

    [ForeignKey("IdNguoiDung")]
    [InverseProperty("LuotTuongTacBaiViets")]
    public virtual NguoiDung IdNguoiDungNavigation { get; set; } = null!;
}
