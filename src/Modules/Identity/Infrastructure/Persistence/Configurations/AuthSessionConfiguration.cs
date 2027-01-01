using CourseReg.Contracts.Identity;
using CourseReg.Modules.Identity.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CourseReg.Modules.Identity.Infrastructure.Persistence.Configurations;

// Cấu hình bảng auth_session đại diện cho từng session/token family theo ADR-05.
internal sealed class AuthSessionConfiguration : IEntityTypeConfiguration<AuthSession>
{
    public void Configure(EntityTypeBuilder<AuthSession> builder)
    {
        builder.ToTable("auth_session", table =>
        {
            table.HasCheckConstraint(
                "CK_auth_session_expiry_order",
                "idle_expires_at_utc <= absolute_expires_at_utc AND idle_expires_at_utc >= created_at_utc AND absolute_expires_at_utc > created_at_utc");
            table.HasCheckConstraint(
                "CK_auth_session_last_used_order",
                "last_used_at_utc >= created_at_utc");
            table.HasCheckConstraint(
                "CK_auth_session_revoke_consistency",
                "(revoked_at_utc IS NULL AND revoked_reason IS NULL) OR (revoked_at_utc IS NOT NULL AND btrim(revoked_reason) <> '')");
        });

        builder.HasKey(x => x.Id).HasName("PK_auth_session");

        builder.Property(x => x.Id)
            .HasColumnName("session_id");

        builder.Property(x => x.UserId)
            .HasColumnName("user_id")
            .IsRequired();

        builder.Property(x => x.CreatedAtUtc)
            .HasColumnName("created_at_utc")
            .IsRequired();

        builder.Property(x => x.LastUsedAtUtc)
            .HasColumnName("last_used_at_utc")
            .IsRequired();

        builder.Property(x => x.IdleExpiresAtUtc)
            .HasColumnName("idle_expires_at_utc")
            .IsRequired();

        builder.Property(x => x.AbsoluteExpiresAtUtc)
            .HasColumnName("absolute_expires_at_utc")
            .IsRequired();

        builder.Property(x => x.RevokedAtUtc)
            .HasColumnName("revoked_at_utc");

        builder.Property(x => x.RevokedReason)
            .HasColumnName("revoked_reason")
            .HasMaxLength(IdentityConstants.RevokeReasonMaxLength);

        builder.HasOne<UserAccount>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .HasConstraintName("FK_auth_session_user_account_user_id")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.RefreshTokens)
            .WithOne()
            .HasForeignKey(x => x.SessionId)
            .HasConstraintName("FK_refresh_token_auth_session_session_id")
            .OnDelete(DeleteBehavior.Restrict);

        builder.Navigation(x => x.RefreshTokens)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(x => x.UserId)
            .HasDatabaseName("IX_auth_session_user_id");

        builder.HasIndex(x => new { x.UserId, x.RevokedAtUtc })
            .HasDatabaseName("IX_auth_session_user_id_revoked_at_utc");

        builder.HasIndex(x => x.AbsoluteExpiresAtUtc)
            .HasDatabaseName("IX_auth_session_absolute_expires_at_utc");
    }
}
