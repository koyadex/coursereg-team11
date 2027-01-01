using CourseReg.Modules.Identity.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CourseReg.Modules.Identity.Infrastructure.Persistence.Configurations;

// Cấu hình bảng refresh_token chỉ lưu digest SHA-256 hex (không lưu raw token) để phát hiện replay.
internal sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("refresh_token", table =>
        {
            table.HasCheckConstraint(
                "CK_refresh_token_digest_length",
                "length(token_digest) = 64");
            table.HasCheckConstraint(
                "CK_refresh_token_digest_hex",
                "token_digest ~ '^[0-9a-f]{64}$'");
            table.HasCheckConstraint(
                "CK_refresh_token_expiry_order",
                "expires_at_utc > issued_at_utc");
            table.HasCheckConstraint(
                "CK_refresh_token_consumed_consistency",
                "(consumed_at_utc IS NULL AND replaced_by_token_id IS NULL) OR (consumed_at_utc IS NOT NULL)");
        });

        builder.HasKey(x => x.Id).HasName("PK_refresh_token");

        builder.Property(x => x.Id)
            .HasColumnName("refresh_token_id");

        builder.Property(x => x.SessionId)
            .HasColumnName("session_id")
            .IsRequired();

        builder.Property(x => x.TokenDigest)
            .HasColumnName("token_digest")
            .HasColumnType("character(64)")
            .HasMaxLength(RefreshToken.Sha256HexLength)
            .IsRequired();

        builder.Property(x => x.IssuedAtUtc)
            .HasColumnName("issued_at_utc")
            .IsRequired();

        builder.Property(x => x.ExpiresAtUtc)
            .HasColumnName("expires_at_utc")
            .IsRequired();

        builder.Property(x => x.ConsumedAtUtc)
            .HasColumnName("consumed_at_utc");

        builder.Property(x => x.ReplacedByTokenId)
            .HasColumnName("replaced_by_token_id");

        builder.HasIndex(x => x.TokenDigest)
            .IsUnique()
            .HasDatabaseName("UQ_refresh_token_token_digest");

        builder.HasIndex(x => x.SessionId)
            .HasDatabaseName("IX_refresh_token_session_id");

        builder.HasIndex(x => x.ExpiresAtUtc)
            .HasDatabaseName("IX_refresh_token_expires_at_utc");
    }
}
