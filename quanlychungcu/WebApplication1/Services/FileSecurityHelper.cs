using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;

namespace WebApplication1.Services
{
    public class FileValidationResult
    {
        public bool IsValid { get; set; }
        public string? ErrorMessage { get; set; }
        public string? SafeFileName { get; set; }
        public string? RelativeUrl { get; set; }
        public string? PhysicalPath { get; set; }

        public static FileValidationResult Success(string safeFileName, string relativeUrl, string physicalPath) => new()
        {
            IsValid = true,
            SafeFileName = safeFileName,
            RelativeUrl = relativeUrl,
            PhysicalPath = physicalPath
        };

        public static FileValidationResult Fail(string errorMessage) => new()
        {
            IsValid = false,
            ErrorMessage = errorMessage
        };
    }

    /// <summary>
    /// Helper bảo mật toàn diện cho tệp tin tải lên:
    /// 1. Kiểm tra đuôi file hợp lệ & cấm tuyệt đối đuôi thực thi/mã độc
    /// 2. Chống Path Traversal, Null Byte, Double Extension (vd: shell.php.jpg)
    /// 3. Soi Magic Bytes nhị phân (chống đổi đuôi file virus exe/dll/sh thành ảnh)
    /// 4. Quét mã độc script nhúng trong header (chống web shell <?php, <script...)
    /// 5. Đổi tên file ngẫu nhiên bằng GUID để chống ghi đè và ẩn danh tệp trên server
    /// </summary>
    public static class FileSecurityHelper
    {
        public static readonly string[] AllowedImageExtensions = [".jpg", ".jpeg", ".png", ".webp"];
        public static readonly string[] AllowedDocumentExtensions = [".jpg", ".jpeg", ".png", ".webp", ".pdf"];
        public static readonly string[] AllowedOfficeAndMediaExtensions =
            [".jpg", ".jpeg", ".png", ".webp", ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx", ".txt"];

        // Danh sách đuôi file nguy hiểm tuyệt đối không được xuất hiện ở bất kỳ phần nào của tên file
        private static readonly HashSet<string> DangerousExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".exe", ".bat", ".cmd", ".sh", ".bash", ".php", ".phtml", ".php3", ".php4", ".php5", ".phps",
            ".asp", ".aspx", ".ashx", ".asmx", ".jsp", ".jspx", ".cgi", ".pl", ".py", ".rb", ".vbs", ".ps1",
            ".jar", ".war", ".scr", ".com", ".hta", ".cpl", ".msc", ".msi", ".dll", ".so", ".dylib", ".wsf", ".reg"
        };

        // Các từ khóa script nguy hiểm không được xuất hiện trong header file ảnh/pdf
        private static readonly string[] DangerousPayloadKeywords =
        [
            "<?php",
            "<?=",
            "<script",
            "javascript:",
            "eval(",
            "base64_decode(",
            "system(",
            "passthru(",
            "shell_exec(",
            "/bin/sh",
            "/bin/bash"
        ];

