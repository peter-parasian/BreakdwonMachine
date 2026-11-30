namespace BreakdwonMachine.Extensions;

public static class AuthPolicies
{
    public const string RequireSuperAdmin = "RequireSuperAdmin";
    public const string RequireAdminOrSuperAdmin = "RequireAdminOrSuperAdmin";
    public const string RequireVerifiedUser = "RequireVerifiedUser";
    public const string RequireLeaderProduction = "RequireLeaderProduction";
    public const string RequireManagerProduction = "RequireManagerProduction";
    public const string RequireLeaderMaintenance = "RequireLeaderMaintenance";
    public const string RequireManagerMaintenance = "RequireManagerMaintenance";
    public const string RequireProductionOrMaintenance = "RequireProductionOrMaintenance";
    public const string RequireMaintenance = "RequireMaintenance";
}