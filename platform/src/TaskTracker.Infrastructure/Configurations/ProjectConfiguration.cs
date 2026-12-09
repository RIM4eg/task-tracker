using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskTracker.Domain.Projects;
using TaskTracker.Domain.Users;

namespace TaskTracker.Infrastructure.Configurations;

internal sealed class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> builder)
    {
        builder.ToTable("projects");
        builder.HasKey(project => project.Id);
        builder.Property(project => project.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(project => project.Name).HasColumnName("name").HasMaxLength(200).IsRequired();
        builder.Property(project => project.Description).HasColumnName("description").HasMaxLength(2000);
        builder.HasIndex(project => project.Name).HasDatabaseName("ix_projects_name");

        // Many-to-many through project_members; EF inserts and deletes its rows when Project.Users changes.
        builder.HasMany(project => project.Users)
            .WithMany()
            .UsingEntity<Dictionary<string, object>>(
                "project_members",
                member => member.HasOne<User>().WithMany().HasForeignKey("user_id")
                    .HasConstraintName("fk_project_members_users").OnDelete(DeleteBehavior.Cascade),
                member => member.HasOne<Project>().WithMany().HasForeignKey("project_id")
                    .HasConstraintName("fk_project_members_projects").OnDelete(DeleteBehavior.Cascade),
                member =>
                {
                    member.ToTable("project_members");
                    member.HasKey("project_id", "user_id").HasName("pk_project_members");
                    member.HasIndex("user_id").HasDatabaseName("ix_project_members_user_id");
                });
    }
}
