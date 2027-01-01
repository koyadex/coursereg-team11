using CourseReg.Contracts.Identity;
using CourseReg.Modules.Identity.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CourseReg.Modules.Identity.Infrastructure.Persistence.Configurations;

// Cấu hình bảng user_account chuẩn snake_case số ít cho PostgreSQL 17.
internal sealed class UserAccountConfiguration : IEntityTypeConfiguration<UserAccount>
{
    public void Configure(EntityTypeBuilder<UserAccount> builder)
    {
        builder.ToTable("user_account", table =>
        {
            table.HasCheckConstraint(
                "CK_user_account_role",
                "role IN ('Student', 'FacultyAdmin', 'SystemAdmin')");
            table.HasCheckConstraint(
                "CK_user_account_login_id_not_blank",
                "btrim(login_id) <> ''");
            table.HasCheckConstraint(
                "CK_user_account_normalized_login_id_not_blank",
                "btrim(normalized_login_id) <> ''");
            table.HasCheckConstraint(
                "CK_user_account_full_name_not_blank",
                "btrim(full_name) <> ''");
            table.HasCheckConstraint(
                "CK_user_account_password_hash_argon2id",
                "password_hash LIKE '$argon2id$%'");
            table.HasCheckConstraint(
                "CK_user_account_lock_consistency",
                "(is_locked = false AND locked_at_utc IS NULL) OR (is_locked = true AND locked_at_utc IS NOT NULL)");
        });

        builder.HasKey(x => x.Id).HasName("PK_user_account");

        builder.Property(x => x.Id)
            .HasColumnName("user_id");

        builder.Property(x => x.LoginId)
            .HasColumnName("login_id")
            .HasMaxLength(IdentityConstants.LoginIdMaxLength)
            .IsRequired();

        builder.Property(x => x.NormalizedLoginId)
            .HasColumnName("normalized_login_id")
            .HasMaxLength(IdentityConstants.LoginIdMaxLength)
            .IsRequired();

        builder.Property(x => x.FullName)
            .HasColumnName("full_name")
            .HasMaxLength(IdentityConstants.FullNameMaxLength)
            .IsRequired();

        builder.Property(x => x.Role)
            .HasColumnName("role")
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(x => x.PasswordHash)
            .HasColumnName("password_hash")
            .HasMaxLength(512)
            .IsRequired();

        builder.Property(x => x.IsLocked)
            .HasColumnName("is_locked")
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(x => x.LockedAtUtc)
            .HasColumnName("locked_at_utc");

        builder.Property(x => x.CreatedAtUtc)
            .HasColumnName("created_at_utc")
            .IsRequired();

        builder.Property(x => x.UpdatedAtUtc)
            .HasColumnName("updated_at_utc")
            .IsRequired();

        builder.HasIndex(x => x.NormalizedLoginId)
            .IsUnique()
            .HasDatabaseName("UQ_user_account_normalized_login_id");
    }
}
