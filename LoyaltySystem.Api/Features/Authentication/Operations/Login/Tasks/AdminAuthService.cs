using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Admin;

public partial class AdminAuthService
{
    private async Task<bool> VerifyPasswordAsync(AdminUser user, string inputPassword)
    {
        if (string.Equals(user.PasswordHash, BootstrapHashMarker, StringComparison.Ordinal))
        {
            if (!string.Equals(inputPassword, BootstrapPassword, StringComparison.Ordinal))
            {
                return false;
            }

            user.PasswordHash = _passwordHasher.HashPassword(user, inputPassword);
            user.UpdatedAt = DateTime.UtcNow;
            await _dbContext.SaveChangesAsync();
            return true;
        }

        var result = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, inputPassword);
        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = _passwordHasher.HashPassword(user, inputPassword);
            user.UpdatedAt = DateTime.UtcNow;
            await _dbContext.SaveChangesAsync();
            return true;
        }

        return result == PasswordVerificationResult.Success;
    }
}
