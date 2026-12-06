namespace AgentPlatform.Core.Domain;

public enum RunStatus
{
	Pending = 0,
	Running = 1,
	Completed = 2,
	Failed = 3,
	Stopped = 4
}

/// <summary>
/// En körning: ett mål som lämnats till en agent. Status gör den till en
/// tillståndsmaskin i databasen i stället för en loop i minnet, och det är
/// grunden för att en körning ska överleva en omstart.
/// </summary>
public class Run
{
	public Guid Id { get; set; } = Guid.NewGuid();

	public Guid AgentId { get; set; }
	public Agent? Agent { get; set; }

	public required string Goal { get; set; }

	public RunStatus Status { get; set; } = RunStatus.Pending;

	public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
	public DateTimeOffset? StartedAt { get; set; }
	public DateTimeOffset? CompletedAt { get; set; }

	public int InputTokens { get; set; }
	public int OutputTokens { get; set; }
	public decimal CostUsd { get; set; }

	public string? Error { get; set; }

	public List<RunStep> Steps { get; set; } = [];
}