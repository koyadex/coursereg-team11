namespace CourseReg.Modules.Identity.Domain;

// Ngoại lệ biểu diễn vi phạm bất biến nghiệp vụ nội bộ trong tầng Domain của module Identity.
public sealed class IdentityDomainException : InvalidOperationException
{
    public IdentityDomainException(string message)
        : base(message)
    {
    }
}
