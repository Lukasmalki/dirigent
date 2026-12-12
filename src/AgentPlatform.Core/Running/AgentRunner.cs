using System.Diagnostics;
using System.Text.Json.Nodes;
using AgentPlatform.Core.Data;
using AgentPlatform.Core.Domain;
using AgentPlatform.Core.Models;
using AgentPlatform.Core.Tools;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AgentPlatform.Core.Running;

/// <summary>
/// Samma loop som i playground, men varje varv skrivs till databasen innan
/// nästa anrop görs. Det är den detaljen som gör körningen återupptagbar.
/// </summary>
public class AgentRunner(
	AgentPlatformDbContext db,
	IModelClient model,
	ToolRegistry tools,
	IOptions<WorkerOptions> workerOptions,
	ILogger<AgentRunner> logger)
{
	public async Task ExecuteAsync(Guid runId, CancellationToken ct = default)
	{
		var run = await db.Runs
			.Include(r => r.Agent)
			.FirstOrDefaultAsync(r => r.Id == runId, ct)
			?? throw new InvalidOperationException($"Körning {runId} finns inte.");

		var agent = run.Agent!;

		var messages = await RebuildHistoryAsync(run, ct);
		var completedSteps = (messages.Count - 1) / 2;

		if (completedSteps > 0)
			logger.LogInformation(
				"Återupptar körning {RunId} efter steg {Step}", run.Id, completedSteps);

		var toolSchema = tools.BuildSchema(agent.ToolNames);

		try
		{
			for (var number = completedSteps + 1; number <= agent.MaxSteps; number++)
			{
				var watch = Stopwatch.StartNew();

				var response = await model.SendAsync(
					new ModelRequest(agent.Model, agent.Instructions, messages, toolSchema, agent.MaxTokens),
					ct);

				watch.Stop();

				var step = new RunStep
				{
					RunId = run.Id,
					Number = number,
					AssistantText = response.Text,
					StopReason = response.StopReason,
					RawContentJson = response.RawContent.ToJsonString(),
					InputTokens = response.InputTokens,
					OutputTokens = response.OutputTokens,
					DurationMs = (int)watch.ElapsedMilliseconds
				};
				db.RunSteps.Add(step);

				run.InputTokens += response.InputTokens;
				run.OutputTokens += response.OutputTokens;

				// Avklippt mitt i. Svaret går inte att lita på, så det är inte "klart".
				if (response.StopReason == "max_tokens")
				{
					await FinishAsync(run, RunStatus.Stopped,
						$"Modellens svar klipptes av vid {agent.MaxTokens} tokens. Höj MaxTokens på agenten.",
						ct);
					return;
				}

				// Inga verktyg begärda, och inte avklippt? Då är agenten klar.
				if (response.StopReason != "tool_use")
				{
					await FinishAsync(run, RunStatus.Completed, null, ct);
					return;
				}

				messages.Add(new JsonObject
				{
					["role"] = "assistant",
					["content"] = response.RawContent.DeepClone()
				});

				var toolResults = new JsonArray();
				var index = 0;

				foreach (var call in response.ToolCalls)
				{
					var toolWatch = Stopwatch.StartNew();
					var result = await RunToolAsync(agent, call, ct);
					toolWatch.Stop();

					step.ToolCalls.Add(new ToolCall
					{
						Index = index++,
						ToolUseId = call.Id,
						ToolName = call.Name,
						InputJson = call.Input.ToJsonString(),
						OutputText = result.Output,
						IsError = result.IsError,
						DurationMs = (int)toolWatch.ElapsedMilliseconds
					});

					var block = new JsonObject
					{
						["type"] = "tool_result",
						["tool_use_id"] = call.Id,
						["content"] = result.Output
					};
					if (result.IsError) block["is_error"] = true;

					toolResults.Add(block);
				}

				messages.Add(new JsonObject { ["role"] = "user", ["content"] = toolResults });

				run.LeaseExpiresAt = DateTimeOffset.UtcNow.Add(workerOptions.Value.LeaseDuration);
				await db.SaveChangesAsync(ct);
			}

			await FinishAsync(run, RunStatus.Stopped,
				$"Nådde taket på {agent.MaxSteps} steg.", ct);
		}
		catch (OperationCanceledException)
		{
			logger.LogInformation("Körning {RunId} avbröts av nedstängning", run.Id);
			throw;
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Körning {RunId} misslyckades", run.Id);
			await FinishAsync(run, RunStatus.Failed, ex.Message, ct);
		}
	}

	/// <summary>
	/// Återskapar meddelandehistoriken ur databasen. Modellen måste få tillbaka
	/// exakt de svarsblock den själv skickade, och varje verktygssvar måste
	/// bära samma tool_use_id som anropet hade.
	/// </summary>
	private async Task<JsonArray> RebuildHistoryAsync(Run run, CancellationToken ct)
	{
		var messages = new JsonArray
		{
			new JsonObject { ["role"] = "user", ["content"] = run.Goal }
		};

		var steps = await db.RunSteps
			.AsNoTracking()
			.Include(s => s.ToolCalls)
			.Where(s => s.RunId == run.Id)
			.OrderBy(s => s.Number)
			.ToListAsync(ct);

		foreach (var step in steps)
		{
			if (step.RawContentJson is null || step.ToolCalls.Count == 0) continue;

			messages.Add(new JsonObject
			{
				["role"] = "assistant",
				["content"] = JsonNode.Parse(step.RawContentJson)
			});

			var results = new JsonArray();

			foreach (var call in step.ToolCalls.OrderBy(c => c.Index))
			{
				var block = new JsonObject
				{
					["type"] = "tool_result",
					["tool_use_id"] = call.ToolUseId,
					["content"] = call.OutputText ?? ""
				};
				if (call.IsError) block["is_error"] = true;

				results.Add(block);
			}

			messages.Add(new JsonObject { ["role"] = "user", ["content"] = results });
		}

		return messages;
	}

	private async Task<ToolResult> RunToolAsync(Agent agent, ModelToolCall call, CancellationToken ct)
	{
		if (!agent.ToolNames.Contains(call.Name))
			return ToolResult.Error($"Agenten har inte tillgång till verktyget '{call.Name}'.");

		var tool = tools.Find(call.Name);
		if (tool is null)
			return ToolResult.Error($"Verktyget '{call.Name}' finns inte.");

		try
		{
			return await tool.ExecuteAsync(call.Input, ct);
		}
		catch (Exception ex)
		{
			logger.LogWarning(ex, "Verktyget {Tool} kastade", call.Name);
			return ToolResult.Error($"Verktyget misslyckades: {ex.Message}");
		}
	}

	private async Task FinishAsync(Run run, RunStatus status, string? error, CancellationToken ct)
	{
		run.Status = status;
		run.Error = error;
		run.CompletedAt = DateTimeOffset.UtcNow;
		run.LeaseExpiresAt = null;
		run.WorkerId = null;
		run.CostUsd = ModelPricing.CostUsd(run.Agent!.Model, run.InputTokens, run.OutputTokens);

		await db.SaveChangesAsync(ct);
	}
}