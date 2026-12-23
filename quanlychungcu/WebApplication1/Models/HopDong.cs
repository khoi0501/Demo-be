using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("HopDong")]
public partial class HopDong
{
    [Key]
    public int Id { get; set; }

    [StringLength(50)]
    public string MaHopDong { get; set; } = null!;

    public int IdCanHo { get; set; }

    public int IdNguoiDung { get; set; }

    public int? IdCanHoCuDan { get; set; }

    public byte LoaiHopDong { get; set; } // 0: Mua ban, 1: Thue

    [NotMapped]
    public string TenLoaiHopDong => LoaiHopDong == 0 ? "Hợp đồng mua bán căn hộ" : "Hợp đồng thuê căn hộ";

    [StringLength(250)]
    public string TieuDe { get; set; } = null!;

    [Column(TypeName = "decimal(18, 2)")]
    public decimal GiaTri { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal? TienDatCoc { get; set; }

    public int ChuKyThanhToan { get; set; }

    public DateOnly NgayHieuLuc { get; set; }

    public DateOnly? NgayHetHan { get; set; }

    public byte TrangThai { get; set; } // 0: Chua ky, 1: Da ky, 2: Da thanh ly

    public DateTime? NgayKy { get; set; }

    public string? ChuKyAnh { get; set; }

    public string? ChuKySoRsa { get; set; }

    [StringLength(128)]
    public string? HashHopDong { get; set; }

    [StringLength(100)]
    public string? MaXacThuc { get; set; }

    public string? DieuKhoan { get; set; }

    [StringLength(500)]
    public string? GhiChu { get; set; }

    public DateTime NgayTao { get; set; }

    public DateTime? NgayCapNhat { get; set; }

    public int? NguoiTao { get; set; }

    [ForeignKey("IdCanHo")]
    [InverseProperty("HopDongs")]
    public virtual CanHo IdCanHoNavigation { get; set; } = null!;

    [ForeignKey("IdNguoiDung")]
    [InverseProperty("HopDongs")]
    public virtual NguoiDung IdNguoiDungNavigation { get; set; } = null!;

    [ForeignKey("IdCanHoCuDan")]
    [InverseProperty("HopDongs")]
    public virtual CanHoCuDan? IdCanHoCuDanNavigation { get; set; }
}
