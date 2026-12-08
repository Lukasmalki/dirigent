namespace AgentPlatform.Core.Domain;

public enum RunStatus
{
	Pending = 0,
	Running = 1,
	Completed = 2,
	Failed = 3,
	Stopped = 4
}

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

	/// <summary>Vilken arbetare som håller körningen just nu. Enbart för felsökning.</summary>
	public string? WorkerId { get; set; }

	/// <summary>
	/// Arbetarens "jag lever"-stämpel. Förnyas efter varje steg. Passerar den
	/// utan att förnyas har arbetaren dött, och körningen får plockas av någon annan.
	/// </summary>
	public DateTimeOffset? LeaseExpiresAt { get; set; }

	/// <summary>Antal gånger körningen plockats ur kön. Skydd mot evig omstart.</summary>
	public int Attempts { get; set; }

	public int InputTokens { get; set; }
	public int OutputTokens { get; set; }
	public decimal CostUsd { get; set; }

	public string? Error { get; set; }

	public List<RunStep> Steps { get; set; } = [];
}