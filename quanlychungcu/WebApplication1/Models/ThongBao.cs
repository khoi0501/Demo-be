using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("ThongBao")]
public partial class ThongBao
{
    [Key]
    public int Id { get; set; }

    public int IdToaNha { get; set; }

    public int? IdLoaiThongBao { get; set; }

    [StringLength(250)]
    public string TieuDe { get; set; } = null!;

    public string NoiDung { get; set; } = null!;

    public byte MucDoUuTien { get; set; }

    public byte DoiTuongNhan { get; set; }

    public bool GhimThongBao { get; set; }

    public DateTime? NgayDang { get; set; }

    public DateTime? NgayHetHan { get; set; }

    public byte TrangThai { get; set; }

    public int NguoiTao { get; set; }

    public DateTime NgayTao { get; set; }

    public DateTime? NgayCapNhat { get; set; }

    [InverseProperty("IdThongBaoNavigation")]
    public virtual ICollection<DaXemThongBao> DaXemThongBaos { get; set; } = new List<DaXemThongBao>();

    [InverseProperty("IdThongBaoNavigation")]
    public virtual ICollection<DoiTuongNhanThongBao> DoiTuongNhanThongBaos { get; set; } = new List<DoiTuongNhanThongBao>();

    [ForeignKey("IdLoaiThongBao")]
    [InverseProperty("ThongBaos")]
    public virtual LoaiThongBao? IdLoaiThongBaoNavigation { get; set; }

    [ForeignKey("IdToaNha")]
    [InverseProperty("ThongBaos")]
    public virtual ToaNha IdToaNhaNavigation { get; set; } = null!;

    [ForeignKey("NguoiTao")]
    [InverseProperty("ThongBaos")]
    public virtual NguoiDung NguoiTaoNavigation { get; set; } = null!;

    [InverseProperty("IdThongBaoNavigation")]
    public virtual ICollection<TepDinhKemThongBao> TepDinhKemThongBaos { get; set; } = new List<TepDinhKemThongBao>();
}
