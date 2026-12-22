namespace CourseReg.Contracts.Common;

// Ngữ cảnh lưu mã tương quan của từng yêu cầu phục vụ log có cấu trúc và đối soát lỗi.
public interface ICorrelationContext
{
    string CorrelationId { get; }
}
