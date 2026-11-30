using BreakdwonMachine.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BreakdwonMachine.Data.Configurations;

public sealed class KYTReportTechnicianConfiguration : IEntityTypeConfiguration<KYTReportTechnician>
{
    public void Configure(EntityTypeBuilder<KYTReportTechnician> builder)
    {
        builder.ToTable("KYTReportTechnicians");

        builder.HasKey(kt => new { kt.KytId, kt.TechnicianId });

        builder.Property(kt => kt.KytId)
            .HasColumnName("kyt_id");

        builder.Property(kt => kt.TechnicianId)
            .HasColumnName("technician_id");

        builder.HasIndex(kt => kt.TechnicianId);

        builder.HasOne(kt => kt.KYTReport)
            .WithMany(k => k.KYTReportTechnicians)
            .HasForeignKey(kt => kt.KytId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(kt => kt.Technician)
            .WithMany()
            .HasForeignKey(kt => kt.TechnicianId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}