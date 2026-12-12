using BreakdwonMachine.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BreakdwonMachine.Data.Configurations;

public sealed class DamageReportConfiguration : IEntityTypeConfiguration<DamageReport>
{
    public void Configure(EntityTypeBuilder<DamageReport> builder)
    {
        builder.ToTable("DamageReports");

        builder.HasKey(dr => dr.ReportId);

        builder.Property(dr => dr.ReportId)
            .HasColumnName("report_id");

        builder.Property(dr => dr.MachineId)
            .HasColumnName("machine_id")
            .IsRequired();

        builder.Property(dr => dr.DepartmentId)
            .HasColumnName("department_id")
            .IsRequired();

        builder.Property(dr => dr.LineId)
            .HasColumnName("line_id")
            .IsRequired();

        builder.Property(dr => dr.ReportedById)
            .HasColumnName("reported_by")
            .IsRequired();

        builder.Property(dr => dr.ReportedAt)
            .HasColumnName("reported_at")
            .IsRequired();

        builder.Property(dr => dr.Status)
            .HasColumnName("status");

        builder.Property(dr => dr.Description)
            .HasColumnName("description")
            .IsRequired()
            .HasMaxLength(1000);

        builder.HasIndex(dr => dr.LineId);
        builder.HasIndex(dr => dr.ReportedById);
        builder.HasIndex(dr => dr.ReportedAt)
            .IncludeProperties(dr => new { dr.Status, dr.LineId });
        builder.HasIndex(dr => new { dr.MachineId, dr.ReportedAt });
        builder.HasIndex(dr => new { dr.DepartmentId, dr.ReportedAt })
            .IncludeProperties(dr => new { dr.Status, dr.LineId });
        builder.HasIndex(dr => new { dr.DepartmentId, dr.LineId, dr.ReportedAt })
            .IncludeProperties(dr => dr.Status);
        builder.HasIndex(dr => new { dr.DepartmentId, dr.ReportedById, dr.ReportedAt })
            .IncludeProperties(dr => new { dr.LineId, dr.Status });
        builder.HasIndex(dr => dr.MachineId, "IX_DamageReports_machine_id_Open")
            .HasFilter("[status] IS NULL");

        builder.HasOne(dr => dr.Machine)
            .WithMany()
            .HasForeignKey(dr => dr.MachineId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(dr => dr.Department)
            .WithMany()
            .HasForeignKey(dr => dr.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(dr => dr.Line)
            .WithMany()
            .HasForeignKey(dr => dr.LineId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(dr => dr.Reporter)
            .WithMany()
            .HasForeignKey(dr => dr.ReportedById)
            .OnDelete(DeleteBehavior.Restrict);
    }
}