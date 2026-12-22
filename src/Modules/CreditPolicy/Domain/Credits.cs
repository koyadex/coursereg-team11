using System.Diagnostics.CodeAnalysis;

namespace CourseReg.Modules.CreditPolicy.Domain;

// Value Object bất biến biểu diễn số tín chỉ; khóa constructor để mọi thể hiện luôn thỏa bất biến đầu vào.
public sealed record Credits
{
    private Credits(int value)
    {
        Value = value;
    }

    public int Value { get; }

    public static Credits Zero { get; } = new(0);

    // Dùng cho tổng tín chỉ hiện hành (>= 0), hợp lệ cả khi Sinh viên chưa đăng ký lớp nào trong học kỳ.
    public static Credits Create(int value)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(value);
        return value == 0 ? Zero : new Credits(value);
    }

    // Dùng cho số tín chỉ của lớp học phần yêu cầu hoặc hạn mức (> 0).
    public static Credits CreatePositive(int value)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value);
        return new Credits(value);
    }

    // Phiên bản không ném exception phục vụ tầng Application khi kiểm tra đầu vào >= 0.
    public static bool TryCreate(int value, [NotNullWhen(true)] out Credits? credits)
    {
        if (value < 0)
        {
            credits = null;
            return false;
        }

        credits = value == 0 ? Zero : new Credits(value);
        return true;
    }

    // Phiên bản không ném exception phục vụ tầng Application khi kiểm tra đầu vào > 0.
    public static bool TryCreatePositive(int value, [NotNullWhen(true)] out Credits? credits)
    {
        if (value <= 0)
        {
            credits = null;
            return false;
        }

        credits = new Credits(value);
        return true;
    }

    // Cộng hai số tín chỉ an toàn bằng long để phát hiện tràn số int thay vì quay vòng sang số âm.
    public bool TryAdd(Credits other, [NotNullWhen(true)] out Credits? total)
    {
        ArgumentNullException.ThrowIfNull(other);

        long sum = (long)Value + other.Value;
        if (sum > int.MaxValue)
        {
            total = null;
            return false;
        }

        total = sum == 0 ? Zero : new Credits((int)sum);
        return true;
    }
}
