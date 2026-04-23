using LoyaltySystem.App.Components;
using LoyaltySystem.Configuration;

var builder = WebApplication.CreateBuilder(args);
builder.AddStageConfig();

// Add services to the container.

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Register the typed API Client
builder.Services.AddHttpClient<LoyaltySystem.App.Services.LoyaltyApiClient>(client => 
{
    var apiBaseAddress = builder.Configuration["ApiBaseAddress"] ?? "https://localhost:7176/";
    client.BaseAddress = new Uri(apiBaseAddress);
});

builder.Services.AddScoped<LoyaltySystem.App.Services.SystemStateService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStaticFiles();
app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
