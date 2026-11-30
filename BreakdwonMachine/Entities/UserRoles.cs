namespace BreakdwonMachine.Entities;

public static class UserRoles
{
    public const string SuperAdmin = "SuperAdmin";
    public const string Admin = "Admin";
    public const string LeaderProduction = "LeaderProduction";
    public const string ManagerProduction = "ManagerProduction";
    public const string LeaderMaintenance = "LeaderMaintenance";
    public const string ManagerMaintenance = "ManagerMaintenance";
    public const string Technician = "Technician";

    public static readonly IReadOnlySet<string> AllRoles = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        SuperAdmin,
        Admin,
        LeaderProduction,
        ManagerProduction,
        LeaderMaintenance,
        ManagerMaintenance,
        Technician
    };

    public static readonly IReadOnlySet<string> SelfRegistrableRoles = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        Admin,
        LeaderProduction,
        ManagerProduction,
        LeaderMaintenance,
        ManagerMaintenance
    };
}