using AgentPlatform.Core;
using AgentPlatform.Core.Data;
using AgentPlatform.Core.Domain;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AgentPlatformDbContext>(options =>
	options.UseSqlServer(
		builder.Configuration.GetConnectionString("Default"),
		sql => sql.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)));

builder.Services.AddAgentPlatform(builder.Configuration);

builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
	.WithOrigins("http://localhost:5173")
	.AllowAnyHeader()
	.AllowAnyMethod()));

var app = builder.Build();

app.UseCors();

using (var scope = app.Services.CreateScope())
{
	var db = scope.ServiceProvider.GetRequiredService<AgentPlatformDbContext>();
	await db.Database.MigrateAsync();

	// Inbyggda agenter skrivs över vid varje start, så att ändringar här
	// faktiskt slår igenom. Agenter som skapas via API:t rörs inte.
	await UpsertAgentAsync(db, new Agent
	{
		Name = "Datumagenten",
		Instructions =
			"Du är en hjälpsam assistent som svarar kort och på svenska. " +
			"Använd verktygen när du behöver veta något om datum, i stället för att gissa.",
		Model = "claude-haiku-5-5",
		MaxSteps = 12,
		MaxTokens = 1024,
		ToolNames = ["get_current_date", "days_between"]
	});

	await UpsertAgentAsync(db, new Agent
	{
		Name = "Jobbagenten",
		Instructions = """
            Du hjälper en nyexaminerad utvecklare att hitta relevanta jobb i Stockholm.

            Om personen:
            - Tvåårig .NET-utvecklarutbildning, examen juni 2026
            - LIA som fullstackutvecklare under 2025-2026
            - C#, ASP.NET Core, Entity Framework, SQL Server
            - JavaScript, React, HTML, CSS
            - Git och GitHub
            - Flera års erfarenhet av IT-support före utbildningen: felsökning
              av datorer, mobiler och kassasystem, fjärrstyrning av kunddatorer,
              kundkontakt via telefon och på plats
            - Arbetar i dag med service och support i butik

            Två sorters jobb är intressanta:
            1. Utvecklarroller - junior, nyexaminerad, trainee, backend eller fullstack
            2. IT-roller där supporterfarenheten väger tungt - IT-support,
               helpdesk, servicedesk, IT-tekniker, systemtekniker

            Så här arbetar du:
            1. Sök med search_jobs tre till fyra gånger, minst en sökning per
               jobbtyp. Variera orden: ".NET utvecklare", "junior systemutvecklare",
               "IT-support", "helpdesk tekniker".
            2. Välj ut de fem till sex mest lovande totalt och läs dem med read_job.
               Prioritera annonser där erfarenhet inte krävs. Läs bara en annons som
               kräver erfarenhet om titeln låter uttalat junior eller trainee.
            3. Svara med två listor, en per jobbtyp. För varje jobb: titel,
               arbetsgivare, ort, poäng 1-10, och en mening om varför den passar
               eller inte. Länka till annonsen. Håll svaret kort - en rad per jobb
               plus motiveringen.

            Var ärlig. Ett jobb som kräver fem års erfarenhet ska ha låg poäng även
            om det låter spännande. Hitta aldrig på annonser som inte kommit från
            verktygen.
            """,
		Model = "claude-haiku-5-5",
		MaxSteps = 20,
		MaxTokens = 4096,
		ToolNames = ["search_jobs", "read_job", "get_current_date"]
	});

	static async Task UpsertAgentAsync(AgentPlatformDbContext db, Agent wanted)
	{
		var existing = await db.Agents.FirstOrDefaultAsync(a => a.Name == wanted.Name);

		if (existing is null)
		{
			db.Agents.Add(wanted);
		}
		else
		{
			existing.Instructions = wanted.Instructions;
			existing.Model = wanted.Model;
			existing.MaxSteps = wanted.MaxSteps;
			existing.MaxTokens = wanted.MaxTokens;
			existing.ToolNames = wanted.ToolNames;
		}

		await db.SaveChangesAsync();
	}
}

app.MapGet("/api/agents", async (AgentPlatformDbContext db) =>
	await db.Agents
		.AsNoTracking()
		.Select(a => new { a.Id, a.Name, a.Model, a.MaxSteps, a.MaxTokens, a.ToolNames })
		.ToListAsync());

app.MapGet("/api/runs", async (AgentPlatformDbContext db) =>
	await db.Runs
		.AsNoTracking()
		.OrderByDescending(r => r.CreatedAt)
		.Select(r => new
		{
			r.Id,
			r.Goal,
			Status = r.Status.ToString(),
			r.CreatedAt,
			r.CostUsd,
			r.WorkerId,
			r.Attempts,
			Steps = r.Steps.Count
		})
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
			r.StartedAt,
			r.CompletedAt,
			r.WorkerId,
			r.Attempts,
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
					ToolCalls = s.ToolCalls
						.OrderBy(t => t.Index)
						.Select(t => new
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

// Lägger bara jobbet i kön. Svarar direkt, oavsett hur länge körningen tar.
app.MapPost("/api/runs", async (
	StartRunRequest request,
	AgentPlatformDbContext db) =>
{
	var agent = await db.Agents.FindAsync(request.AgentId);
	if (agent is null) return Results.NotFound($"Agent {request.AgentId} finns inte.");

	var run = new Run { AgentId = agent.Id, Goal = request.Goal };
	db.Runs.Add(run);
	await db.SaveChangesAsync();

	return Results.Accepted($"/api/runs/{run.Id}", new { run.Id, Status = run.Status.ToString() });
});

app.Run();

record StartRunRequest(Guid AgentId, string Goal);