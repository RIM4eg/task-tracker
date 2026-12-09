using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskTracker.Domain.Comments;
using TaskTracker.Domain.Tasks;
using TaskTracker.Domain.Users;

namespace TaskTracker.Infrastructure.Configurations;

internal sealed class CommentConfiguration : IEntityTypeConfiguration<Comment>
{
    public void Configure(EntityTypeBuilder<Comment> builder)
    {
        builder.ToTable("comments");
        builder.HasKey(comment => comment.Id);
        builder.Property(comment => comment.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(comment => comment.TaskId).HasColumnName("task_id");
        builder.Property(comment => comment.AuthorId).HasColumnName("author_id");
        builder.Property(comment => comment.Body).HasColumnName("body").HasMaxLength(4000).IsRequired();
        builder.HasIndex(comment => new { comment.TaskId, comment.Id }).HasDatabaseName("ix_comments_task_id_id");
        builder.HasOne<ProjectTask>().WithMany().HasForeignKey(comment => comment.TaskId)
            .HasConstraintName("fk_comments_tasks").OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>().WithMany().HasForeignKey(comment => comment.AuthorId)
            .HasConstraintName("fk_comments_users").OnDelete(DeleteBehavior.Restrict);
    }
}
