using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskTracker.Domain.Attachments;
using TaskTracker.Domain.Tasks;

namespace TaskTracker.Infrastructure.Configurations;

internal sealed class AttachmentConfiguration : IEntityTypeConfiguration<Attachment>
{
    public void Configure(EntityTypeBuilder<Attachment> builder)
    {
        builder.ToTable("attachments");
        builder.HasKey(attachment => attachment.Id);
        builder.Property(attachment => attachment.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(attachment => attachment.TaskId).HasColumnName("task_id");
        builder.Property(attachment => attachment.FileName).HasColumnName("file_name").HasMaxLength(255).IsRequired();
        builder.Property(attachment => attachment.ContentType).HasColumnName("content_type").HasMaxLength(255).IsRequired();
        builder.Property(attachment => attachment.SizeBytes).HasColumnName("size_bytes");
        builder.Property(attachment => attachment.IsUploaded).HasColumnName("is_uploaded");
        builder.HasIndex(attachment => new { attachment.TaskId, attachment.Id }).HasDatabaseName("ix_attachments_task_id_id");
        builder.HasOne<ProjectTask>().WithMany().HasForeignKey(attachment => attachment.TaskId)
            .HasConstraintName("fk_attachments_tasks").OnDelete(DeleteBehavior.Cascade);
    }
}
