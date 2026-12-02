using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using PhoneStore.Data; // Đổi theo namespace dự án của bạn

var builder = WebApplication.CreateBuilder(args);

// 1. Đăng ký DbContext (giữ nguyên chuỗi kết nối SQL Server của bạn)
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// 2. Đăng ký Web API Controllers (bỏ Views) & cấu hình JSON không bị lỗi vòng lặp tham chiếu
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler =
            System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
    });

// 3. Cấu hình Cookie Authentication trả về mã lỗi 401/403 thay vì Redirect sang trang HTML cũ
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.HttpOnly = true;
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

// 4. Bắt buộc có 2 dòng này để chạy file .html trong thư mục wwwroot
app.UseDefaultFiles(); // Tự mở wwwroot/index.html khi vào http://localhost:xxxx/
app.UseStaticFiles();  // Cho phép truy cập /Product/Index.html, /Cart/Index.html...

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

// 5. Map các route API (/api/...)
app.MapControllers();

app.Run();
