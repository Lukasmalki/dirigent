using System.Diagnostics;
using System.Text.Json.Nodes;
using AgentPlatform.Core.Data;
using AgentPlatform.Core.Domain;
using AgentPlatform.Core.Models;
using AgentPlatform.Core.Tools;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AgentPlatform.Core.Running;

/// <summary>
/// Samma loop som i playground, men varje varv skrivs till databasen innan
/// nästa anrop görs. Det är den detaljen som gör körningen återupptagbar.
/// </summary>
public class AgentRunner(
	AgentPlatformDbContext db,
	IModelClient model,
	ToolRegistry tools,
	ILogger<AgentRunner> logger)
{
	public async Task ExecuteAsync(Guid runId, CancellationToken ct = default)
	{
		var run = await db.Runs
			.Include(r => r.Agent)
			.FirstOrDefaultAsync(r => r.Id == runId, ct)
			?? throw new InvalidOperationException($"Körning {runId} finns inte.");

		var agent = run.Agent!;

		run.Status = RunStatus.Running;
		run.StartedAt = DateTimeOffset.UtcNow;
		await db.SaveChangesAsync(ct);

		var messages = new JsonArray
		{
			new JsonObject { ["role"] = "user", ["content"] = run.Goal }
		};

		var toolSchema = tools.BuildSchema(agent.ToolNames);

		try
		{
			for (var number = 1; number <= agent.MaxSteps; number++)
			{
				var watch = Stopwatch.StartNew();

				var response = await model.SendAsync(
					new ModelRequest(agent.Model, agent.Instructions, messages, toolSchema), ct);

				watch.Stop();

				var step = new RunStep
				{
					RunId = run.Id,
					Number = number,
					AssistantText = response.Text,
					StopReason = response.StopReason,
					InputTokens = response.InputTokens,
					OutputTokens = response.OutputTokens,
					DurationMs = (int)watch.ElapsedMilliseconds
				};
				db.RunSteps.Add(step);

				run.InputTokens += response.InputTokens;
				run.OutputTokens += response.OutputTokens;

				// Inga verktyg begärda? Då är agenten klar.
				if (response.StopReason != "tool_use")
				{
					await FinishAsync(run, RunStatus.Completed, null, ct);
					return;
				}

				// Modellens svarsturn måste tillbaka oförändrad
				messages.Add(new JsonObject
				{
					["role"] = "assistant",
					["content"] = response.RawContent.DeepClone()
				});

				var toolResults = new JsonArray();

				foreach (var call in response.ToolCalls)
				{
					var toolWatch = Stopwatch.StartNew();
					var result = await RunToolAsync(agent, call, ct);
					toolWatch.Stop();

					step.ToolCalls.Add(new ToolCall
					{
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

				// Checkpoint. Härifrån kan en omstart ta vid.
				await db.SaveChangesAsync(ct);
			}

			await FinishAsync(run, RunStatus.Stopped,
				$"Nådde taket på {agent.MaxSteps} steg.", ct);
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Körning {RunId} misslyckades", run.Id);
			await FinishAsync(run, RunStatus.Failed, ex.Message, ct);
		}
	}

	private async Task<ToolResult> RunToolAsync(Agent agent, ModelToolCall call, CancellationToken ct)
	{
		// Modellen fick bara se tillåtna verktyg, men lita aldrig på det.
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
		run.CostUsd = ModelPricing.CostUsd(run.Agent!.Model, run.InputTokens, run.OutputTokens);

		await db.SaveChangesAsync(ct);
	}
}