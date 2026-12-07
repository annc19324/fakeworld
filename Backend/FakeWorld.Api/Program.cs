using FakeWorld.Api.Data;
using FakeWorld.Api.Models;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddSingleton<PostgresConnectionFactory>();
builder.Services.AddScoped<FakeWorldRepository>();
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy => policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});

WebApplication app = builder.Build();

app.UseCors();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapGet("/health", async (FakeWorldRepository repo, CancellationToken ct) =>
{
    object health = await repo.CheckDatabaseHealthAsync(ct);
    return Results.Ok(health);
});

app.MapGet("/api/v1/config/cities", async (FakeWorldRepository repo, CancellationToken ct) =>
{
    var cities = await repo.GetCitiesAsync(ct);
    return Results.Ok(new { schemaVersion = "1.0.0", cities });
});

app.MapGet("/api/v1/config/npcs", async (string? cityId, bool? includeInactive, FakeWorldRepository repo, CancellationToken ct) =>
{
    var npcs = await repo.GetNpcsAsync(cityId, includeInactive ?? true, ct);
    return Results.Ok(new { schemaVersion = "1.0.0", npcs });
});

app.MapPut("/api/v1/admin/npcs/{npcId}", async (string npcId, NpcAdminUpsertRequest req, HttpRequest httpReq, IConfiguration cfg, FakeWorldRepository repo, CancellationToken ct) =>
{
    string? requiredKey = Environment.GetEnvironmentVariable("FAKEWORLD_ADMIN_KEY") ?? cfg["FakeWorld:AdminApiKey"];
    if (!string.IsNullOrWhiteSpace(requiredKey))
    {
        string? provided = httpReq.Headers["X-Admin-Key"].FirstOrDefault();
        if (!string.Equals(requiredKey, provided, StringComparison.Ordinal))
        {
            return Results.Unauthorized();
        }
    }

    await repo.UpsertNpcAsync(npcId, req, ct);
    return Results.Ok(new { updated = true, npcId });
});

app.MapGet("/api/v1/config/quests", async (FakeWorldRepository repo, CancellationToken ct) =>
{
    var quests = await repo.GetQuestsAsync(ct);
    return Results.Ok(new { schemaVersion = "1.0.0", quests });
});

app.MapGet("/api/v1/players/{playerId}", async (string playerId, FakeWorldRepository repo, CancellationToken ct) =>
{
    string? json = await repo.GetPlayerProgressJsonAsync(playerId, ct);
    return json is null ? Results.NotFound() : Results.Content(json, "application/json");
});

app.MapPut("/api/v1/players/{playerId}", async (string playerId, HttpRequest request, FakeWorldRepository repo, CancellationToken ct) =>
{
    using StreamReader reader = new StreamReader(request.Body);
    string rawJson = await reader.ReadToEndAsync(ct);
    if (string.IsNullOrWhiteSpace(rawJson))
    {
        return Results.BadRequest(new { error = "Empty player progress payload." });
    }

    await repo.UpsertPlayerProgressAsync(playerId, rawJson, ct);
    return Results.Ok(new { saved = true, playerId });
});

app.MapPost("/api/v1/moderation/reports", async (ModerationReportRequest req, FakeWorldRepository repo, CancellationToken ct) =>
{
    long reportId = await repo.CreateModerationReportAsync(req, ct);
    return Results.Created($"/api/v1/moderation/reports/{reportId}", new { reportId });
});

app.Run();
