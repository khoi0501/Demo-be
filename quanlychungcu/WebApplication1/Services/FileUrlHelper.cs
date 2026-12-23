using Microsoft.AspNetCore.Http;

namespace WebApplication1.Services
{
    /// <summary>
    /// Chuẩn hóa đường dẫn tệp tải lên (/uploads/...) sang URL công khai theo host hiện tại.
    /// </summary>
    public static class FileUrlHelper
    {
        public static string? NormalizeUploadUrl(HttpRequest request, string? rawUrl)
        {
            if (string.IsNullOrWhiteSpace(rawUrl)) return rawUrl;

            var trimmed = rawUrl.Trim();
            var uploadsIdx = trimmed.IndexOf("/uploads/", StringComparison.OrdinalIgnoreCase);

            if (uploadsIdx >= 0)
            {
                var relativePath = trimmed[uploadsIdx..];
                if (trimmed.StartsWith("http://localhost", StringComparison.OrdinalIgnoreCase)
                    || trimmed.StartsWith("https://localhost", StringComparison.OrdinalIgnoreCase)
                    || trimmed.StartsWith("http://127.0.0.1", StringComparison.OrdinalIgnoreCase)
                    || trimmed.StartsWith("https://127.0.0.1", StringComparison.OrdinalIgnoreCase)
                    || !trimmed.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                {
                    return $"{GetBaseUrl(request)}{relativePath}";
                }

                return trimmed;
            }

            if (trimmed.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                return trimmed;

            return $"{GetBaseUrl(request)}{(trimmed.StartsWith('/') ? trimmed : "/" + trimmed)}";
        }

        public static string GetBaseUrl(HttpRequest request)
        {
            var proto = request.Headers["X-Forwarded-Proto"].FirstOrDefault();
            var scheme = !string.IsNullOrWhiteSpace(proto)
                ? proto.Split(',')[0].Trim()
                : request.Scheme;
            return $"{scheme}://{request.Host}";
        }
    }
}
