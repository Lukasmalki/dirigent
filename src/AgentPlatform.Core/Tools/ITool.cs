using System.Text.Json.Nodes;

namespace AgentPlatform.Core.Tools;

/// <summary>
/// Ett verktyg agenten kan anropa. Allt en implementation behöver göra är att
/// beskriva sig själv och kunna köras — registreringen sköter resten.
/// </summary>
public interface ITool
{
	/// <summary>Namnet modellen anropar. Små bokstäver och understreck.</summary>
	string Name { get; }

	/// <summary>
	/// Det enda modellen har att gå på när den väljer verktyg.
	/// Skriv den som dokumentation, inte som en kommentar till dig själv.
	/// </summary>
	string Description { get; }

	/// <summary>JSON Schema för argumenten.</summary>
	JsonObject InputSchema { get; }

	Task<ToolResult> ExecuteAsync(JsonObject input, CancellationToken ct);
}

public record ToolResult(string Output, bool IsError = false)
{
	public static ToolResult Ok(string output) => new(output);
	public static ToolResult Error(string message) => new(message, true);
}