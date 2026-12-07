using BreakdwonMachine.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BreakdwonMachine.Data.Configurations;

public sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("Notifications");

        builder.HasKey(n => n.Id);

        builder.Property(n => n.RecipientUserId)
            .IsRequired();

        builder.Property(n => n.Type)
            .IsRequired()
            .HasMaxLength(50)
            .IsUnicode(false);

        builder.Property(n => n.Title)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(n => n.Message)
            .IsRequired()
            .HasMaxLength(1000);

        builder.Property(n => n.ReferenceType)
            .IsRequired()
            .HasMaxLength(50)
            .IsUnicode(false);

        builder.Property(n => n.ReferenceId)
            .IsRequired();

        builder.Property(n => n.IsRead)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(n => n.ReadAt);

        builder.Property(n => n.CreatedAt)
            .IsRequired();

        builder.HasIndex(n => new { n.RecipientUserId, n.Type, n.ReferenceId })
            .IsUnique();

        builder.HasIndex(n => new { n.RecipientUserId, n.CreatedAt })
            .IncludeProperties(n => n.IsRead);

        builder.HasIndex(n => new { n.RecipientUserId, n.CreatedAt }, "IX_Notifications_RecipientUserId_CreatedAt_Unread")
            .HasFilter("[IsRead] = 0");

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(n => n.RecipientUserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}