        /// <summary>
        /// Kiểm tra và lưu file an toàn vào thư mục chỉ định.
        /// </summary>
        public static async Task<FileValidationResult> LuuFileAnToanAsync(
            IFormFile? file,
            string contentRootPath,
            string subFolder,
            string[] allowedExtensions,
            long maxBytes = 5 * 1024 * 1024)
        {
            // 1. Kiểm tra file tồn tại
            if (file == null || file.Length == 0)
                return FileValidationResult.Fail("Vui lòng chọn tệp tin hợp lệ.");

            if (file.Length > maxBytes)
            {
                var maxMb = maxBytes / (1024 * 1024);
                return FileValidationResult.Fail($"Dung lượng tệp vượt quá mức cho phép (tối đa {maxMb}MB).");
            }

            var originalFileName = file.FileName ?? string.Empty;

            // 2. Chống Path Traversal và Null byte
            if (originalFileName.Contains('\0') ||
                originalFileName.Contains("..") ||
                originalFileName.Contains('/') ||
                originalFileName.Contains('\\'))
            {
                return FileValidationResult.Fail("Tên tệp tin không an toàn (chứa ký tự đường dẫn không hợp lệ).");
            }

            var ext = Path.GetExtension(originalFileName).ToLowerInvariant();
            if (string.IsNullOrEmpty(ext) || !allowedExtensions.Contains(ext))
            {
                var allowedList = string.Join(", ", allowedExtensions.Select(e => e.TrimStart('.').ToUpper()));
                return FileValidationResult.Fail($"Định dạng tệp không được hỗ trợ. Chỉ chấp nhận: {allowedList}.");
            }

            // 3. Chống Double Extension (vd: shell.php.jpg, backdoor.exe.png)
            var nameParts = originalFileName.Split('.');
            if (nameParts.Length > 2)
            {
                for (int i = 1; i < nameParts.Length - 1; i++)
                {
                    var midExt = "." + nameParts[i].ToLowerInvariant();
                    if (DangerousExtensions.Contains(midExt))
                    {
                        return FileValidationResult.Fail("Phát hiện tên tệp chứa đuôi file thực thi nguy hiểm.");
                    }
                }
            }

            // 4. Đọc Magic Bytes & Quét nội dung header nhị phân
            const int headerSampleSize = 512;
            var headerBytes = new byte[Math.Min(headerSampleSize, file.Length)];

            using (var stream = file.OpenReadStream())
            {
                var bytesRead = await stream.ReadAsync(headerBytes, 0, headerBytes.Length);
                if (bytesRead < 4)
                {
                    return FileValidationResult.Fail("Nội dung tệp bị lỗi hoặc không đầy đủ.");
                }

                // 4.1 Chặn ngay các chữ ký file thực thi / mã độc đã biết:
                // "MZ" (0x4D, 0x5A) -> Windows EXE / DLL
                if (headerBytes[0] == 0x4D && headerBytes[1] == 0x5A)
                {
                    return FileValidationResult.Fail("Phát hiện tệp tin là chương trình thực thi (EXE/DLL) giả mạo ảnh.");
                }

                // "\x7fELF" (0x7F, 0x45, 0x4C, 0x46) -> Linux Binary
                if (headerBytes[0] == 0x7F && headerBytes[1] == 0x45 && headerBytes[2] == 0x4C && headerBytes[3] == 0x46)
                {
                    return FileValidationResult.Fail("Phát hiện tệp tin nhị phân Linux giả mạo ảnh.");
                }

                // 4.2 Kiểm tra chữ ký Magic Bytes đúng với đuôi file khai báo:
                bool magicMatch = false;

                if (ext is ".jpg" or ".jpeg")
                {
                    // JPEG bắt đầu bằng FF D8 FF
                    magicMatch = bytesRead >= 3 &&
                                 headerBytes[0] == 0xFF &&
                                 headerBytes[1] == 0xD8 &&
                                 headerBytes[2] == 0xFF;
                }
                else if (ext == ".png")
                {
                    // PNG bắt đầu bằng 89 50 4E 47 0D 0A 1A 0A
                    magicMatch = bytesRead >= 8 &&
                                 headerBytes[0] == 0x89 &&
                                 headerBytes[1] == 0x50 &&
                                 headerBytes[2] == 0x4E &&
                                 headerBytes[3] == 0x47 &&
                                 headerBytes[4] == 0x0D &&
                                 headerBytes[5] == 0x0A &&
                                 headerBytes[6] == 0x1A &&
                                 headerBytes[7] == 0x0A;
                }
                else if (ext == ".webp")
                {
                    // WebP bắt đầu bằng RIFF (0-3) và WEBP (8-11)
                    magicMatch = bytesRead >= 12 &&
                                 headerBytes[0] == 0x52 && headerBytes[1] == 0x49 && headerBytes[2] == 0x46 && headerBytes[3] == 0x46 && // RIFF
                                 headerBytes[8] == 0x57 && headerBytes[9] == 0x45 && headerBytes[10] == 0x42 && headerBytes[11] == 0x50; // WEBP
                }
                else if (ext == ".pdf")
                {
                    // PDF bắt đầu bằng %PDF (0x25, 0x50, 0x44, 0x46)
                    magicMatch = bytesRead >= 4 &&
                                 headerBytes[0] == 0x25 &&
                                 headerBytes[1] == 0x50 &&
                                 headerBytes[2] == 0x44 &&
                                 headerBytes[3] == 0x46;
                }
                else if (ext is ".docx" or ".xlsx" or ".pptx")
                {
                    // Office Open XML (ZIP archive) bắt đầu bằng PK.. (0x50, 0x4B, 0x03, 0x04)
                    magicMatch = bytesRead >= 4 &&
                                 headerBytes[0] == 0x50 &&
                                 headerBytes[1] == 0x4B &&
                                 (headerBytes[2] == 0x03 || headerBytes[2] == 0x05 || headerBytes[2] == 0x07) &&
                                 (headerBytes[3] == 0x04 || headerBytes[3] == 0x06 || headerBytes[3] == 0x08);
                }
                else if (ext is ".doc" or ".xls" or ".ppt")
                {
                    // Office nhị phân cũ (OLE Compound File) bắt đầu bằng D0 CF 11 E0 A1 B1 1A E1
                    magicMatch = bytesRead >= 8 &&
                                 headerBytes[0] == 0xD0 && headerBytes[1] == 0xCF &&
                                 headerBytes[2] == 0x11 && headerBytes[3] == 0xE0 &&
                                 headerBytes[4] == 0xA1 && headerBytes[5] == 0xB1 &&
                                 headerBytes[6] == 0x1A && headerBytes[7] == 0xE1;
                }
                else if (ext == ".txt")
                {
                    // Plain text: không được chứa ký tự null và không phải mã nhị phân
                    magicMatch = bytesRead > 0 && !headerBytes.Take(bytesRead).Contains((byte)0);
                }

                if (!magicMatch)
                {
                    return FileValidationResult.Fail("Nội dung tệp không khớp với định dạng ảnh hoặc tài liệu thực sự.");
                }

                // 4.3 Quét kiểm tra script nhúng độc hại trong header (chống Web shell chèn trong EXIF / Comment header)
                var headerText = Encoding.ASCII.GetString(headerBytes).ToLowerInvariant();
                foreach (var keyword in DangerousPayloadKeywords)
                {
                    if (headerText.Contains(keyword))
                    {
                        return FileValidationResult.Fail("Phát hiện mã script độc hại được nhúng trong tệp.");
                    }
                }
            }

            // 5. Lưu tệp an toàn với tên ngẫu nhiên GUID
            var safeFolder = Path.Combine(contentRootPath, "uploads", subFolder);
            Directory.CreateDirectory(safeFolder);

            var safeFileName = $"{Guid.NewGuid():N}{ext}";
            var physicalPath = Path.Combine(safeFolder, safeFileName);

            await using (var outputStream = new FileStream(physicalPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                await file.CopyToAsync(outputStream);
            }

            var relativeUrl = $"/uploads/{subFolder}/{safeFileName}";
            return FileValidationResult.Success(safeFileName, relativeUrl, physicalPath);
        }

        /// <summary>
        /// Xóa an toàn tệp tin vật lý trên ổ cứng dựa theo URL tương đối (vd: /uploads/phuongtien/xyz.jpg).
        /// Tự động chặn Path Traversal và bỏ qua nếu file không tồn tại.
        /// </summary>
        public static bool XoaFileVatLy(string? relativeUrl, string contentRootPath)
        {
            if (string.IsNullOrWhiteSpace(relativeUrl)) return false;
            try
            {
                // Bỏ query string nếu có
                var cleanRelative = relativeUrl.Split('?')[0].TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
                var fullPath = Path.Combine(contentRootPath, cleanRelative);

                // Đảm bảo đường dẫn nằm trong ContentRootPath (chống Path Traversal)
                var rootFull = Path.GetFullPath(contentRootPath);
                var targetFull = Path.GetFullPath(fullPath);
                if (!targetFull.StartsWith(rootFull, StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }

                if (File.Exists(targetFull))
                {
                    File.Delete(targetFull);
                    return true;
                }
            }
            catch
            {
                // Bỏ qua lỗi nếu file bị lock hoặc không có quyền xóa
            }
            return false;
        }
    }
}
