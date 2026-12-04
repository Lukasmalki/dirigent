using AgentPlatform.Core.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AgentPlatformDbContext>(options =>
	options.UseSqlServer(builder.Configuration.GetConnectionString("Default")));

var app = builder.Build();

// Enkel koll på att databasen svarar
app.MapGet("/api/agents", async (AgentPlatformDbContext db) =>
	await db.Agents
		.Select(a => new { a.Id, a.Name, a.Model, a.MaxSteps, a.ToolNames })
		.ToListAsync());

app.MapGet("/api/runs", async (AgentPlatformDbContext db) =>
	await db.Runs
		.OrderByDescending(r => r.CreatedAt)
		.Select(r => new { r.Id, r.Goal, r.Status, r.CreatedAt, r.CostUsd })
		.ToListAsync());

app.Run();