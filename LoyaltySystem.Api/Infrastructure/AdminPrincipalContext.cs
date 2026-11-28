namespace LoyaltySystem.Api.Infrastructure;

public class AdminPrincipalContext
{
    public List<string> Permissions { get; set; } = [];
    public Guid UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
}

public interface IAdminPrincipalAccessor
{
    AdminPrincipalContext? Current { get; }
    void SetCurrent(AdminPrincipalContext? principal);
}

public class AdminPrincipalAccessor : IAdminPrincipalAccessor
{
    public AdminPrincipalContext? Current { get; private set; }

    public void SetCurrent(AdminPrincipalContext? principal)
    {
        Current = principal;
    }
}
