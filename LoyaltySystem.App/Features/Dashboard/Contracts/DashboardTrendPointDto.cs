using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;

namespace LoyaltySystem.App.Services;

public class DashboardTrendPointDto
{
    public DateTime Date { get; set; }
    public int IssuedPoints { get; set; }
    public int RedeemedPoints { get; set; }
}
