using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskFlow.Domain.Entites;

namespace TaskFlow.Infrastructure.Data.Configurations;

public sealed class ActivityLogConfiguration: IEntityTypeConfiguration<ActivityLog>{ 
    public void Configure(EntityTypeBuilder<ActivityLog> builder)
    {
        builder.ToTable("ActivityLogs");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.ProjectId)
            .IsRequired();

        builder.Property(x => x.ActorUserId)
            .IsRequired(false);

        builder.Property(x => x.ActorName)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(x => x.Action)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(x => x.TargetType)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(x => x.TargetId)
            .IsRequired();

        builder.Property(x => x.Description)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(x => x.ChangesJson)
            .HasColumnType("longtext")
            .IsRequired(false);

        // Search activities by project and date.
        builder.HasIndex(x => new
        {
            x.ProjectId,
            x.CreatedAt
        });

        // Search activities by resource.
        builder.HasIndex(x => new
        {
            x.ProjectId,
            x.TargetType,
            x.TargetId
        });

        // Search activities performed by a user.
        builder.HasIndex(x => new
        {
            x.ActorUserId,
            x.CreatedAt
        });

        // Intentionally no cascade relationships:
        // audit history should not disappear when a user
        // or another resource is deleted.
    }
}