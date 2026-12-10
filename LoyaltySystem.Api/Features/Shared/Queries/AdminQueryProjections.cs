using System.Data;
using System.Linq.Expressions;
using System.Text.Json;
using LoyaltySystem.Api.Features.Shared;
using LoyaltySystem.Api.Infrastructure;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;

using LoyaltySystem.Api.Features.Admin;
namespace LoyaltySystem.Api.Features.Shared.Queries;
internal static class AdminQueryProjections
{

    public static Expression<Func<LoyaltyRedemption, AdminRedemptionDto>> RedemptionProjection(bool isMySql) => r => new AdminRedemptionDto
    {
        Id = r.Id,
        SystemId = r.Account != null ? r.Account.SystemId ?? "" : "",
        ExternalUserId = r.Account != null ? r.Account.ExternalUserId : "",
        RewardName = r.Reward != null ? r.Reward.Name : "",
        PointCost = r.Account!.LoyaltyLedgers
            .Where(l => l.EventKey == "REDEEM"
                // MySQL casts the GUID using the connection collation. Compare the normalized IDs with an explicit collation.
                && (isMySql
                    ? l.ReferenceId!.ToLower() == EF.Functions.Collate(r.Id.ToString().ToLower(), "utf8mb4_bin")
                    : l.ReferenceId!.ToLower() == r.Id.ToString().ToLower())
                && l.PointDelta < 0)
            .Select(l => (int?)-l.PointDelta)
            .FirstOrDefault() ?? (r.Reward != null ? r.Reward.PointCost : 0),
        Status = r.Status ?? "Pending",
        RedeemedAt = r.RedeemedAt,
        HandledBy = r.HandledBy,
        HandledAt = r.HandledAt,
        CancelReason = r.CancelReason,
        StaffNote = r.StaffNote
    };


    public static readonly Expression<Func<LoyaltyLedger, AdminLedgerEntryDto>> LedgerProjection = l => new AdminLedgerEntryDto
    {
        Id = l.Id,
        SystemId = l.Account != null ? l.Account.SystemId ?? "" : "",
        PointDelta = l.PointDelta,
        EventKey = l.EventKey,
        ReferenceId = l.ReferenceId ?? "",
        Description = l.Description ?? "",
        CreatedAt = l.CreatedAt
    };

}
