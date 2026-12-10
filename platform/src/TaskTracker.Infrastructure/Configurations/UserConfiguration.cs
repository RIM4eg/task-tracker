using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskTracker.Domain.Users;

namespace TaskTracker.Infrastructure.Configurations;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");
        builder.HasKey(user => user.Id);
        builder.Property(user => user.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(user => user.DisplayName).HasColumnName("display_name").HasMaxLength(120).IsRequired();
        builder.Property(user => user.Email).HasColumnName("email").HasMaxLength(320).IsRequired();
        builder.HasIndex(user => user.Email).HasDatabaseName("ix_users_email").IsUnique();
        builder.Property(user => user.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
    }
}
