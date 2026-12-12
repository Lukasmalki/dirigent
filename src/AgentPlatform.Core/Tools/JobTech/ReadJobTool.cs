using System.Text;
using System.Text.Json.Nodes;

namespace AgentPlatform.Core.Tools.JobTech;

public class ReadJobTool(JobTechClient client) : ITool
{
	/// <summary>
	/// Annonstexter kan vara flera tusen ord. Taket håller kostnaden nere,
	/// eftersom allt som läses följer med i varje efterföljande steg.
	/// </summary>
	private const int MaxDescriptionChars = 6000;

	public string Name => "read_job";

	public string Description =>
		"Hämtar en hel jobbannons från Platsbanken med beskrivning, krav, " +
		"arbetsgivare och ansökningslänk. Ta annons-id från search_jobs.";

	public JsonObject InputSchema => new()
	{
		["type"] = "object",
		["properties"] = new JsonObject
		{
			["id"] = new JsonObject
			{
				["type"] = "string",
				["description"] = "Annonsens id, exakt som det stod inom hakparentes i search_jobs"
			}
		},
		["required"] = new JsonArray { "id" }
	};

	public async Task<ToolResult> ExecuteAsync(JsonObject input, CancellationToken ct)
	{
		var id = input["id"]?.GetValue<string>();
		if (string.IsNullOrWhiteSpace(id))
			return ToolResult.Error("Parametern 'id' saknas.");

		JsonObject ad;
		try
		{
			ad = await client.GetAdAsync(id, ct);
		}
		catch (HttpRequestException ex)
		{
			return ToolResult.Error($"Kunde inte hämta annons {id}: {ex.Message}");
		}

		var text = new StringBuilder();

		text.AppendLine($"Titel: {ad["headline"]?.GetValue<string>() ?? "okänd"}");
		text.AppendLine($"Arbetsgivare: {ad["employer"]?["name"]?.GetValue<string>() ?? "okänd"}");
		text.AppendLine($"Ort: {ad["workplace_address"]?["municipality"]?.GetValue<string>() ?? "okänd"}");
		text.AppendLine($"Yrke: {ad["occupation"]?["label"]?.GetValue<string>() ?? "okänt"}");
		text.AppendLine($"Område: {ad["occupation_field"]?["label"]?.GetValue<string>() ?? "okänt"}");
		text.AppendLine($"Anställningsform: {ad["employment_type"]?["label"]?.GetValue<string>() ?? "okänd"}");
		text.AppendLine($"Omfattning: {ad["working_hours_type"]?["label"]?.GetValue<string>() ?? "okänd"}");
		text.AppendLine($"Erfarenhet krävs: {(ad["experience_required"]?.GetValue<bool>() == true ? "ja" : "nej")}");
		text.AppendLine($"Sista ansökningsdag: {ad["application_deadline"]?.GetValue<string>() ?? "okänd"}");
		text.AppendLine($"Annons: {ad["webpage_url"]?.GetValue<string>() ?? "–"}");
		text.AppendLine($"Ansök via: {ad["application_details"]?["url"]?.GetValue<string>() ?? "se annonsen"}");
		text.AppendLine();

		var description = ad["description"]?["text"]?.GetValue<string>() ?? "(ingen beskrivning)";

		if (description.Length > MaxDescriptionChars)
			description = description[..MaxDescriptionChars] + "\n\n[...texten är avkortad]";

		text.AppendLine("Beskrivning:");
		text.AppendLine(description);

		return ToolResult.Ok(text.ToString());
	}
}