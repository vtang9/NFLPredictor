using NflForecast.Web.Components;
using NflForecast.Web.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddHttpClient("football-data", client =>
    client.BaseAddress = new Uri(builder.Configuration["Services:FootballData"]!));
builder.Services.AddHttpClient("predictions", client =>
    client.BaseAddress = new Uri(builder.Configuration["Services:PredictionApi"]!));
builder.Services.AddScoped<ForecastApiClient>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
