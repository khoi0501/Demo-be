using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("NguoiDung")]
public partial class NguoiDung
{
    [Key]
    public int Id { get; set; }

    [StringLength(150)]
    public string HoVaTen { get; set; } = null!;

    [StringLength(20)]
    public string? SoDienThoai { get; set; }

    [StringLength(500)]
    public string? AnhDaiDien { get; set; }

    public byte? GioiTinh { get; set; }

    public DateOnly? NgaySinh { get; set; }

    [StringLength(20)]
    public string? SoCccd { get; set; }

    [StringLength(300)]
    public string? DiaChi { get; set; }

    [StringLength(300)]
    public string? QueQuan { get; set; }

    [StringLength(100)]
    public string? QuocTich { get; set; }

    [StringLength(50)]
    public string? TrangThai { get; set; }

    [StringLength(500)]
    public string? GhiChu { get; set; }

    public DateTime NgayTao { get; set; }

    public DateTime? NgayCapNhat { get; set; }

    [InverseProperty("NguoiDangNavigation")]
    public virtual ICollection<BaiViet> BaiVietNguoiDangNavigations { get; set; } = new List<BaiViet>();

    [InverseProperty("NguoiDuyetNavigation")]
    public virtual ICollection<BaiViet> BaiVietNguoiDuyetNavigations { get; set; } = new List<BaiViet>();

    [InverseProperty("IdNguoiDungNavigation")]
    public virtual ICollection<BinhLuan> BinhLuans { get; set; } = new List<BinhLuan>();

    [InverseProperty("IdNguoiDungNavigation")]
    public virtual ICollection<CanHoCuDan> CanHoCuDans { get; set; } = new List<CanHoCuDan>();

    [InverseProperty("NguoiGhiNhanNavigation")]
    public virtual ICollection<ChiSoDienNuoc> ChiSoDienNuocs { get; set; } = new List<ChiSoDienNuoc>();

    [InverseProperty("IdNguoiDungNavigation")]
    public virtual ICollection<DaXemThongBao> DaXemThongBaos { get; set; } = new List<DaXemThongBao>();

    [InverseProperty("IdNguoiDungNavigation")]
    public virtual ICollection<DoiTuongNhanThongBao> DoiTuongNhanThongBaos { get; set; } = new List<DoiTuongNhanThongBao>();

    [InverseProperty("IdNguoiDungNavigation")]
    public virtual ICollection<DonDangKyGuiXe> DonDangKyGuiXeIdNguoiDungNavigations { get; set; } = new List<DonDangKyGuiXe>();

    [InverseProperty("NguoiXuLyNavigation")]
    public virtual ICollection<DonDangKyGuiXe> DonDangKyGuiXeNguoiXuLyNavigations { get; set; } = new List<DonDangKyGuiXe>();

    [InverseProperty("NguoiTaoNavigation")]
    public virtual ICollection<HoaDon> HoaDons { get; set; } = new List<HoaDon>();

    [InverseProperty("IdNguoiDungNavigation")]
    public virtual ICollection<HopDong> HopDongs { get; set; } = new List<HopDong>();

    [InverseProperty("NguoiTaoNavigation")]
    public virtual ICollection<KhaoSat> KhaoSats { get; set; } = new List<KhaoSat>();

    [InverseProperty("IdNguoiDungNavigation")]
    public virtual ICollection<LichSuXuLyPhanAnh> LichSuXuLyPhanAnhs { get; set; } = new List<LichSuXuLyPhanAnh>();

    [InverseProperty("IdNguoiDungNavigation")]
    public virtual ICollection<LuotTraLoiKhaoSat> LuotTraLoiKhaoSats { get; set; } = new List<LuotTraLoiKhaoSat>();

    [InverseProperty("IdNguoiDungNavigation")]
    public virtual ICollection<LuotTuongTacBaiViet> LuotTuongTacBaiViets { get; set; } = new List<LuotTuongTacBaiViet>();

    [InverseProperty("IdNguoiDungNavigation")]
    public virtual ICollection<NhatKyHeThong> NhatKyHeThongs { get; set; } = new List<NhatKyHeThong>();

    [InverseProperty("IdNguoiDungNavigation")]
    public virtual ICollection<PhanAnh> PhanAnhIdNguoiDungNavigations { get; set; } = new List<PhanAnh>();

    [InverseProperty("NguoiDuocGiaoNavigation")]
    public virtual ICollection<PhanAnh> PhanAnhNguoiDuocGiaoNavigations { get; set; } = new List<PhanAnh>();

    [InverseProperty("IdNguoiDungNavigation")]
    public virtual ICollection<PhuongTien> PhuongTiens { get; set; } = new List<PhuongTien>();

    [InverseProperty("IdNguoiDungNavigation")]
    public virtual TaiKhoan? TaiKhoan { get; set; }

    [InverseProperty("NguoiXacNhanNavigation")]
    public virtual ICollection<ThanhToan> ThanhToans { get; set; } = new List<ThanhToan>();

    [InverseProperty("NguoiTaoNavigation")]
    public virtual ICollection<ThongBao> ThongBaos { get; set; } = new List<ThongBao>();
}
