using E_Commerce.Api.Extensions;
using E_Commerce.Application;
using E_Commerce.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Kestrel: no "Server" header, generous but bounded limits.
builder.WebHost.ConfigureKestrel(o =>
{
    o.AddServerHeader = false;
    o.Limits.MaxRequestBodySize = 10 * 1024 * 1024;
});

builder.AddObservability();

builder.Services
    .AddApplication(builder.Configuration)      // CQRS handlers + pipeline behaviours
    .AddInfrastructure(builder.Configuration)   // EF Core, Redis, Identity/JWT, Stripe, Hangfire ...
    .AddApiServices(builder.Configuration);     // controllers, compression, rate limiting, CORS, Swagger

var app = builder.Build();

if (app.Configuration.GetValue("Database:InitializeOnStartup", true))
    await app.Services.InitializeInfrastructureAsync(); // migrations + seed + recurring jobs

app.UseApiPipeline();

await app.RunAsync();

/// <summary>Exposed for integration tests (WebApplicationFactory&lt;Program&gt;).</summary>
public partial class Program { }
