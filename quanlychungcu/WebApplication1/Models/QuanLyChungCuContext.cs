using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

public partial class QuanLyChungCuContext : DbContext
{
    public QuanLyChungCuContext()
    {
    }

    public QuanLyChungCuContext(DbContextOptions<QuanLyChungCuContext> options)
        : base(options)
    {
    }

    public virtual DbSet<BaiViet> BaiViets { get; set; }

    public virtual DbSet<BinhLuan> BinhLuans { get; set; }

    public virtual DbSet<CanHo> CanHos { get; set; }

    public virtual DbSet<CanHoCuDan> CanHoCuDans { get; set; }

    public virtual DbSet<CauHoiKhaoSat> CauHoiKhaoSats { get; set; }

    public virtual DbSet<ChiSoDienNuoc> ChiSoDienNuocs { get; set; }

    public virtual DbSet<ChiTietCauTraLoi> ChiTietCauTraLois { get; set; }

    public virtual DbSet<ChiTietHoaDon> ChiTietHoaDons { get; set; }

    public virtual DbSet<ChucNang> ChucNangs { get; set; }

    public virtual DbSet<DaXemThongBao> DaXemThongBaos { get; set; }

    public virtual DbSet<DoiTuongNhanThongBao> DoiTuongNhanThongBaos { get; set; }

    public virtual DbSet<DonDangKyGuiXe> DonDangKyGuiXes { get; set; }

    public virtual DbSet<HanhDong> HanhDongs { get; set; }

    public virtual DbSet<HoaDon> HoaDons { get; set; }

    public virtual DbSet<HopDong> HopDongs { get; set; }

    public virtual DbSet<KhaoSat> KhaoSats { get; set; }

    public virtual DbSet<KhuVucGuiXe> KhuVucGuiXes { get; set; }

    public virtual DbSet<LichSuXuLyPhanAnh> LichSuXuLyPhanAnhs { get; set; }

    public virtual DbSet<LoaiBaiViet> LoaiBaiViets { get; set; }

    public virtual DbSet<LoaiPhanAnh> LoaiPhanAnhs { get; set; }

    public virtual DbSet<LoaiPhi> LoaiPhis { get; set; }

    public virtual DbSet<LoaiPhuongTien> LoaiPhuongTiens { get; set; }

    public virtual DbSet<LoaiThongBao> LoaiThongBaos { get; set; }

    public virtual DbSet<LuaChonCauHoi> LuaChonCauHois { get; set; }

    public virtual DbSet<LuotTraLoiKhaoSat> LuotTraLoiKhaoSats { get; set; }

    public virtual DbSet<LuotTuongTacBaiViet> LuotTuongTacBaiViets { get; set; }

    public virtual DbSet<NguoiDung> NguoiDungs { get; set; }

    public virtual DbSet<NhatKyHeThong> NhatKyHeThongs { get; set; }

    public virtual DbSet<PhanAnh> PhanAnhs { get; set; }

    public virtual DbSet<PhanLoaiNguoiDung> PhanLoaiNguoiDungs { get; set; }

    public virtual DbSet<PhanQuyenChucNang> PhanQuyenChucNangs { get; set; }

    public virtual DbSet<PhanQuyenTaiKhoan> PhanQuyenTaiKhoans { get; set; }

    public virtual DbSet<PhuongTien> PhuongTiens { get; set; }

    public virtual DbSet<TaiKhoan> TaiKhoans { get; set; }

    public virtual DbSet<TepDinhKemBaiViet> TepDinhKemBaiViets { get; set; }

    public virtual DbSet<TepDinhKemPhanAnh> TepDinhKemPhanAnhs { get; set; }

    public virtual DbSet<TepDinhKemThongBao> TepDinhKemThongBaos { get; set; }

    public virtual DbSet<ThanhToan> ThanhToans { get; set; }

    public virtual DbSet<ThongBao> ThongBaos { get; set; }

    public virtual DbSet<ToaNha> ToaNhas { get; set; }

    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<BaiViet>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__BaiViet__3214EC07715A1BD7");

            entity.Property(e => e.NgayTao).HasDefaultValueSql("(sysdatetime())");

