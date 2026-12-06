using System.Text.Json.Nodes;

namespace AgentPlatform.Core.Tools;

public class DaysBetweenTool : ITool
{
	public string Name => "days_between";

	public string Description =>
		"Räknar antalet dagar mellan två datum. Båda datumen ska anges i formatet yyyy-MM-dd.";

	public JsonObject InputSchema => new()
	{
		["type"] = "object",
		["properties"] = new JsonObject
		{
			["from"] = new JsonObject { ["type"] = "string", ["description"] = "Startdatum, yyyy-MM-dd" },
			["to"] = new JsonObject { ["type"] = "string", ["description"] = "Slutdatum, yyyy-MM-dd" }
		},
		["required"] = new JsonArray { "from", "to" }
	};

	public Task<ToolResult> ExecuteAsync(JsonObject input, CancellationToken ct)
	{
		var fromRaw = input["from"]?.GetValue<string>();
		var toRaw = input["to"]?.GetValue<string>();

		// Felet går tillbaka till modellen, som då kan rätta sig själv
		if (!DateTime.TryParse(fromRaw, out var from))
			return Task.FromResult(ToolResult.Error($"Kunde inte tolka 'from': {fromRaw}"));

		if (!DateTime.TryParse(toRaw, out var to))
			return Task.FromResult(ToolResult.Error($"Kunde inte tolka 'to': {toRaw}"));

		return Task.FromResult(ToolResult.Ok(((int)(to - from).TotalDays).ToString()));
	}
}