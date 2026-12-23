using System.ComponentModel.DataAnnotations;

namespace WebApplication1.DTOs.TaiKhoan
{
    public class DangNhapRequest
    {
        [Required(ErrorMessage = "Email là bắt buộc.")]
        [EmailAddress(ErrorMessage = "Email không đúng định dạng.")]
        public string Email { get; set; } = null!;

        [Required(ErrorMessage = "Mật khẩu là bắt buộc.")]
        public string MatKhau { get; set; } = null!;

        /// <summary>Ghi nhớ đăng nhập: true thì token sống lâu hơn (7 ngày), false là 2 giờ.</summary>
        public bool GhiNho { get; set; }
    }

    public class GuiOtpRequest
    {
        [Required(ErrorMessage = "Email là bắt buộc.")]
        [EmailAddress(ErrorMessage = "Email không đúng định dạng.")]
        public string Email { get; set; } = null!;
    }

    public class XacThucOtpRequest
    {
        [Required(ErrorMessage = "Email là bắt buộc.")]
        [EmailAddress(ErrorMessage = "Email không đúng định dạng.")]
        public string Email { get; set; } = null!;

        [Required(ErrorMessage = "Mã OTP là bắt buộc.")]
        [StringLength(6, MinimumLength = 6, ErrorMessage = "Mã OTP phải gồm 6 chữ số.")]
        public string MaOtp { get; set; } = null!;
    }

    public class DatLaiMatKhauRequest
    {
        [Required(ErrorMessage = "Token là bắt buộc.")]
        public string Token { get; set; } = null!;

        [Required(ErrorMessage = "Mật khẩu mới là bắt buộc.")]
        [MinLength(8, ErrorMessage = "Mật khẩu phải có ít nhất 8 ký tự.")]
        public string MatKhauMoi { get; set; } = null!;
    }
}
