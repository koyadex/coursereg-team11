namespace CourseReg.Modules.Catalog.Domain.Entities;

// Thực thể quan hệ môn tiên quyết giữa hai CourseIdentity; chặn tự trỏ ngay tại factory method.
public sealed class CoursePrerequisite
{
    private CoursePrerequisite()
    {
    }

    private CoursePrerequisite(Guid id, Guid courseIdentityId, Guid prerequisiteCourseId, DateTimeOffset createdAtUtc)
    {
        Id = id;
        CourseIdentityId = courseIdentityId;
        PrerequisiteCourseId = prerequisiteCourseId;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }

    public Guid CourseIdentityId { get; private set; }

    public Guid PrerequisiteCourseId { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public CourseIdentity? CourseIdentity { get; private set; }

    public CourseIdentity? PrerequisiteCourse { get; private set; }

    public static CoursePrerequisite Create(
        Guid courseIdentityId,
        Guid prerequisiteCourseId,
        DateTimeOffset createdAtUtc,
        Guid? id = null)
    {
        Guid linkId = id.HasValue ? DomainGuards.EnsureNonEmptyId(id.Value, nameof(id)) : Guid.NewGuid();
        Guid validCourseId = DomainGuards.EnsureNonEmptyId(courseIdentityId, nameof(courseIdentityId));
        Guid validPrereqId = DomainGuards.EnsureNonEmptyId(prerequisiteCourseId, nameof(prerequisiteCourseId));

        if (validCourseId == validPrereqId)
        {
            throw new CatalogDomainException(
                CatalogErrorCodes.SelfPrerequisite,
                "A course cannot require itself as a prerequisite.");
        }

        return new CoursePrerequisite(linkId, validCourseId, validPrereqId, DomainGuards.ToUtc(createdAtUtc));
    }
}
