using Core.Contracts.Interfaces;
using Host.WebApp.Services;
using Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ITenantContext, HttpTenantContext>();
builder.Services.AddPersistence(builder.Configuration);

var app = builder.Build();

app.MapGet("/health", () => Results.Ok(new
{
    status = "Healthy",
    utc = DateTimeOffset.UtcNow
}));

app.MapGet("/", () => Results.Ok(new
{
    service = "SterliSync — B2B Sync & UK Tax Hub",
    phase = "Spec 01 Foundation Ready"
}));

app.Run();
