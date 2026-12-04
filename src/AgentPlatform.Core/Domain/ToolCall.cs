namespace AgentPlatform.Core.Domain;

/// <summary>
/// Ett verktyg som modellen bad om, och vad det svarade.
/// Sparas separat eftersom ett enda steg kan innehålla flera anrop.
/// </summary>
public class ToolCall
{
	public Guid Id { get; set; } = Guid.NewGuid();

	public Guid RunStepId { get; set; }
	public RunStep? RunStep { get; set; }

	public required string ToolName { get; set; }

	/// <summary>Argumenten modellen skickade, som JSON.</summary>
	public required string InputJson { get; set; }

	public string? OutputText { get; set; }

	public bool IsError { get; set; }

	public int DurationMs { get; set; }
}