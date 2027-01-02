namespace CourseReg.Modules.Catalog.Domain.Entities;

// Thực thể kết quả học phần đã Đạt ở các học kỳ trước (dùng để kiểm tra điều kiện tiên quyết).
public sealed class PassedCourse
{
    private PassedCourse()
    {
    }

    private PassedCourse(
        Guid id,
        Guid studentId,
        Guid courseIdentityId,
        Guid termId,
        DateTimeOffset recordedAtUtc)
    {
        Id = id;
        StudentId = studentId;
        CourseIdentityId = courseIdentityId;
        TermId = termId;
        RecordedAtUtc = recordedAtUtc;
    }

    public Guid Id { get; private set; }

    public Guid StudentId { get; private set; }

    public Guid CourseIdentityId { get; private set; }

    public Guid TermId { get; private set; }

    public DateTimeOffset RecordedAtUtc { get; private set; }

    public CourseIdentity? CourseIdentity { get; private set; }

    public static PassedCourse Create(
        Guid studentId,
        Guid courseIdentityId,
        Guid termId,
        DateTimeOffset recordedAtUtc,
        Guid? id = null)
    {
        Guid passedCourseId = id.HasValue ? DomainGuards.EnsureNonEmptyId(id.Value, nameof(id)) : Guid.NewGuid();
        Guid validStudentId = DomainGuards.EnsureNonEmptyId(studentId, nameof(studentId));
        Guid validCourseId = DomainGuards.EnsureNonEmptyId(courseIdentityId, nameof(courseIdentityId));
        Guid validTermId = DomainGuards.EnsureNonEmptyId(termId, nameof(termId));

        return new PassedCourse(passedCourseId, validStudentId, validCourseId, validTermId, DomainGuards.ToUtc(recordedAtUtc));
    }
}
