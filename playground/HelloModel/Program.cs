using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;

// ── Nyckeln läses från user-secrets, aldrig från koden ────────────────────────
var config = new ConfigurationBuilder()
	.AddUserSecrets<Program>()
	.Build();

var apiKey = config["Anthropic:ApiKey"];
if (string.IsNullOrWhiteSpace(apiKey))
{
	Console.WriteLine("Ingen API-nyckel hittad.");
	Console.WriteLine("Kör: dotnet user-secrets set \"Anthropic:ApiKey\" \"sk-ant-...\"");
	return 1;
}

// ── Det vi skickar ───────────────────────────────────────────────────────────
const string Model = "claude-haiku-5-5";

var question = args.Length > 0
	? string.Join(' ', args)
	: "Förklara vad en token är, på två meningar.";

var requestBody = new
{
	model = Model,
	max_tokens = 300,
	messages = new[]
	{
		new { role = "user", content = question }
	}
};

var json = JsonSerializer.Serialize(requestBody);

Console.WriteLine("── Det här skickar vi ──────────────────────────────");
Console.WriteLine(json);
Console.WriteLine();

// ── Anropet ──────────────────────────────────────────────────────────────────
using var http = new HttpClient();
http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
http.DefaultRequestHeaders.Add("anthropic-version", "2026-10-21");

var response = await http.PostAsync(
	"https://api.anthropic.com/v1/messages",
	new StringContent(json, Encoding.UTF8, "application/json"));

var raw = await response.Content.ReadAsStringAsync();

if (!response.IsSuccessStatusCode)
{
	Console.WriteLine($"Anropet misslyckades ({(int)response.StatusCode}):");
	Console.WriteLine(raw);
	return 1;
}

Console.WriteLine("── Det här får vi tillbaka ─────────────────────────");
Console.WriteLine(raw);
Console.WriteLine();

// ── Plocka isär svaret ───────────────────────────────────────────────────────
using var doc = JsonDocument.Parse(raw);
var root = doc.RootElement;

var text = root.GetProperty("content")[0].GetProperty("text").GetString();
var usage = root.GetProperty("usage");
var inputTokens = usage.GetProperty("input_tokens").GetInt32();
var outputTokens = usage.GetProperty("output_tokens").GetInt32();

// Priser för Haiku 5.5, USD per miljon tokens
const decimal InputPricePerMillion = 0.10m;
const decimal OutputPricePerMillion = 0.50m;
const decimal UsdToSek = 10m; // grov kurs, bara för att få en känsla

var costUsd = inputTokens / 1_000_000m * InputPricePerMillion
			+ outputTokens / 1_000_000m * OutputPricePerMillion;

Console.WriteLine("── Sammanfattning ──────────────────────────────────");
Console.WriteLine($"Fråga:      {question}");
Console.WriteLine();
Console.WriteLine(text);
Console.WriteLine();
Console.WriteLine($"Tokens in:  {inputTokens}");
Console.WriteLine($"Tokens ut:  {outputTokens}");
Console.WriteLine($"Kostnad:    {costUsd:F6} USD  (~{costUsd * UsdToSek * 100:F3} öre)");

return 0;