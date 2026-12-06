namespace AgentPlatform.Core.Domain;

/// <summary>
/// Ett varv i agentloopen: ett anrop till modellen och vad det ledde till.
/// Det är de här raderna som blir spårningsvyn.
/// </summary>
public class RunStep
{
	public Guid Id { get; set; } = Guid.NewGuid();

	public Guid RunId { get; set; }
	public Run? Run { get; set; }

	/// <summary>1, 2, 3 … i ordning inom körningen.</summary>
	public int Number { get; set; }

	/// <summary>Texten modellen skrev, om den skrev någon.</summary>
	public string? AssistantText { get; set; }

	/// <summary>end_turn, tool_use, max_tokens …</summary>
	public string? StopReason { get; set; }

	public int InputTokens { get; set; }
	public int OutputTokens { get; set; }
	public int DurationMs { get; set; }

	public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

	public List<ToolCall> ToolCalls { get; set; } = [];
}