using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AgentPlatform.Core.Running;

/// <summary>
/// Bakgrundsarbetaren. Kör flera loopar parallellt, var och en plockar ett
/// jobb i taget. Den vet ingenting om agenter eller modeller — den bara
/// tömmer kön.
/// </summary>
public class RunWorker(
	IServiceScopeFactory scopes,
	IOptions<WorkerOptions> options,
	ILogger<RunWorker> logger) : BackgroundService
{
	private readonly string _workerId = $"{Environment.MachineName}:{Environment.ProcessId}";

	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		var config = options.Value;

		if (!config.Enabled)
		{
			logger.LogInformation("Arbetaren är avstängd");
			return;
		}

		logger.LogInformation(
			"Arbetare {WorkerId} startar med {Concurrency} parallella loopar",
			_workerId, config.Concurrency);

		// En uppstädning direkt: hittar körningar som hängde sig när processen dog
		await ReleaseExpiredAsync(stoppingToken);

		var loops = Enumerable
			.Range(1, config.Concurrency)
			.Select(slot => LoopAsync(slot, stoppingToken));

		await Task.WhenAll(loops);
	}

	private async Task LoopAsync(int slot, CancellationToken ct)
	{
		var idleRounds = 0;

		while (!ct.IsCancellationRequested)
		{
			try
			{
				var didWork = await TryRunOneAsync(slot, ct);

				if (didWork)
				{
					idleRounds = 0;
					continue;
				}

				idleRounds++;

				// Var tionde tomma varv: leta efter övergivna körningar
				if (idleRounds % 10 == 0)
					await ReleaseExpiredAsync(ct);

				await Task.Delay(options.Value.PollInterval, ct);
			}
			catch (OperationCanceledException)
			{
				break;
			}
			catch (Exception ex)
			{
				// En trasig körning får aldrig döda arbetaren
				logger.LogError(ex, "Loop {Slot} snubblade", slot);
				await Task.Delay(options.Value.PollInterval, ct);
			}
		}
	}

	private async Task<bool> TryRunOneAsync(int slot, CancellationToken ct)
	{
		using var scope = scopes.CreateScope();

		var queue = scope.ServiceProvider.GetRequiredService<RunQueue>();
		var runner = scope.ServiceProvider.GetRequiredService<AgentRunner>();

		var runId = await queue.ClaimNextAsync(_workerId, options.Value.LeaseDuration, ct);
		if (runId is null) return false;

		logger.LogInformation("Loop {Slot} plockade körning {RunId}", slot, runId);

		await runner.ExecuteAsync(runId.Value, ct);

		return true;
	}

	private async Task ReleaseExpiredAsync(CancellationToken ct)
	{
		using var scope = scopes.CreateScope();
		var queue = scope.ServiceProvider.GetRequiredService<RunQueue>();

		var released = await queue.ReleaseExpiredAsync(options.Value.MaxAttempts, ct);

		if (released > 0)
			logger.LogWarning("Lade tillbaka {Count} övergivna körningar i kön", released);
	}
}