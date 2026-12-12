using System.Text.Json.Nodes;

namespace AgentPlatform.Core.Tools.JobTech;

/// <summary>
/// Tunn klient mot Arbetsförmedlingens öppna JobSearch-API.
/// Ingen nyckel behövs, och annonserna är CC0.
///
/// Tar IHttpClientFactory i stället för en HttpClient, eftersom verktygen
/// lever som singletons och en injicerad HttpClient hade blivit en
/// captive dependency.
/// </summary>
public class JobTechClient(IHttpClientFactory factory)
{
	public const string HttpClientName = "jobtech";

	public async Task<JsonObject> SearchAsync(string query, int limit, CancellationToken ct)
	{
		var url = $"search?q={Uri.EscapeDataString(query)}&limit={limit}";
		return await GetAsync(url, ct);
	}

	public async Task<JsonObject> GetAdAsync(string id, CancellationToken ct)
	{
		return await GetAsync($"ad/{Uri.EscapeDataString(id)}", ct);
	}

	private async Task<JsonObject> GetAsync(string url, CancellationToken ct)
	{
		using var http = factory.CreateClient(HttpClientName);
		using var response = await http.GetAsync(url, ct);

		var raw = await response.Content.ReadAsStringAsync(ct);

		if (!response.IsSuccessStatusCode)
			throw new HttpRequestException($"JobTech svarade {(int)response.StatusCode}: {raw}");

		return JsonNode.Parse(raw)?.AsObject()
			?? throw new HttpRequestException("JobTech svarade med tomt innehåll.");
	}
}