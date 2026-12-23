using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebApplication1.Services;

namespace WebApplication1.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Admin")] // Chỉ Admin được upload/xóa avatar — cư dân không tự thay đổi ảnh
    public class UploadController : ControllerBase
    {
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<UploadController> _logger;

        private const long MaxFileSizeBytes = 5 * 1024 * 1024; // 5MB

        public UploadController(IWebHostEnvironment env, ILogger<UploadController> logger)
        {
            _env = env;
            _logger = logger;
        }

        /// <summary>
        /// POST /api/upload/avatar
        /// Upload ảnh đại diện lên server, trả về URL truy cập công khai.
        /// </summary>
        [HttpPost("avatar")]
        public async Task<IActionResult> UploadAvatar(IFormFile file)
        {
            try
            {
                var result = await FileSecurityHelper.LuuFileAnToanAsync(
                    file,
                    _env.ContentRootPath,
                    "avatars",
                    FileSecurityHelper.AllowedImageExtensions,
                    MaxFileSizeBytes);

                if (!result.IsValid)
                    return BadRequest(new { success = false, message = result.ErrorMessage });

                // Tạo URL công khai để FE dùng hiển thị
                var request = HttpContext.Request;
                var baseUrl = $"{request.Scheme}://{request.Host}";
                var fileUrl = $"{baseUrl}{result.RelativeUrl}";

                return Ok(new { success = true, message = "Upload ảnh thành công.", url = fileUrl });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi upload ảnh đại diện");
                return StatusCode(500, new { success = false, message = "Lỗi hệ thống khi upload ảnh." });
            }
        }

        /// <summary>
        /// DELETE /api/upload/avatar?fileName=xxx.jpg
        /// Xóa file ảnh cũ khỏi server (gọi khi Admin cập nhật ảnh mới cho cư dân).
        /// </summary>
        [HttpDelete("avatar")]
        public IActionResult DeleteAvatar([FromQuery] string fileName)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(fileName))
                    return BadRequest(new { success = false, message = "Thiếu tên file." });

                // Chỉ lấy tên file thuần — chặn path traversal attack
                var safeFileName = Path.GetFileName(fileName);

                // Chỉ cho phép xóa file ảnh hợp lệ
                var ext = Path.GetExtension(safeFileName).ToLowerInvariant();
                if (!FileSecurityHelper.AllowedImageExtensions.Contains(ext))
                    return BadRequest(new { success = false, message = "File không hợp lệ." });

                var avatarDir = Path.Combine(_env.ContentRootPath, "uploads", "avatars");
                var filePath = Path.Combine(avatarDir, safeFileName);

                // Đảm bảo đường dẫn nằm trong thư mục avatars (chặn path traversal)
                if (!Path.GetFullPath(filePath).StartsWith(Path.GetFullPath(avatarDir), StringComparison.OrdinalIgnoreCase))
                    return BadRequest(new { success = false, message = "Đường dẫn file không hợp lệ." });

                if (System.IO.File.Exists(filePath))
                    System.IO.File.Delete(filePath);

                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xóa file avatar");
                return StatusCode(500, new { success = false, message = "Lỗi hệ thống khi xóa ảnh." });
            }
        }
    }
}
