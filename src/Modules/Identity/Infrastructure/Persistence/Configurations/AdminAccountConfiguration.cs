using CourseReg.Contracts.Identity;
using CourseReg.Modules.Identity.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CourseReg.Modules.Identity.Infrastructure.Persistence.Configurations;

// Cấu hình bảng admin_account kèm ràng buộc CHECK phạm vi Khoa theo đúng vai trò.
internal sealed class AdminAccountConfiguration : IEntityTypeConfiguration<AdminAccount>
{
    public void Configure(EntityTypeBuilder<AdminAccount> builder)
    {
        builder.ToTable("admin_account", table =>
        {
            table.HasCheckConstraint(
                "CK_admin_account_login_id_not_blank",
                "btrim(login_id) <> ''");
            table.HasCheckConstraint(
                "CK_admin_account_role",
                "role IN ('FacultyAdmin', 'SystemAdmin')");
            table.HasCheckConstraint(
                "CK_admin_account_faculty_scope",
                "(role = 'FacultyAdmin' AND faculty_id IS NOT NULL) OR (role = 'SystemAdmin' AND faculty_id IS NULL)");
        });

        builder.HasKey(x => x.Id).HasName("PK_admin_account");

        builder.Property(x => x.Id)
            .HasColumnName("admin_id");

        builder.Property(x => x.LoginId)
            .HasColumnName("login_id")
            .HasMaxLength(IdentityConstants.LoginIdMaxLength)
            .IsRequired();

        builder.Property(x => x.Role)
            .HasColumnName("role")
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(x => x.FacultyId)
            .HasColumnName("faculty_id");

        builder.Ignore(x => x.IsLocked);

        builder.HasOne(x => x.UserAccount)
            .WithOne()
            .HasForeignKey<AdminAccount>(x => x.Id)
            .HasConstraintName("FK_admin_account_user_account_admin_id")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.LoginId)
            .IsUnique()
            .HasDatabaseName("UQ_admin_account_login_id");
    }
}
