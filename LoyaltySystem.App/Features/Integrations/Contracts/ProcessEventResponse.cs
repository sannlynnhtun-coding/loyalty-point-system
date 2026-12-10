using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;

namespace LoyaltySystem.App.Services;

public class ProcessEventResponse
{
    public int CurrentBalance { get; set; }
}
