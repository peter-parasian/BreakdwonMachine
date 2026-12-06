using BreakdwonMachine.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BreakdwonMachine.Data.Configurations;

public sealed class KYTReportConfiguration : IEntityTypeConfiguration<KYTReport>
{
    public void Configure(EntityTypeBuilder<KYTReport> builder)
    {
        builder.ToTable("KYTReports");

        builder.HasKey(k => k.KytId);

        builder.Property(k => k.KytId)
            .HasColumnName("kyt_id");

        builder.Property(k => k.ScheduleId)
            .HasColumnName("schedule_id")
            .IsRequired();

        builder.Property(k => k.CreatedById)
            .HasColumnName("created_by")
            .IsRequired();

        builder.Property(k => k.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.Property(k => k.ApprovalStatus)
            .HasColumnName("approval_status");

        builder.Property(k => k.DangerousMode)
            .HasColumnName("dangerous_mode")
            .IsRequired();

        builder.Property(k => k.PrepareProcess)
            .HasColumnName("prepare_process")
            .IsRequired()
            .HasMaxLength(1000);

        builder.Property(k => k.PreparePrediction)
            .HasColumnName("prepare_prediction")
            .IsRequired()
            .HasMaxLength(1000);

        builder.Property(k => k.PrepareControl)
            .HasColumnName("prepare_control")
            .IsRequired()
            .HasMaxLength(1000);

        builder.Property(k => k.MainProcess)
            .HasColumnName("main_process")
            .IsRequired()
            .HasMaxLength(1000);

        builder.Property(k => k.MainPrediction)
            .HasColumnName("main_prediction")
            .IsRequired()
            .HasMaxLength(1000);

        builder.Property(k => k.MainControl)
            .HasColumnName("main_control")
            .IsRequired()
            .HasMaxLength(1000);

        builder.Property(k => k.ConfirmProcess)
            .HasColumnName("confirm_process")
            .IsRequired()
            .HasMaxLength(1000);

        builder.Property(k => k.ConfirmPrediction)
            .HasColumnName("confirm_prediction")
            .IsRequired()
            .HasMaxLength(1000);

        builder.Property(k => k.ConfirmControl)
            .HasColumnName("confirm_control")
            .IsRequired()
            .HasMaxLength(1000);

        builder.Property(k => k.Analysis)
            .HasColumnName("analysis")
            .IsRequired()
            .HasMaxLength(1000);

        builder.Property(k => k.Description)
            .HasColumnName("description")
            .IsRequired()
            .HasMaxLength(1000);

        builder.Property(k => k.Action)
            .HasColumnName("action")
            .IsRequired()
            .HasMaxLength(1000);

        builder.Property(k => k.ReviewedById)
            .HasColumnName("reviewed_by");

        builder.HasIndex(k => k.ScheduleId)
            .IncludeProperties(k => k.ApprovalStatus);
        builder.HasIndex(k => k.CreatedById);
        builder.HasIndex(k => k.ReviewedById);
        builder.HasIndex(k => k.ApprovalStatus);
        builder.HasIndex(k => k.CreatedAt)
            .IncludeProperties(k => new { k.ScheduleId, k.ApprovalStatus });

        builder.HasOne(k => k.RepairSchedule)
            .WithMany(rs => rs.KYTReports)
            .HasForeignKey(k => k.ScheduleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(k => k.Creator)
            .WithMany()
            .HasForeignKey(k => k.CreatedById)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(k => k.Reviewer)
            .WithMany()
            .HasForeignKey(k => k.ReviewedById)
            .OnDelete(DeleteBehavior.Restrict);
    }
}