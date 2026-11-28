using System.ComponentModel.DataAnnotations;

namespace LoyaltySystem.Api.Features.Admin;

public class AdminMeResponse
{
    public List<string> Permissions { get; set; } = [];
    public Guid UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
}
