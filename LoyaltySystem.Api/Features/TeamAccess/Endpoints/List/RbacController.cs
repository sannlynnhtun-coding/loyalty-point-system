using LoyaltySystem.Api.Infrastructure;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace LoyaltySystem.Api.Features.Admin;

public partial class RbacController
{
[HttpGet]
    public async Task<IActionResult> Get()
{
 return Map(await service.Get());
}
}
