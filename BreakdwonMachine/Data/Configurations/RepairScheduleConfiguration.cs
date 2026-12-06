using BreakdwonMachine.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BreakdwonMachine.Data.Configurations;

public sealed class RepairScheduleConfiguration : IEntityTypeConfiguration<RepairSchedule>
{
    public void Configure(EntityTypeBuilder<RepairSchedule> builder)
    {
        builder.ToTable("RepairSchedules");

        builder.HasKey(rs => rs.ScheduleId);

        builder.Property(rs => rs.ScheduleId)
            .HasColumnName("schedule_id");

        builder.Property(rs => rs.ReportId)
            .HasColumnName("report_id")
            .IsRequired();

        builder.Property(rs => rs.CreatedById)
            .HasColumnName("created_by")
            .IsRequired();

        builder.Property(rs => rs.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.Property(rs => rs.ScheduleDate)
            .HasColumnName("schedule_date");

        builder.Property(rs => rs.ApprovalStatus)
            .HasColumnName("approval_status");

        builder.Property(rs => rs.Description)
            .HasColumnName("description")
            .IsRequired()
            .HasMaxLength(1000);

        builder.HasIndex(rs => rs.ReportId)
            .IncludeProperties(rs => rs.ApprovalStatus);
        builder.HasIndex(rs => rs.CreatedById);
        builder.HasIndex(rs => rs.CreatedAt)
            .IncludeProperties(rs => new { rs.ReportId, rs.ApprovalStatus });
        builder.HasIndex(rs => rs.ApprovalStatus);
        builder.HasIndex(rs => rs.ScheduleDate);

        builder.HasOne(rs => rs.DamageReport)
            .WithMany(dr => dr.RepairSchedules)
            .HasForeignKey(rs => rs.ReportId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(rs => rs.Creator)
            .WithMany()
            .HasForeignKey(rs => rs.CreatedById)
            .OnDelete(DeleteBehavior.Restrict);
    }
}