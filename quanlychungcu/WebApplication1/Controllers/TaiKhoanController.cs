using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using WebApplication1.DTOs.TaiKhoan;
using WebApplication1.Extensions;
using WebApplication1.Models;
using WebApplication1.Services;

namespace WebApplication1.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class TaiKhoanController : ControllerBase
    {
        private readonly QuanLyChungCuContext _context;
        private readonly IConfiguration _config;
        private readonly IEmailService _emailService;
        private readonly ILogger<TaiKhoanController> _logger;

        public TaiKhoanController(QuanLyChungCuContext context, IConfiguration config, IEmailService emailService, ILogger<TaiKhoanController> logger)
        {
            _context = context;
            _config = config;
            _emailService = emailService;
            _logger = logger;
        }

        // 1. Đăng nhập
        [HttpPost("dang-nhap")]
        public async Task<IActionResult> DangNhap([FromBody] DangNhapRequest request)
        {
            try
            {
                var dongHo = System.Diagnostics.Stopwatch.StartNew(); // đo thời gian từng bước để biết chậm ở đâu

                // Kiểm tra tài khoản
                var user = await _context.TaiKhoans
                    .Include(t => t.IdNguoiDungNavigation) // Include để lấy HoVaTen, AnhDaiDien
                    .Include(t => t.IdPhanLoaiNguoiDungNavigation) // Include để lấy TenPhanLoai
                    .FirstOrDefaultAsync(u => u.Email == request.Email);
                var msTruyVan = dongHo.ElapsedMilliseconds;

                if (user == null || !user.TrangThaiHoatDong)
                {
                    return Ok(new { success = false, message = "Tài khoản không tồn tại hoặc đã bị vô hiệu hóa." });
                }

                // Kiểm tra khóa tài khoản
                if (user.ThoiGianKhoaMatKhau != null && user.ThoiGianKhoaMatKhau > VnTime.Now)
                {
                    var conLai = user.ThoiGianKhoaMatKhau.Value - VnTime.Now;
                    return StatusCode(423, new { success = false, message = $"Tài khoản đang bị khóa, vui lòng thử lại sau {conLai.Minutes} phút {conLai.Seconds} giây." });
                }

                // So sánh mật khẩu bằng BCrypt
                // Tham khảo cách xử lý từ quanlycuahangbandogiadung: hỗ trợ cả mật khẩu plain text (chưa hash)
                bool isPasswordCorrect = false;
                var msTruocBcrypt = dongHo.ElapsedMilliseconds;
                try
                {
                    isPasswordCorrect = BCrypt.Net.BCrypt.Verify(request.MatKhau, user.MatKhau);
                }
                catch (BCrypt.Net.SaltParseException)
                {
                    // Mật khẩu trong DB chưa được hash (plain text) — so sánh trực tiếp
                    if (user.MatKhau == request.MatKhau)
                    {
                        isPasswordCorrect = true;
                        // Tự động hash lại và lưu DB để lần sau dùng BCrypt chuẩn
                        user.MatKhau = BCrypt.Net.BCrypt.HashPassword(request.MatKhau);
                    }
                }

                var msBcrypt = dongHo.ElapsedMilliseconds - msTruocBcrypt;

                if (isPasswordCorrect)
                {
                    // Đăng nhập đúng: reset số lần sai
                    user.SoLanNhapSaiMatKhau = 0;
                    user.ThoiGianKhoaMatKhau = null;
                    user.LanDangNhapCuoi = VnTime.Now;
                    var msTruocLuu = dongHo.ElapsedMilliseconds;
                    await _context.SaveChangesAsync();
                    var msLuu = dongHo.ElapsedMilliseconds - msTruocLuu;

                    // Ghi nhật ký đăng nhập hệ thống (chỉ ghi nhận cho tài khoản Quản trị / Ban Quản Lý / Nhân sự, không ghi cư dân)
                    if (RolePermissionHelper.IsStaffOrAdmin(user))
                    {
                        try
                        {
                            _context.NhatKyHeThongs.Add(new NhatKyHeThong
                            {
                                IdNguoiDung = user.IdNguoiDung,
                                HanhDong = "Đăng nhập",
                                TenDoiTuong = "TaiKhoan",
                                IdDoiTuong = user.Id,
                                MoTa = $"Đăng nhập thành công vào hệ thống ({user.Email})",
                                NgayTao = VnTime.Now
                            });
                            await _context.SaveChangesAsync();
                        }
                        catch (Exception exLog)
                        {
                            _logger.LogWarning(exLog, "Không thể ghi nhật ký đăng nhập cho {Email}", user.Email);
                        }
                    }

                    // Sinh JWT token: bình thường 2 tiếng, nếu chọn "Ghi nhớ đăng nhập" thì 7 ngày
                    var thoiHanPhut = request.GhiNho ? 60 * 24 * 7 : 120;
                    var token = GenerateJwtToken(user, thoiHanPhut, "login");

                    _logger.LogInformation(
                        "Đăng nhập {Email}: truy vấn {Q} ms, BCrypt {B} ms, lưu {S} ms, tổng {T} ms",
                        request.Email, msTruyVan, msBcrypt, msLuu, dongHo.ElapsedMilliseconds);

                    // Lấy danh sách quyền hiệu lực của tài khoản:
                    // - Ban Quản Lý (IdPhanLoaiNguoiDung == 3): nắm toàn quyền hệ thống (*)
                    // - Admin (IdPhanLoaiNguoiDung == 1): chỉ quản lý tài khoản & phân quyền (TAI_KHOAN.*)
                    // - Các phân loại nhân sự khác: lấy theo PhanQuyenTaiKhoan
                    var (coToanQuyen, laAdminHeThong, _, permissions) = await _context.LayQuyenHieuLucAsync(user);

                    return Ok(new
                    {
                        success = true,
                        message = "Đăng nhập thành công",
                        data = new
                        {
                            token,
                            hoVaTen = user.IdNguoiDungNavigation?.HoVaTen,
                            anhDaiDien = FileUrlHelper.NormalizeUploadUrl(Request, user.IdNguoiDungNavigation?.AnhDaiDien),
                            isAdmin = laAdminHeThong,
                            coToanQuyen,
                            idPhanLoaiNguoiDung = user.IdPhanLoaiNguoiDung,
                            tenPhanLoai = user.IdPhanLoaiNguoiDungNavigation?.TenPhanLoai,
                            idToaNha = user.IdToaNha,
                            permissions
                        }
                    });
                }
                else
                {
                    // Nhập sai mật khẩu
                    user.SoLanNhapSaiMatKhau++;

                    if (user.SoLanNhapSaiMatKhau >= 5)
                    {
                        user.ThoiGianKhoaMatKhau = VnTime.Now.AddMinutes(15);
                        await _context.SaveChangesAsync();

                        return StatusCode(401, new
                        {
                            success = false,
                            message = "Bạn đã nhập sai mật khẩu quá 5 lần. Tài khoản bị khóa 15 phút."
                        });
                    }
                    else
                    {
                        await _context.SaveChangesAsync();
                        return StatusCode(401, new
                        {
                            success = false,
                            message = $"Email hoặc mật khẩu không chính xác. Bạn còn {5 - user.SoLanNhapSaiMatKhau} lần thử."
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi đăng nhập");
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống." });
            }
        }

        // 2. Quên mật khẩu - Gửi OTP
        [HttpPost("quen-mat-khau/gui-otp")]
        public async Task<IActionResult> GuiOtp([FromBody] GuiOtpRequest request)
        {
            try
            {
                var user = await _context.TaiKhoans.FirstOrDefaultAsync(u => u.Email == request.Email);

                // Không tiết lộ email có tồn tại hay không — luôn trả về cùng thông báo
                if (user == null)
                {
                    return Ok(new { success = true, message = "Nếu email tồn tại trong hệ thống, mã OTP đã được gửi." });
                }

                // Sinh mã OTP 6 số bằng RandomNumberGenerator (an toàn hơn new Random())
                var otpBytes = new byte[4];
                System.Security.Cryptography.RandomNumberGenerator.Fill(otpBytes);
                var otp = (Math.Abs(BitConverter.ToInt32(otpBytes, 0)) % 900000 + 100000).ToString();

                // Reset số lần thử OTP sai về 0 khi gửi OTP mới
                user.EmailCode = otp;
                user.NgayHetHanOtp = VnTime.Now.AddMinutes(5); // OTP có hiệu lực 5 phút
                user.SoLanNhapSaiMatKhau = 0;
                await _context.SaveChangesAsync();

                // Gửi email
                var subject = "Mã OTP Khôi Phục Mật Khẩu - Skyline Residence";
                var body = $"Chào bạn,\n\nMã OTP để khôi phục mật khẩu của bạn là: {otp}\n\nMã này sẽ hết hạn sau 5 phút. Vui lòng không chia sẻ mã này cho bất kỳ ai.\n\nTrân trọng,\nBan Quản Lý Skyline Residence";
                
                await _emailService.SendEmailAsync(user.Email, subject, body);

                return Ok(new { success = true, message = "Nếu email tồn tại trong hệ thống, mã OTP đã được gửi." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi gửi OTP");
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống khi gửi email." });
            }
        }

        // 3. Quên mật khẩu - Xác thực OTP
        [HttpPost("quen-mat-khau/xac-thuc-otp")]
        public async Task<IActionResult> XacThucOtp([FromBody] XacThucOtpRequest request)
        {
            try
            {
                var user = await _context.TaiKhoans.FirstOrDefaultAsync(u => u.Email == request.Email);
                if (user == null)
                {
                    return BadRequest(new { success = false, message = "Thông tin không hợp lệ." });
                }

                if (user.NgayHetHanOtp == null || user.NgayHetHanOtp < VnTime.Now)
                {
                    // Xóa OTP hết hạn
                    user.EmailCode = null;
                    user.SoLanNhapSaiMatKhau = 0;
                    await _context.SaveChangesAsync();
                    return BadRequest(new { success = false, message = "Mã OTP đã hết hạn, vui lòng gửi lại." });
                }

                // Giới hạn 5 lần thử OTP sai — dùng lại cột SoLanNhapSaiMatKhau
                if (user.SoLanNhapSaiMatKhau >= 5)
                {
                    user.EmailCode = null;
                    user.NgayHetHanOtp = null;
                    user.SoLanNhapSaiMatKhau = 0;
                    await _context.SaveChangesAsync();
                    return BadRequest(new { success = false, message = "Bạn đã nhập sai OTP quá 5 lần. Vui lòng yêu cầu gửi lại mã mới." });
                }

                if (user.EmailCode != request.MaOtp)
                {
                    user.SoLanNhapSaiMatKhau++;
                    await _context.SaveChangesAsync();
                    var conLai = 5 - user.SoLanNhapSaiMatKhau;
                    return BadRequest(new { success = false, message = $"Mã OTP không đúng. Bạn còn {conLai} lần thử." });
                }

                // OTP đúng: xóa OTP, reset đếm, cấp JWT tạm thời (5 phút)
                user.EmailCode = null;
                user.NgayHetHanOtp = null;
                user.SoLanNhapSaiMatKhau = 0;
                await _context.SaveChangesAsync();

                var token = GenerateJwtToken(user, 5, "reset-password");

                return Ok(new { success = true, message = "Xác thực OTP thành công.", data = new { token } });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xác thực OTP");
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống." });
            }
        }

        // 4. Quên mật khẩu - Đặt lại mật khẩu
        [HttpPost("quen-mat-khau/dat-lai-mat-khau")]
        public async Task<IActionResult> DatLaiMatKhau([FromBody] DatLaiMatKhauRequest request)
        {
            try
            {
                // Validate token bằng tay
                var handler = new JwtSecurityTokenHandler();
                var key = Encoding.UTF8.GetBytes(_config["Jwt:Key"]!);

                handler.ValidateToken(request.Token, new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(key),
                    ValidateIssuer = true,
                    ValidIssuer = _config["Jwt:Issuer"],
                    ValidateAudience = true,
                    ValidAudience = _config["Jwt:Audience"],
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero
                }, out SecurityToken validatedToken);

                var jwtToken = (JwtSecurityToken)validatedToken;
                
                // Kiểm tra mục đích token
                var purpose = jwtToken.Claims.FirstOrDefault(x => x.Type == "Purpose")?.Value;
                if (purpose != "reset-password")
                {
                    return BadRequest(new { success = false, message = "Token không hợp lệ cho mục đích đổi mật khẩu." });
                }

                var email = jwtToken.Claims.FirstOrDefault(x => x.Type == ClaimTypes.Email)?.Value;
                if (string.IsNullOrEmpty(email))
                {
                    return BadRequest(new { success = false, message = "Token không chứa thông tin email." });
                }

                var user = await _context.TaiKhoans.FirstOrDefaultAsync(u => u.Email == email);
                if (user == null)
                {
                    return NotFound(new { success = false, message = "Không tìm thấy người dùng." });
                }

                // Hash mật khẩu mới và lưu DB
                user.MatKhau = BCrypt.Net.BCrypt.HashPassword(request.MatKhauMoi);
                
                // Reset các trường OTP và số lần sai
                user.EmailCode = null;
                user.NgayHetHanOtp = null;
                user.SoLanNhapSaiMatKhau = 0;
                user.ThoiGianKhoaMatKhau = null;

                await _context.SaveChangesAsync();

                return Ok(new { success = true, message = "Đổi mật khẩu thành công. Bạn có thể đăng nhập bằng mật khẩu mới." });
            }
            catch (SecurityTokenExpiredException)
            {
                return BadRequest(new { success = false, message = "Phiên đổi mật khẩu đã hết hạn. Vui lòng xác thực lại OTP." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi đổi mật khẩu mới");
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống hoặc token không hợp lệ." });
            }
        }

        // Hàm hỗ trợ tạo JWT
        private string GenerateJwtToken(TaiKhoan user, int expireMinutes, string purpose)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Email, user.Email),
                new Claim("TaiKhoanId", user.Id.ToString()),
                new Claim("Purpose", purpose) // Phân biệt token đăng nhập vs token reset mật khẩu
            };

            if (purpose == "login")
            {
                bool isStaffOrAdmin = RolePermissionHelper.IsStaffOrAdmin(user);
                claims.Add(new Claim(ClaimTypes.Role, isStaffOrAdmin ? "Admin" : "User"));
                if (user.IdToaNha.HasValue)
                {
                    claims.Add(new Claim("IdToaNha", user.IdToaNha.Value.ToString()));
                }
            }

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _config["Jwt:Issuer"],
                audience: _config["Jwt:Audience"],
                claims: claims,
                expires: VnTime.Now.AddMinutes(expireMinutes),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
