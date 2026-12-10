using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskTracker.Domain.Projects;
using TaskTracker.Domain.Tasks;

namespace TaskTracker.Infrastructure.Configurations;

internal sealed class ProjectTaskConfiguration : IEntityTypeConfiguration<ProjectTask>
{
    public void Configure(EntityTypeBuilder<ProjectTask> builder)
    {
        builder.ToTable("tasks");
        builder.HasKey(task => task.Id);
        builder.Property(task => task.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(task => task.ProjectId).HasColumnName("project_id");
        builder.Property(task => task.Title).HasColumnName("title").HasMaxLength(200).IsRequired();
        builder.Property(task => task.Description).HasColumnName("description").HasMaxLength(4000);
        builder.Property(task => task.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(20);
        builder.Property(task => task.AssigneeId).HasColumnName("assignee_id");
        builder.Property(task => task.Deadline).HasColumnName("deadline");
        builder.HasIndex(task => new { task.ProjectId, task.AssigneeId }).HasDatabaseName("ix_tasks_project_id_assignee_id");
        builder.HasOne<Project>().WithMany().HasForeignKey(task => task.ProjectId)
            .HasConstraintName("fk_tasks_projects").OnDelete(DeleteBehavior.Cascade);
    }
}
