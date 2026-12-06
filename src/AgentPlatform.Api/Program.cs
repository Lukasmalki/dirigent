using AgentPlatform.Core;
using AgentPlatform.Core.Data;
using AgentPlatform.Core.Domain;
using AgentPlatform.Core.Running;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AgentPlatformDbContext>(options =>
	options.UseSqlServer(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddAgentPlatform(builder.Configuration);

var app = builder.Build();

// Migrera och lägg in en agent att leka med. Bekvämt i utveckling —
// i produktion kör man migreringar som ett eget steg.
using (var scope = app.Services.CreateScope())
{
	var db = scope.ServiceProvider.GetRequiredService<AgentPlatformDbContext>();
	await db.Database.MigrateAsync();

	if (!await db.Agents.AnyAsync())
	{
		db.Agents.Add(new Agent
		{
			Name = "Datumagenten",
			Instructions =
				"Du är en hjälpsam assistent som svarar kort och på svenska. " +
				"Använd verktygen när du behöver veta något om datum, i stället för att gissa.",
			Model = "claude-haiku-5-5",
			MaxSteps = 8,
			ToolNames = ["get_current_date", "days_between"]
		});

		await db.SaveChangesAsync();
	}
}

app.MapGet("/api/agents", async (AgentPlatformDbContext db) =>
	await db.Agents
		.AsNoTracking()
		.Select(a => new { a.Id, a.Name, a.Model, a.MaxSteps, a.ToolNames })
		.ToListAsync());

app.MapGet("/api/runs", async (AgentPlatformDbContext db) =>
	await db.Runs
		.AsNoTracking()
		.OrderByDescending(r => r.CreatedAt)
		.Select(r => new { r.Id, r.Goal, r.Status, r.CreatedAt, r.CostUsd })
		.ToListAsync());

app.MapGet("/api/runs/{id:guid}", async (Guid id, AgentPlatformDbContext db) =>
{
	var run = await db.Runs
		.AsNoTracking()
		.Where(r => r.Id == id)
		.Select(r => new
		{
			r.Id,
			r.Goal,
			Status = r.Status.ToString(),
			r.CreatedAt,
			r.CompletedAt,
			r.InputTokens,
			r.OutputTokens,
			r.CostUsd,
			r.Error,
			Steps = r.Steps
				.OrderBy(s => s.Number)
				.Select(s => new
				{
					s.Number,
					s.AssistantText,
					s.StopReason,
					s.InputTokens,
					s.OutputTokens,
					s.DurationMs,
					ToolCalls = s.ToolCalls.Select(t => new
					{
						t.ToolName,
						t.InputJson,
						t.OutputText,
						t.IsError,
						t.DurationMs
					})
				})
		})
		.FirstOrDefaultAsync();

	return run is null ? Results.NotFound() : Results.Ok(run);
});

app.MapPost("/api/runs", async (
	StartRunRequest request,
	AgentPlatformDbContext db,
	AgentRunner runner) =>
{
	var agent = await db.Agents.FindAsync(request.AgentId);
	if (agent is null) return Results.NotFound($"Agent {request.AgentId} finns inte.");

	var run = new Run { AgentId = agent.Id, Goal = request.Goal };
	db.Runs.Add(run);
	await db.SaveChangesAsync();

	// Synkront tills vidare. Kön och bakgrundsarbetaren kommer i nästa steg.
	await runner.ExecuteAsync(run.Id);

	return Results.Created($"/api/runs/{run.Id}", new { run.Id });
});

app.Run();

record StartRunRequest(Guid AgentId, string Goal);