using BreakdwonMachine.Entities;
using Microsoft.EntityFrameworkCore;

namespace BreakdwonMachine.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Department> Departments => Set<Department>();

    public DbSet<Line> Lines => Set<Line>();

    public DbSet<Machine> Machines => Set<Machine>();

    public DbSet<MachineLine> MachineLines => Set<MachineLine>();

    public DbSet<User> Users => Set<User>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<DamageReport> DamageReports => Set<DamageReport>();

    public DbSet<RepairSchedule> RepairSchedules => Set<RepairSchedule>();

    public DbSet<KYTReport> KYTReports => Set<KYTReport>();

    public DbSet<KYTReportTechnician> KYTReportTechnicians => Set<KYTReportTechnician>();

    public DbSet<RepairLog> RepairLogs => Set<RepairLog>();

    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}