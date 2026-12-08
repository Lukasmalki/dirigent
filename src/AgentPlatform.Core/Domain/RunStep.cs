namespace AgentPlatform.Core.Domain;

public class RunStep
{
	public Guid Id { get; set; } = Guid.NewGuid();

	public Guid RunId { get; set; }
	public Run? Run { get; set; }

	public int Number { get; set; }

	public string? AssistantText { get; set; }
	public string? StopReason { get; set; }

	/// <summary>
	/// Modellens svar i original. Krävs för att kunna bygga om konversationen
	/// efter en krasch — en omskriven version duger inte, modellen måste få
	/// tillbaka exakt det den själv skickade.
	/// </summary>
	public string? RawContentJson { get; set; }

	public int InputTokens { get; set; }
	public int OutputTokens { get; set; }
	public int DurationMs { get; set; }

	public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

	public List<ToolCall> ToolCalls { get; set; } = [];
}