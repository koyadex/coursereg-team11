using CourseReg.Contracts.Identity;
using CourseReg.Modules.Identity.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CourseReg.Modules.Identity.Infrastructure.Persistence.Configurations;

// Cấu hình bảng student_account; không tạo FK sang Catalog (chỉ lưu Guid Khoa/Ngành/Khóa độc lập).
internal sealed class StudentAccountConfiguration : IEntityTypeConfiguration<StudentAccount>
{
    public void Configure(EntityTypeBuilder<StudentAccount> builder)
    {
        builder.ToTable("student_account", table =>
        {
            table.HasCheckConstraint(
                "CK_student_account_student_code_not_blank",
                "btrim(student_code) <> ''");
        });

        builder.HasKey(x => x.Id).HasName("PK_student_account");

        builder.Property(x => x.Id)
            .HasColumnName("student_id");

        builder.Property(x => x.StudentCode)
            .HasColumnName("student_code")
            .HasMaxLength(IdentityConstants.LoginIdMaxLength)
            .IsRequired();

        builder.Property(x => x.FacultyId)
            .HasColumnName("faculty_id")
            .IsRequired();

        builder.Property(x => x.MajorId)
            .HasColumnName("major_id")
            .IsRequired();

        builder.Property(x => x.CohortId)
            .HasColumnName("cohort_id")
            .IsRequired();

        builder.Ignore(x => x.IsLocked);

        builder.HasOne(x => x.UserAccount)
            .WithOne()
            .HasForeignKey<StudentAccount>(x => x.Id)
            .HasConstraintName("FK_student_account_user_account_student_id")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.StudentCode)
            .IsUnique()
            .HasDatabaseName("UQ_student_account_student_code");

        builder.HasIndex(x => new { x.FacultyId, x.StudentCode })
            .HasDatabaseName("IX_student_account_faculty_id_student_code");
    }
}
