using System.Text.Json.Nodes;

namespace AgentPlatform.Core.Tools;

/// <summary>
/// Slår upp verktyg på namn och bygger den schema-array som skickas till modellen.
/// Alla ITool som registrerats i DI hamnar här automatiskt.
/// </summary>
public class ToolRegistry
{
	private readonly Dictionary<string, ITool> _tools;

	public ToolRegistry(IEnumerable<ITool> tools)
	{
		_tools = tools.ToDictionary(t => t.Name, StringComparer.Ordinal);
	}

	public IReadOnlyCollection<string> AllNames => _tools.Keys;

	public ITool? Find(string name) => _tools.GetValueOrDefault(name);

	/// <summary>
	/// Bara de verktyg agenten faktiskt får använda skickas med. Varje verktyg
	/// kostar tokens i varje anrop, så det här är både säkerhet och plånbok.
	/// </summary>
	public JsonArray BuildSchema(IEnumerable<string> allowedNames)
	{
		var array = new JsonArray();

		foreach (var name in allowedNames)
		{
			if (!_tools.TryGetValue(name, out var tool)) continue;

			array.Add(new JsonObject
			{
				["name"] = tool.Name,
				["description"] = tool.Description,
				["input_schema"] = tool.InputSchema
			});
		}

		return array;
	}
}