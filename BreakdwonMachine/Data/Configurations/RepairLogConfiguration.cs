using BreakdwonMachine.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BreakdwonMachine.Data.Configurations;

public sealed class RepairLogConfiguration : IEntityTypeConfiguration<RepairLog>
{
    public void Configure(EntityTypeBuilder<RepairLog> builder)
    {
        builder.ToTable("RepairLogs");

        builder.HasKey(rl => rl.LogId);

        builder.Property(rl => rl.LogId)
            .HasColumnName("log_id");

        builder.Property(rl => rl.ReportId)
            .HasColumnName("report_id")
            .IsRequired();

        builder.Property(rl => rl.KytApprovalTime)
            .HasColumnName("kyt_approval_time");

        builder.Property(rl => rl.RepairCompletionTime)
            .HasColumnName("repair_completion_time");

        builder.Property(rl => rl.ApprovalStatus)
            .HasColumnName("approval_status");

        builder.HasIndex(rl => rl.ReportId);
        builder.HasIndex(rl => new { rl.ReportId, rl.ApprovalStatus })
            .IncludeProperties(rl => new { rl.KytApprovalTime, rl.RepairCompletionTime });
        builder.HasIndex(rl => rl.ApprovalStatus);
        builder.HasIndex(rl => rl.KytApprovalTime);
        builder.HasIndex(rl => rl.RepairCompletionTime)
            .IncludeProperties(rl => new { rl.ReportId, rl.KytApprovalTime });

        builder.HasOne(rl => rl.DamageReport)
            .WithMany(dr => dr.RepairLogs)
            .HasForeignKey(rl => rl.ReportId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}