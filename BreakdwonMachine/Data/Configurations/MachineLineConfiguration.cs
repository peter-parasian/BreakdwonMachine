using BreakdwonMachine.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BreakdwonMachine.Data.Configurations;

public sealed class MachineLineConfiguration : IEntityTypeConfiguration<MachineLine>
{
    public void Configure(EntityTypeBuilder<MachineLine> builder)
    {
        builder.ToTable("MachineLines");

        builder.HasKey(ml => new { ml.MachineId, ml.LineId });

        builder.HasIndex(ml => ml.LineId);

        builder.HasOne(ml => ml.Machine)
            .WithMany(m => m.MachineLines)
            .HasForeignKey(ml => ml.MachineId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(ml => ml.Line)
            .WithMany(l => l.MachineLines)
            .HasForeignKey(ml => ml.LineId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}