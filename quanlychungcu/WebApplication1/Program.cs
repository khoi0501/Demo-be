using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using WebApplication1.Models;
using WebApplication1.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Configure DbContext
builder.Services.AddDbContext<QuanLyChungCuContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Register EmailService
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddSingleton<IRsaSignatureService, RsaSignatureService>();

// Configure JWT Authentication
var jwtKey = builder.Configuration["Jwt:Key"] ?? throw new Exception("Jwt:Key is missing");
var jwtIssuer = builder.Configuration["Jwt:Issuer"];
var jwtAudience = builder.Configuration["Jwt:Audience"];

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false; // Disable in dev
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = !string.IsNullOrWhiteSpace(jwtIssuer),
        ValidateAudience = !string.IsNullOrWhiteSpace(jwtAudience),
        ValidateIssuerSigningKey = true,
        ValidateLifetime = true,
        ValidIssuer = jwtIssuer,
        ValidAudience = jwtAudience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
        ClockSkew = TimeSpan.Zero
    };
});

// Cấu hình CORS cho phép FE (Vite chạy tại localhost:5173 và domain cấu hình trong AllowedOrigins) gọi vào
var extraOrigins = builder.Configuration.GetSection("AllowedOrigins").Get<string[]>() ?? [];
var allowedOrigins = new[] { "http://localhost:5173", "http://localhost:5174" }
    .Concat(extraOrigins.Where(o => !string.IsNullOrWhiteSpace(o)).Select(o => o.Trim().TrimEnd('/')))
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .ToArray();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins(allowedOrigins)
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();
    });
});

var app = builder.Build();

var forwardedOptions = new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
};
forwardedOptions.KnownNetworks.Clear();
forwardedOptions.KnownProxies.Clear();
app.UseForwardedHeaders(forwardedOptions);

// Tạo thư mục uploads nếu chưa có
var uploadsPath = Path.Combine(app.Environment.ContentRootPath, "uploads", "avatars");
Directory.CreateDirectory(uploadsPath);

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Chỉ redirect HTTPS trong Production, Dev dùng HTTP cho dễ test
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseCors("AllowFrontend"); // Phải đặt trước UseAuthentication

// Serve file tĩnh từ thư mục uploads (kèm header bảo mật chống MIME-sniffing & XSS)
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(
        Path.Combine(app.Environment.ContentRootPath, "uploads")),
    RequestPath = "/uploads",
    OnPrepareResponse = ctx =>
    {
        // Chống MIME-sniffing (chặn trình duyệt tự đoán file ảnh thành script/html)
        ctx.Context.Response.Headers.Append("X-Content-Type-Options", "nosniff");
        // Cách ly file tĩnh tải lên
        ctx.Context.Response.Headers.Append("Content-Security-Policy", "default-src 'none'; style-src 'unsafe-inline'; sandbox");
    }
});

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// Làm nóng khi khởi động: biên dịch sẵn truy vấn đăng nhập của EF Core, mở sẵn kết nối SQL Server, nạp sẵn BCrypt.
// Lỗi ở đây (vd: SQL Server chưa bật) chỉ ghi log, không làm backend dừng.
try
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<QuanLyChungCuContext>();
    await db.TaiKhoans
        .Include(t => t.IdNguoiDungNavigation)
        .FirstOrDefaultAsync(t => t.Email == "warmup@local.test");
    BCrypt.Net.BCrypt.Verify("warmup", BCrypt.Net.BCrypt.HashPassword("warmup", 4));
}
catch (Exception ex)
{
    app.Logger.LogWarning(ex, "Không làm nóng được backend khi khởi động");
}

// Sau khi server đã lắng nghe, tự gọi thử API đăng nhập bằng email không tồn tại (không ghi gì vào database)
// để nạp sẵn cả đường đi của một request: routing, validate, JSON, EF Core, JWT... → lần đăng nhập thật không bị chậm.
app.Lifetime.ApplicationStarted.Register(() =>
{
    _ = Task.Run(async () =>
    {
        try
        {
            var url = (app.Urls.FirstOrDefault(u => u.StartsWith("http://")) ?? app.Urls.First())
                .Replace("0.0.0.0", "localhost").Replace("[::]", "localhost").Replace("+", "localhost").Replace("*", "localhost");
            using var handler = new HttpClientHandler { ServerCertificateCustomValidationCallback = (_, _, _, _) => true };
            using var http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(30) };
            await http.PostAsJsonAsync($"{url}/api/taikhoan/dang-nhap",
                new { email = "warmup@local.test", matKhau = "warmup", ghiNho = false });
        }
        catch (Exception ex)
        {
            app.Logger.LogWarning(ex, "Không làm nóng được API đăng nhập");
        }
    });
});

app.Run();