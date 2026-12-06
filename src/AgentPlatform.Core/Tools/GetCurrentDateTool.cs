using System.Text.Json.Nodes;

namespace AgentPlatform.Core.Tools;

public class GetCurrentDateTool : ITool
{
	public string Name => "get_current_date";

	public string Description =>
		"Ger dagens datum i formatet yyyy-MM-dd. Använd det när du behöver veta vilken dag det är idag.";

	public JsonObject InputSchema => new()
	{
		["type"] = "object",
		["properties"] = new JsonObject(),
		["required"] = new JsonArray()
	};

	public Task<ToolResult> ExecuteAsync(JsonObject input, CancellationToken ct) =>
		Task.FromResult(ToolResult.Ok(DateTime.Now.ToString("yyyy-MM-dd")));
}