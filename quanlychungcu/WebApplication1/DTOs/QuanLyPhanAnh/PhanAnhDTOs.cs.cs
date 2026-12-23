namespace WebApplication1.DTOs.QuanLyPhanAnh
{
    public class TepDinhKemPhanAnhDTO
    {
        public string Id { get; set; } = null!;
        public string Name { get; set; } = null!;
        public string Url { get; set; } = null!;
        public long Size { get; set; }
        public string Type { get; set; } = "";
    }

    public class TrangThaiPhanAnhDTO
    {
        public int Status { get; set; }
        public string Note { get; set; } = "";
        public string Person { get; set; } = "";
        public DateTime Date { get; set; }
    }

    public class GhiChuPhanAnhDTO
    {
        public string Id { get; set; } = null!;
        public string Content { get; set; } = "";
        public string Author { get; set; } = "";
        public string AuthorId { get; set; } = "";
        public DateTime CreatedAt { get; set; }
    }

    public class PhanAnhDTO
    {
        public string Id { get; set; } = null!;
        public string Code { get; set; } = null!;
        public string Category { get; set; } = "";
        public string Title { get; set; } = null!;
        public string Content { get; set; } = null!;
        public string Location { get; set; } = "";
        public int Status { get; set; }
        public List<TepDinhKemPhanAnhDTO> Images { get; set; } = new();
        public List<TepDinhKemPhanAnhDTO> Attachments { get; set; } = new();
        public List<TrangThaiPhanAnhDTO> StatusHistory { get; set; } = new();
        public List<GhiChuPhanAnhDTO> AdminNotes { get; set; } = new();
        public bool Pinned { get; set; }
        public string ResidentId { get; set; } = null!;
        public string ResidentName { get; set; } = "";
        public string ResidentApartment { get; set; } = "";
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
    }

    // Form multipart/form-data khi cư dân tạo phản ánh
    public class TaoPhanAnhForm
    {
        public string? Category { get; set; }
        public string? Title { get; set; }
        public string? Content { get; set; }
        public string? Location { get; set; }
        public List<IFormFile>? Images { get; set; }
        public List<IFormFile>? Attachments { get; set; }
    }

    public class DoiTrangThaiPhanAnhRequest
    {
        public int Status { get; set; }
        public string? Note { get; set; }
    }

    public class GhiChuPhanAnhRequest
    {
        public string? Content { get; set; }
    }
}