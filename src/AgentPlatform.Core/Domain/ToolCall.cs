namespace AgentPlatform.Core.Domain;

public class ToolCall
{
	public Guid Id { get; set; } = Guid.NewGuid();

	public Guid RunStepId { get; set; }
	public RunStep? RunStep { get; set; }

	/// <summary>Ordningen inom steget. Guid-id:n sorterar inte kronologiskt.</summary>
	public int Index { get; set; }

	/// <summary>Modellens eget id för anropet. Svaret måste märkas med det.</summary>
	public required string ToolUseId { get; set; }

	public required string ToolName { get; set; }
	public required string InputJson { get; set; }

	public string? OutputText { get; set; }
	public bool IsError { get; set; }
	public int DurationMs { get; set; }
}