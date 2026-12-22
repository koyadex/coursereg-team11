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

    public void OnGet()
    {
        CorrelationId = _correlationContext.CorrelationId;
    }
}
