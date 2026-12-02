using System.Net;
using System.Text.Json;

namespace PhoneStore.Web.Middlewares
{
    public class ExceptionHandlingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ExceptionHandlingMiddleware> _logger;
        private readonly IHostEnvironment _env;

        public ExceptionHandlingMiddleware(
            RequestDelegate next,
            ILogger<ExceptionHandlingMiddleware> logger,
            IHostEnvironment env)
        {
            _next = next;
            _logger = logger;
            _env = env;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Lỗi chưa xử lý tại đường dẫn {Method} {Path} cho người dùng {User}",
                    context.Request.Method,
                    context.Request.Path,
                    context.User?.Identity?.Name ?? "Anonymous");

                await HandleExceptionAsync(context, ex);
            }
        }

        private async Task HandleExceptionAsync(HttpContext context, Exception exception)
        {
            var isApiOrJson = context.Request.Headers["Accept"].ToString().Contains("application/json")
                              || context.Request.Path.StartsWithSegments("/api");

            if (isApiOrJson)
            {
                context.Response.ContentType = "application/json; charset=utf-8";
                context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;

                var response = new
                {
                    success = false,
                    message = "Đã xảy ra lỗi hệ thống trong quá trình xử lý yêu cầu.",
                    detail = _env.IsDevelopment() ? exception.Message : null,
                    traceId = context.TraceIdentifier
                };

                await context.Response.WriteAsync(JsonSerializer.Serialize(response));
                return;
            }

            context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
            context.Response.ContentType = "text/html; charset=utf-8";

            var detailHtml = _env.IsDevelopment()
                ? $"<pre style='background:#f1f5f9;padding:12px;border-radius:8px;overflow:auto;'>{System.Net.WebUtility.HtmlEncode(exception.ToString())}</pre>"
                : "<p>Vui lòng thử lại sau hoặc liên hệ quản trị viên hệ thống.</p>";

            var html = $@"
<!DOCTYPE html>
<html lang='vi'>
<head>
    <meta charset='utf-8' />
    <title>Lỗi hệ thống - PhoneStore</title>
    <link href='https://cdn.jsdelivr.net/npm/bootstrap@5.3.3/dist/css/bootstrap.min.css' rel='stylesheet' />
</head>
<body class='bg-light py-5'>
    <div class='container'>
        <div class='card border-0 shadow-sm rounded-4 p-4'>
            <span class='badge bg-danger mb-2' style='width:fit-content;'>500 - INTERNAL SERVER ERROR</span>
            <h2 class='fw-bold'>Hệ thống gặp sự cố ngoài ý muốn</h2>
            <p class='text-muted'>Mã theo dõi lỗi (TraceId): <code>{context.TraceIdentifier}</code></p>
            {detailHtml}
            <div class='mt-3'>
                <a href='/Product/Index' class='btn btn-primary'>Quay về trang sản phẩm</a>
            </div>
        </div>
    </div>
</body>
</html>";

            await context.Response.WriteAsync(html);
        }
    }
}
