using CourseReg.Contracts.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CourseReg.Web.Pages;

// Trang lỗi chung chỉ hiển thị mã tương quan để hỗ trợ, không làm lộ stack trace hay thông tin nhạy cảm.
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
[IgnoreAntiforgeryToken]
public sealed class ErrorModel : PageModel
{
    private readonly ICorrelationContext _correlationContext;

    public ErrorModel(ICorrelationContext correlationContext)
    {
        _correlationContext = correlationContext;
    }

    public string CorrelationId { get; private set; } = string.Empty;

    // ExceptionHandlerMiddleware giữ nguyên HTTP method gốc khi re-execute /Error nên cần xử lý các method phổ biến.
    public void OnGet() => LoadCorrelationId();

    public void OnPost() => LoadCorrelationId();

    public void OnPut() => LoadCorrelationId();

    public void OnDelete() => LoadCorrelationId();

    public void OnPatch() => LoadCorrelationId();

    public void OnHead() => LoadCorrelationId();

    private void LoadCorrelationId()
    {
        CorrelationId = _correlationContext.CorrelationId;
    }
}
