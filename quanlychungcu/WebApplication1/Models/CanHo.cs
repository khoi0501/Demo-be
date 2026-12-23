using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("CanHo")]
[Index("IdToaNha", "MaCanHo", Name = "UQ_CanHo_Ma", IsUnique = true)]
public partial class CanHo
{
    [Key]
    public int Id { get; set; }

    public int IdToaNha { get; set; }

    [StringLength(30)]
    public string MaCanHo { get; set; } = null!;

    public int SoTang { get; set; }

    [Column(TypeName = "decimal(10, 2)")]
    public decimal? DienTich { get; set; }

    public int? PhongNgu { get; set; }

    public int? NhaVeSinh { get; set; }

    public byte TrangThai { get; set; }

    [StringLength(500)]
    public string? GhiChu { get; set; }

    public DateOnly? NgayBanGiao { get; set; }

    public DateTime NgayTao { get; set; }

    public DateTime? NgayCapNhat { get; set; }

    [InverseProperty("IdCanHoNavigation")]
    public virtual ICollection<CanHoCuDan> CanHoCuDans { get; set; } = new List<CanHoCuDan>();

    [InverseProperty("IdCanHoNavigation")]
    public virtual ICollection<ChiSoDienNuoc> ChiSoDienNuocs { get; set; } = new List<ChiSoDienNuoc>();

    [InverseProperty("IdCanHoNavigation")]
    public virtual ICollection<DoiTuongNhanThongBao> DoiTuongNhanThongBaos { get; set; } = new List<DoiTuongNhanThongBao>();

    [InverseProperty("IdCanHoNavigation")]
    public virtual ICollection<DonDangKyGuiXe> DonDangKyGuiXes { get; set; } = new List<DonDangKyGuiXe>();

    [InverseProperty("IdCanHoNavigation")]
    public virtual ICollection<HoaDon> HoaDons { get; set; } = new List<HoaDon>();

    [ForeignKey("IdToaNha")]
    [InverseProperty("CanHos")]
    public virtual ToaNha IdToaNhaNavigation { get; set; } = null!;

    [InverseProperty("IdCanHoNavigation")]
    public virtual ICollection<LuotTraLoiKhaoSat> LuotTraLoiKhaoSats { get; set; } = new List<LuotTraLoiKhaoSat>();

    [InverseProperty("IdCanHoNavigation")]
    public virtual ICollection<PhanAnh> PhanAnhs { get; set; } = new List<PhanAnh>();

    [InverseProperty("IdCanHoNavigation")]
    public virtual ICollection<PhuongTien> PhuongTiens { get; set; } = new List<PhuongTien>();

    [InverseProperty("IdCanHoNavigation")]
    public virtual ICollection<HopDong> HopDongs { get; set; } = new List<HopDong>();
}
