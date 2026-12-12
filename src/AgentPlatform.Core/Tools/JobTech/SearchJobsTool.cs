using System.Text;
using System.Text.Json.Nodes;

namespace AgentPlatform.Core.Tools.JobTech;

/// <summary>
/// Söker annonser och returnerar en kort lista. Medvetet utan annonstext —
/// tio fullständiga annonser hade varit tiotusentals tokens i varje
/// efterföljande steg. Modellen får en lista, väljer själv, och läser
/// de intressanta med read_job.
/// </summary>
public class SearchJobsTool(JobTechClient client) : ITool
{
	public string Name => "search_jobs";

	public string Description =>
		"Söker lediga jobb i Arbetsförmedlingens Platsbanken. Returnerar annons-id, " +
		"titel, arbetsgivare, ort, datum och om tidigare erfarenhet krävs — men inte " +
		"annonstexten. Använd read_job för att läsa en enskild annons.";

	public JsonObject InputSchema => new()
	{
		["type"] = "object",
		["properties"] = new JsonObject
		{
			["query"] = new JsonObject
			{
				["type"] = "string",
				["description"] = "Fritextsökning, till exempel '.NET utvecklare' eller 'IT-support'"
			},
			["location"] = new JsonObject
			{
				["type"] = "string",
				["description"] = "Valfri ort eller region, till exempel 'Stockholm'"
			},
			["limit"] = new JsonObject
			{
				["type"] = "integer",
				["description"] = "Antal träffar att visa, 1–20. Standard 10."
			}
		},
		["required"] = new JsonArray { "query" }
	};

	public async Task<ToolResult> ExecuteAsync(JsonObject input, CancellationToken ct)
	{
		var query = input["query"]?.GetValue<string>();
		if (string.IsNullOrWhiteSpace(query))
			return ToolResult.Error("Parametern 'query' saknas.");

		var location = input["location"]?.GetValue<string>();
		if (!string.IsNullOrWhiteSpace(location))
			query = $"{query} {location}";

		var limit = Math.Clamp(input["limit"]?.GetValue<int>() ?? 10, 1, 20);

		JsonObject result;
		try
		{
			result = await client.SearchAsync(query, limit, ct);
		}
		catch (HttpRequestException ex)
		{
			return ToolResult.Error($"Sökningen misslyckades: {ex.Message}");
		}

		var hits = result["hits"]?.AsArray();
		var total = result["total"]?["value"]?.GetValue<int>() ?? hits?.Count ?? 0;

		if (hits is null || hits.Count == 0)
			return ToolResult.Ok($"Inga träffar för '{query}'.");

		var text = new StringBuilder();
		text.AppendLine($"Hittade {total} annonser. Visar {hits.Count}:");
		text.AppendLine();

		foreach (var hit in hits)
		{
			if (hit is null) continue;

			var id = hit["id"]?.GetValue<string>() ?? "okänt";
			var headline = hit["headline"]?.GetValue<string>() ?? "(ingen rubrik)";
			var employer = hit["employer"]?["name"]?.GetValue<string>() ?? "okänd arbetsgivare";
			var municipality = hit["workplace_address"]?["municipality"]?.GetValue<string>() ?? "okänd ort";
			var published = Shorten(hit["publication_date"]?.GetValue<string>());
			var deadline = Shorten(hit["application_deadline"]?.GetValue<string>());

			// Avgörande för en nyexaminerad: slipp läsa annonser som kräver erfarenhet
			var experience = hit["experience_required"]?.GetValue<bool>() == true
				? "erfarenhet krävs"
				: "ingen erfarenhet krävd";

			text.AppendLine($"[{id}] {headline} — {experience}");
			text.AppendLine($"  {employer} · {municipality} · publicerad {published} · sista ansökan {deadline}");
		}

		return ToolResult.Ok(text.ToString());
	}

	/// <summary>2026-12-01T09:00:00 blir 2026-12-01. Sparar tokens.</summary>
	private static string Shorten(string? timestamp) =>
		string.IsNullOrWhiteSpace(timestamp) ? "okänt" : timestamp.Split('T')[0];
}