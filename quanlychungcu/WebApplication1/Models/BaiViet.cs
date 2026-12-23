using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("BaiViet")]
public partial class BaiViet
{
    [Key]
    public int Id { get; set; }

    public int IdToaNha { get; set; }

    public int? IdLoaiBaiViet { get; set; }

    public int NguoiDang { get; set; }

    [StringLength(250)]
    public string? TieuDe { get; set; }

    public string NoiDung { get; set; } = null!;

    public byte TrangThai { get; set; }

    public bool GhimBaiViet { get; set; }

    public int LuotXem { get; set; }

    public int SoBinhLuan { get; set; }

    public int SoLuotTuongTac { get; set; }

    public int? NguoiDuyet { get; set; }

    public DateTime? NgayDuyet { get; set; }

    public DateTime NgayTao { get; set; }

    public DateTime? NgayCapNhat { get; set; }

    [InverseProperty("IdBaiVietNavigation")]
    public virtual ICollection<BinhLuan> BinhLuans { get; set; } = new List<BinhLuan>();

    [ForeignKey("IdLoaiBaiViet")]
    [InverseProperty("BaiViets")]
    public virtual LoaiBaiViet? IdLoaiBaiVietNavigation { get; set; }

    [ForeignKey("IdToaNha")]
    [InverseProperty("BaiViets")]
    public virtual ToaNha IdToaNhaNavigation { get; set; } = null!;

    [InverseProperty("IdBaiVietNavigation")]
    public virtual ICollection<LuotTuongTacBaiViet> LuotTuongTacBaiViets { get; set; } = new List<LuotTuongTacBaiViet>();

    [ForeignKey("NguoiDang")]
    [InverseProperty("BaiVietNguoiDangNavigations")]
    public virtual NguoiDung NguoiDangNavigation { get; set; } = null!;

    [ForeignKey("NguoiDuyet")]
    [InverseProperty("BaiVietNguoiDuyetNavigations")]
    public virtual NguoiDung? NguoiDuyetNavigation { get; set; }

    [InverseProperty("IdBaiVietNavigation")]
    public virtual ICollection<TepDinhKemBaiViet> TepDinhKemBaiViets { get; set; } = new List<TepDinhKemBaiViet>();
}
