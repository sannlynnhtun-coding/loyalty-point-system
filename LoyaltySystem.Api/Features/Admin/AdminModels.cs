using System.ComponentModel.DataAnnotations;

namespace LoyaltySystem.Api.Features.Admin;

public static class AdminRoles
{
    public const string Staff = "Staff";
    public const string Manager = "Manager";
    public const string Admin = "Admin";

    public static readonly string[] All = [Staff, Manager, Admin];

    public static bool IsValid(string? role)
    {
        if (string.IsNullOrWhiteSpace(role))
        {
            return false;
        }

        return All.Contains(role, StringComparer.OrdinalIgnoreCase);
    }

    public static bool HasRequiredRole(string userRole, string requiredRole)
    {
        var userRank = RoleRank(userRole);
        var requiredRank = RoleRank(requiredRole);
        return userRank >= requiredRank;
    }

    private static int RoleRank(string role)
    {
        if (role.Equals(Admin, StringComparison.OrdinalIgnoreCase))
        {
            return 3;
        }

        if (role.Equals(Manager, StringComparison.OrdinalIgnoreCase))
        {
            return 2;
        }

        if (role.Equals(Staff, StringComparison.OrdinalIgnoreCase))
        {
            return 1;
        }

        return 0;
    }
}
