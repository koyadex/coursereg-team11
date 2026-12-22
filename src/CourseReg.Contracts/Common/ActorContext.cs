namespace CourseReg.Contracts.Common;

// Vai trò người thao tác được xác định theo baseline DOC-BA-001 v1.10.
public enum ActorRole
{
    Student = 1,
    FacultyAdmin = 2,
    SystemAdmin = 3
}

// Ngữ cảnh người thao tác hiện hành do máy chủ xác minh; bảo vệ bất biến theo vai trò qua factory method.
public sealed record ActorContext
{
    private ActorContext(Guid userId, Guid sessionId, ActorRole role, Guid? facultyId, string correlationId)
    {
        UserId = userId;
        SessionId = sessionId;
        Role = role;
        FacultyId = facultyId;
        CorrelationId = correlationId;
    }

    public Guid UserId { get; }

    public Guid SessionId { get; }

    public ActorRole Role { get; }

    public Guid? FacultyId { get; }

    public string CorrelationId { get; }

    public static ActorContext Create(
        Guid userId,
        Guid sessionId,
        ActorRole role,
        Guid? facultyId,
        string correlationId)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("User ID cannot be empty.", nameof(userId));
        }

        if (sessionId == Guid.Empty)
        {
            throw new ArgumentException("Session ID cannot be empty.", nameof(sessionId));
        }

        if (!Enum.IsDefined(role))
        {
            throw new ArgumentOutOfRangeException(nameof(role), role, "Unsupported actor role.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(correlationId);

        // Kiểm tra ràng buộc phạm vi Khoa theo đúng từng vai trò.
        switch (role)
        {
            case ActorRole.FacultyAdmin when facultyId is null || facultyId == Guid.Empty:
                throw new ArgumentException("Faculty admin must have a valid faculty ID.", nameof(facultyId));
            case ActorRole.SystemAdmin when facultyId is not null:
                throw new ArgumentException("System admin cannot be scoped to a single faculty.", nameof(facultyId));
            case ActorRole.Student when facultyId == Guid.Empty:
                throw new ArgumentException("Faculty ID cannot be empty when specified.", nameof(facultyId));
        }

        return new ActorContext(userId, sessionId, role, facultyId, correlationId.Trim());
    }
}