            entity.HasOne(d => d.IdLoaiBaiVietNavigation).WithMany(p => p.BaiViets).HasConstraintName("FK__BaiViet__IdLoaiB__2A164134");

            entity.HasOne(d => d.IdToaNhaNavigation).WithMany(p => p.BaiViets)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__BaiViet__IdToaNh__29221CFB");

            entity.HasOne(d => d.NguoiDangNavigation).WithMany(p => p.BaiVietNguoiDangNavigations)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__BaiViet__NguoiDa__2B0A656D");

            entity.HasOne(d => d.NguoiDuyetNavigation).WithMany(p => p.BaiVietNguoiDuyetNavigations).HasConstraintName("FK__BaiViet__NguoiDu__2BFE89A6");
        });

        modelBuilder.Entity<BinhLuan>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__BinhLuan__3214EC073B459398");

            entity.Property(e => e.NgayTao).HasDefaultValueSql("(sysdatetime())");

            entity.HasOne(d => d.IdBaiVietNavigation).WithMany(p => p.BinhLuans)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__BinhLuan__IdBaiV__339FAB6E");

            entity.HasOne(d => d.IdBinhLuanChaNavigation).WithMany(p => p.InverseIdBinhLuanChaNavigation).HasConstraintName("FK__BinhLuan__IdBinh__3493CFA7");

            entity.HasOne(d => d.IdNguoiDungNavigation).WithMany(p => p.BinhLuans)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__BinhLuan__IdNguo__3587F3E0");
        });

        modelBuilder.Entity<CanHo>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__CanHo__3214EC0795F0B4B6");

            entity.Property(e => e.NgayTao).HasDefaultValueSql("(sysdatetime())");

            entity.HasOne(d => d.IdToaNhaNavigation).WithMany(p => p.CanHos)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__CanHo__IdToaNha__4AB81AF0");
        });

        modelBuilder.Entity<CanHoCuDan>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__CanHoCuD__3214EC07CA27BD74");

            entity.Property(e => e.TrangThaiHoatDong).HasDefaultValue(true);

            entity.HasOne(d => d.IdCanHoNavigation).WithMany(p => p.CanHoCuDans)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__CanHoCuDa__IdCan__5070F446");

            entity.HasOne(d => d.IdNguoiDungNavigation).WithMany(p => p.CanHoCuDans)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__CanHoCuDa__IdNgu__5165187F");
        });

        modelBuilder.Entity<CauHoiKhaoSat>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__CauHoiKh__3214EC079836AA83");

            entity.Property(e => e.BatBuocTraLoi).HasDefaultValue(true);
            entity.Property(e => e.ThuTuHienThi).HasDefaultValue(1);

            entity.HasOne(d => d.IdKhaoSatNavigation).WithMany(p => p.CauHoiKhaoSats)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__CauHoiKha__IdKha__10566F31");
        });

        modelBuilder.Entity<ChiSoDienNuoc>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__ChiSoDie__3214EC07F2EFB276");

            entity.Property(e => e.NgayGhiNhan).HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.SoLuongTieuThu).HasComputedColumnSql("([ChiSoMoi]-[ChiSoCu])", true);

            entity.HasOne(d => d.IdCanHoNavigation).WithMany(p => p.ChiSoDienNuocs)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__ChiSoDien__IdCan__65370702");

            entity.HasOne(d => d.IdLoaiPhiNavigation).WithMany(p => p.ChiSoDienNuocs)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__ChiSoDien__IdLoa__662B2B3B");

            entity.HasOne(d => d.NguoiGhiNhanNavigation).WithMany(p => p.ChiSoDienNuocs).HasConstraintName("FK__ChiSoDien__Nguoi__671F4F74");
        });

        modelBuilder.Entity<ChiTietCauTraLoi>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__ChiTietC__3214EC07DA15BD0A");

            entity.HasOne(d => d.IdCauHoiNavigation).WithMany(p => p.ChiTietCauTraLois)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__ChiTietCa__IdCau__1DB06A4F");

            entity.HasOne(d => d.IdLuaChonNavigation).WithMany(p => p.ChiTietCauTraLois).HasConstraintName("FK__ChiTietCa__IdLua__1EA48E88");

            entity.HasOne(d => d.IdLuotTraLoiNavigation).WithMany(p => p.ChiTietCauTraLois)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__ChiTietCa__IdLuo__1CBC4616");
        });

        modelBuilder.Entity<ChiTietHoaDon>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__ChiTietH__3214EC071FC1246B");

            entity.Property(e => e.SoLuong).HasDefaultValue(1m);
            entity.Property(e => e.ThanhTien).HasComputedColumnSql("([SoLuong]*[DonGia])", true);

            entity.HasOne(d => d.IdHoaDonNavigation).WithMany(p => p.ChiTietHoaDons)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__ChiTietHo__IdHoa__76619304");

            entity.HasOne(d => d.IdLoaiPhiNavigation).WithMany(p => p.ChiTietHoaDons)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__ChiTietHo__IdLoa__7755B73D");
        });

        modelBuilder.Entity<ChucNang>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__ChucNang__3214EC07A48050C8");
        });

        modelBuilder.Entity<DaXemThongBao>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__DaXemTho__3214EC077EE191ED");

            entity.Property(e => e.NgayDoc).HasDefaultValueSql("(sysdatetime())");

            entity.HasOne(d => d.IdNguoiDungNavigation).WithMany(p => p.DaXemThongBaos)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__DaXemThon__IdNgu__6B24EA82");

            entity.HasOne(d => d.IdThongBaoNavigation).WithMany(p => p.DaXemThongBaos)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__DaXemThon__IdTho__6A30C649");
        });

        modelBuilder.Entity<DoiTuongNhanThongBao>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__DoiTuong__3214EC07A7F0A695");

            entity.HasOne(d => d.IdCanHoNavigation).WithMany(p => p.DoiTuongNhanThongBaos).HasConstraintName("FK__DoiTuongN__IdCan__619B8048");

            entity.HasOne(d => d.IdNguoiDungNavigation).WithMany(p => p.DoiTuongNhanThongBaos).HasConstraintName("FK__DoiTuongN__IdNgu__628FA481");

            entity.HasOne(d => d.IdThongBaoNavigation).WithMany(p => p.DoiTuongNhanThongBaos)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__DoiTuongN__IdTho__60A75C0F");
        });

        modelBuilder.Entity<DonDangKyGuiXe>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__DonDangK__3214EC0714E2FC89");

            entity.Property(e => e.NgayYeuCau).HasDefaultValueSql("(sysdatetime())");

            entity.HasOne(d => d.IdCanHoNavigation).WithMany(p => p.DonDangKyGuiXes)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__DonDangKy__IdCan__531856C7");

            entity.HasOne(d => d.IdLoaiPhuongTienNavigation).WithMany(p => p.DonDangKyGuiXes)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__DonDangKy__IdLoa__55009F39");

            entity.HasOne(d => d.IdNguoiDungNavigation).WithMany(p => p.DonDangKyGuiXeIdNguoiDungNavigations)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__DonDangKy__IdNgu__540C7B00");

            entity.HasOne(d => d.IdPhuongTienNavigation).WithMany(p => p.DonDangKyGuiXes).HasConstraintName("FK__DonDangKy__IdPhu__56E8E7AB");

            entity.HasOne(d => d.IdKhuVucNavigation).WithMany(p => p.DonDangKyGuiXes).HasConstraintName("FK_DonDangKyGuiXe_KhuVucGuiXe");

            entity.HasOne(d => d.NguoiXuLyNavigation).WithMany(p => p.DonDangKyGuiXeNguoiXuLyNavigations).HasConstraintName("FK__DonDangKy__Nguoi__55F4C372");
        });

        modelBuilder.Entity<HoaDon>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__HoaDon__3214EC07376CB451");

            entity.Property(e => e.NgayTao).HasDefaultValueSql("(sysdatetime())");

            entity.HasOne(d => d.IdCanHoNavigation).WithMany(p => p.HoaDons)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__HoaDon__IdCanHo__70A8B9AE");

            entity.HasOne(d => d.IdToaNhaNavigation).WithMany(p => p.HoaDons)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__HoaDon__IdToaNha__6FB49575");

            entity.HasOne(d => d.NguoiTaoNavigation).WithMany(p => p.HoaDons).HasConstraintName("FK__HoaDon__NguoiTao__719CDDE7");
        });

        modelBuilder.Entity<HopDong>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK_HopDong");

            entity.Property(e => e.NgayTao).HasDefaultValueSql("(sysdatetime())");

            entity.HasOne(d => d.IdCanHoNavigation).WithMany(p => p.HopDongs)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_HopDong_CanHo");

            entity.HasOne(d => d.IdNguoiDungNavigation).WithMany(p => p.HopDongs)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_HopDong_NguoiDung");

            entity.HasOne(d => d.IdCanHoCuDanNavigation).WithMany(p => p.HopDongs)
                .HasConstraintName("FK_HopDong_CanHoCuDan");
        });

        modelBuilder.Entity<KhaoSat>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__KhaoSat__3214EC078B85F0BF");

            entity.Property(e => e.NgayTao).HasDefaultValueSql("(sysdatetime())");

            entity.HasOne(d => d.IdToaNhaNavigation).WithMany(p => p.KhaoSats)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__KhaoSat__IdToaNh__09A971A2");

            entity.HasOne(d => d.NguoiTaoNavigation).WithMany(p => p.KhaoSats)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__KhaoSat__NguoiTa__0A9D95DB");
        });

        modelBuilder.Entity<KhuVucGuiXe>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__KhuVucGu__3214EC077FEF01DD");

            entity.Property(e => e.TrangThaiHoatDong).HasDefaultValue(true);

            entity.HasOne(d => d.IdLoaiPhuongTienNavigation).WithMany(p => p.KhuVucGuiXes).HasConstraintName("FK__KhuVucGui__IdLoa__46B27FE2");

            entity.HasOne(d => d.IdToaNhaNavigation).WithMany(p => p.KhuVucGuiXes)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__KhuVucGui__IdToa__45BE5BA9");
        });

        modelBuilder.Entity<LichSuXuLyPhanAnh>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__LichSuXu__3214EC072ADC4342");

            entity.Property(e => e.NgayTao).HasDefaultValueSql("(sysdatetime())");

            entity.HasOne(d => d.IdNguoiDungNavigation).WithMany(p => p.LichSuXuLyPhanAnhs)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__LichSuXuL__IdNgu__02FC7413");

            entity.HasOne(d => d.IdPhanAnhNavigation).WithMany(p => p.LichSuXuLyPhanAnhs)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__LichSuXuL__IdPha__02084FDA");
        });

        modelBuilder.Entity<LoaiBaiViet>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__LoaiBaiV__3214EC07979DA53C");
        });

        modelBuilder.Entity<LoaiPhanAnh>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__LoaiPhan__3214EC07326FF348");

            entity.Property(e => e.TrangThaiHoatDong).HasDefaultValue(true);
        });

        modelBuilder.Entity<LoaiPhi>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__LoaiPhi__3214EC078234DCAC");

            entity.Property(e => e.LaPhiDinhKy).HasDefaultValue(true);
            entity.Property(e => e.TrangThaiHoatDong).HasDefaultValue(true);

            entity.HasOne(d => d.IdToaNhaNavigation).WithMany(p => p.LoaiPhis).HasConstraintName("FK__LoaiPhi__IdToaNh__5E8A0973");
        });

        modelBuilder.Entity<LoaiPhuongTien>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__LoaiPhuo__3214EC07DBB631A4");

            entity.Property(e => e.TrangThaiHoatDong).HasDefaultValue(true);
        });

        modelBuilder.Entity<LoaiThongBao>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__LoaiThon__3214EC07F2AB5869");

            entity.Property(e => e.TrangThaiHoatDong).HasDefaultValue(true);
        });

        modelBuilder.Entity<LuaChonCauHoi>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__LuaChonC__3214EC07089A8617");

            entity.Property(e => e.ThuTuHienThi).HasDefaultValue(1);

            entity.HasOne(d => d.IdCauHoiNavigation).WithMany(p => p.LuaChonCauHois)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__LuaChonCa__IdCau__14270015");
        });

        modelBuilder.Entity<LuotTraLoiKhaoSat>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__LuotTraL__3214EC0728FA5B44");

            entity.Property(e => e.NgayGui).HasDefaultValueSql("(sysdatetime())");

            entity.HasOne(d => d.IdCanHoNavigation).WithMany(p => p.LuotTraLoiKhaoSats).HasConstraintName("FK__LuotTraLo__IdCan__19DFD96B");

            entity.HasOne(d => d.IdKhaoSatNavigation).WithMany(p => p.LuotTraLoiKhaoSats)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__LuotTraLo__IdKha__17F790F9");

            entity.HasOne(d => d.IdNguoiDungNavigation).WithMany(p => p.LuotTraLoiKhaoSats).HasConstraintName("FK__LuotTraLo__IdNgu__18EBB532");
        });

        modelBuilder.Entity<LuotTuongTacBaiViet>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__LuotTuon__3214EC0723B6C63B");

            entity.Property(e => e.NgayTao).HasDefaultValueSql("(sysdatetime())");

            entity.HasOne(d => d.IdBaiVietNavigation).WithMany(p => p.LuotTuongTacBaiViets)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__LuotTuong__IdBai__3B40CD36");

            entity.HasOne(d => d.IdNguoiDungNavigation).WithMany(p => p.LuotTuongTacBaiViets)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__LuotTuong__IdNgu__3C34F16F");
        });

        modelBuilder.Entity<NguoiDung>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__NguoiDun__3214EC07670E904C");

            entity.Property(e => e.NgayTao).HasDefaultValueSql("(sysdatetime())");
        });

        modelBuilder.Entity<NhatKyHeThong>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__NhatKyHe__3214EC07B2F435DB");

            entity.Property(e => e.NgayTao).HasDefaultValueSql("(sysdatetime())");

            entity.HasOne(d => d.IdNguoiDungNavigation).WithMany(p => p.NhatKyHeThongs)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__NhatKyHeT__IdNgu__44FF419A");
        });

        modelBuilder.Entity<PhanAnh>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__PhanAnh__3214EC0789384096");

            entity.Property(e => e.NgayTao).HasDefaultValueSql("(sysdatetime())");

            entity.HasOne(d => d.IdCanHoNavigation).WithMany(p => p.PhanAnhs).HasConstraintName("FK__PhanAnh__IdCanHo__76969D2E");

            entity.HasOne(d => d.IdLoaiPhanAnhNavigation).WithMany(p => p.PhanAnhs).HasConstraintName("FK__PhanAnh__IdLoaiP__787EE5A0");

            entity.HasOne(d => d.IdNguoiDungNavigation).WithMany(p => p.PhanAnhIdNguoiDungNavigations)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__PhanAnh__IdNguoi__778AC167");

            entity.HasOne(d => d.IdToaNhaNavigation).WithMany(p => p.PhanAnhs)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__PhanAnh__IdToaNh__75A278F5");

            entity.HasOne(d => d.NguoiDuocGiaoNavigation).WithMany(p => p.PhanAnhNguoiDuocGiaoNavigations).HasConstraintName("FK__PhanAnh__NguoiDu__797309D9");
        });

        modelBuilder.Entity<PhanLoaiNguoiDung>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__PhanLoai__3214EC070E12DC8B");
        });

        modelBuilder.Entity<PhanQuyenChucNang>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__PhanQuye__3214EC07696D13F7");

            entity.HasOne(d => d.IdChucNangNavigation).WithMany(p => p.PhanQuyenChucNangs)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__PhanQuyen__IdChu__412EB0B6");

            entity.HasOne(d => d.IdTaiKhoanNavigation).WithMany(p => p.PhanQuyenChucNangs)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__PhanQuyen__IdTai__403A8C7D");
        });

        modelBuilder.Entity<HanhDong>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasOne(d => d.IdChucNangNavigation).WithMany(p => p.HanhDongs)
                .HasForeignKey(d => d.IdChucNang)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_HanhDong_ChucNang");
        });

        modelBuilder.Entity<PhanQuyenTaiKhoan>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasOne(d => d.IdTaiKhoanNavigation).WithMany(p => p.PhanQuyenTaiKhoans)
                .HasForeignKey(d => d.IdTaiKhoan)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_PhanQuyenTaiKhoan_TaiKhoan");

            entity.HasOne(d => d.IdHanhDongNavigation).WithMany(p => p.PhanQuyenTaiKhoans)
                .HasForeignKey(d => d.IdHanhDong)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_PhanQuyenTaiKhoan_HanhDong");
        });

        modelBuilder.Entity<PhuongTien>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__PhuongTi__3214EC07289BB389");

            entity.Property(e => e.NgayDangKy).HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.TrangThai).HasDefaultValue((byte)1);

            entity.HasOne(d => d.IdCanHoNavigation).WithMany(p => p.PhuongTiens)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__PhuongTie__IdCan__4C6B5938");

            entity.HasOne(d => d.IdLoaiPhuongTienNavigation).WithMany(p => p.PhuongTiens)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__PhuongTie__IdLoa__4E53A1AA");

            entity.HasOne(d => d.IdNguoiDungNavigation).WithMany(p => p.PhuongTiens).HasConstraintName("FK__PhuongTie__IdNgu__4D5F7D71");

            entity.HasOne(d => d.IdKhuVucNavigation).WithMany(p => p.PhuongTiens).HasConstraintName("FK_PhuongTien_KhuVucGuiXe");
        });

        modelBuilder.Entity<TaiKhoan>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__TaiKhoan__3214EC07E0753EBA");

            entity.Property(e => e.NgayTao).HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.TrangThaiHoatDong).HasDefaultValue(true);

            entity.HasOne(d => d.IdNguoiDungNavigation).WithOne(p => p.TaiKhoan)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__TaiKhoan__IdNguo__33D4B598");

            entity.HasOne(d => d.IdPhanLoaiNguoiDungNavigation).WithMany(p => p.TaiKhoans).HasConstraintName("FK__TaiKhoan__IdPhan__34C8D9D1");

            entity.HasOne(d => d.IdToaNhaNavigation).WithMany(p => p.TaiKhoans).HasConstraintName("FK__TaiKhoan__IdToaN__35BCFE0A");
        });

        modelBuilder.Entity<TepDinhKemBaiViet>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__TepDinhK__3214EC07DB488C46");

            entity.HasOne(d => d.IdBaiVietNavigation).WithMany(p => p.TepDinhKemBaiViets)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__TepDinhKe__IdBai__2EDAF651");
        });

        modelBuilder.Entity<TepDinhKemPhanAnh>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__TepDinhK__3214EC0745A32816");

            entity.Property(e => e.NgayTaiLen).HasDefaultValueSql("(sysdatetime())");

            entity.HasOne(d => d.IdPhanAnhNavigation).WithMany(p => p.TepDinhKemPhanAnhs)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__TepDinhKe__IdPha__7D439ABD");
        });

        modelBuilder.Entity<TepDinhKemThongBao>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__TepDinhK__3214EC07AC076DBF");

            entity.HasOne(d => d.IdThongBaoNavigation).WithMany(p => p.TepDinhKemThongBaos)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__TepDinhKe__IdTho__656C112C");
        });

        modelBuilder.Entity<ThanhToan>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__ThanhToa__3214EC076696A6DB");

            entity.Property(e => e.NgayThanhToan).HasDefaultValueSql("(sysdatetime())");

            entity.HasOne(d => d.IdHoaDonNavigation).WithMany(p => p.ThanhToans)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__ThanhToan__IdHoa__7E02B4CC");

            entity.HasOne(d => d.NguoiXacNhanNavigation).WithMany(p => p.ThanhToans).HasConstraintName("FK__ThanhToan__Nguoi__7EF6D905");
        });

        modelBuilder.Entity<ThongBao>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__ThongBao__3214EC07A8B048C1");

            entity.Property(e => e.NgayTao).HasDefaultValueSql("(sysdatetime())");

            entity.HasOne(d => d.IdLoaiThongBaoNavigation).WithMany(p => p.ThongBaos).HasConstraintName("FK__ThongBao__IdLoai__5CD6CB2B");

            entity.HasOne(d => d.IdToaNhaNavigation).WithMany(p => p.ThongBaos)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__ThongBao__IdToaN__5BE2A6F2");

            entity.HasOne(d => d.NguoiTaoNavigation).WithMany(p => p.ThongBaos)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__ThongBao__NguoiT__5DCAEF64");
        });

        modelBuilder.Entity<ToaNha>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__ToaNha__3214EC07341DF7F3");

            entity.Property(e => e.NgayTao).HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.TrangThaiHoatDong).HasDefaultValue(true);
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
