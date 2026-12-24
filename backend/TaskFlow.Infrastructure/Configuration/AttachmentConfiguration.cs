using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskFlow.Domain.Entites;

namespace TaskFlow.Infrastructure.Data.Configurations;

public sealed class AttachmentConfiguration
    : IEntityTypeConfiguration<Attachment>
{
    public void Configure(EntityTypeBuilder<Attachment> builder)
    {
        builder.ToTable("Attachments");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.ProjectId)
            .IsRequired();

        builder.Property(x => x.TaskId)
            .IsRequired(false);

        builder.Property(x => x.UploadedById)
            .IsRequired();

        builder.Property(x => x.UploadedByName)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(x => x.OriginalFileName)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(x => x.StoredFileName)
            .IsRequired()
            .HasMaxLength(100);

        builder.HasIndex(x => x.StoredFileName)
            .IsUnique();

        builder.Property(x => x.ContentType)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.FileSize)
            .IsRequired();

        builder.HasIndex(x => new
        {
            x.ProjectId,
            x.CreatedAt
        });

        builder.HasIndex(x => x.TaskId);

        builder.HasIndex(x => x.UploadedById);

        // The storage metadata is intentionally independent
        // of database cascade deletion.
    }
}