using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Configuration;

const string Model = "claude-haiku-5-5";
const int MaxSteps = 8;                    // kostnadsspärr: loopen får aldrig skena
const decimal InputPricePerMillion = 0.10m;
const decimal OutputPricePerMillion = 0.50m;
const decimal UsdToSek = 10m;

// ── Nyckeln ──────────────────────────────────────────────────────────────────
var config = new ConfigurationBuilder().AddUserSecrets<Program>().Build();
var apiKey = config["Anthropic:ApiKey"];
if (string.IsNullOrWhiteSpace(apiKey))
{
	Console.WriteLine("Ingen API-nyckel hittad. Kolla UserSecretsId i csproj-filen.");
	return 1;
}

// ── Verktygen, så som MODELLEN får se dem ────────────────────────────────────
// Beskrivningarna är inte kommentarer. De är det enda modellen har att gå på
// när den avgör vilket verktyg som passar, så de ska skrivas som dokumentation.
var tools = new JsonArray
{
	new JsonObject
	{
		["name"] = "get_current_date",
		["description"] = "Ger dagens datum i formatet yyyy-MM-dd. Använd det när du behöver veta vilken dag det är idag.",
		["input_schema"] = new JsonObject
		{
			["type"] = "object",
			["properties"] = new JsonObject(),
			["required"] = new JsonArray()
		}
	},
	new JsonObject
	{
		["name"] = "days_between",
		["description"] = "Räknar antalet dagar mellan två datum. Båda datumen ska anges i formatet yyyy-MM-dd.",
		["input_schema"] = new JsonObject
		{
			["type"] = "object",
			["properties"] = new JsonObject
			{
				["from"] = new JsonObject { ["type"] = "string", ["description"] = "Startdatum, yyyy-MM-dd" },
				["to"] = new JsonObject { ["type"] = "string", ["description"] = "Slutdatum, yyyy-MM-dd" }
			},
			["required"] = new JsonArray { "from", "to" }
		}
	}
};

// ── Verktygen, så som de FAKTISKT körs ───────────────────────────────────────
static (string Result, bool IsError) RunTool(string name, JsonObject input)
{
	try
	{
		switch (name)
		{
			case "get_current_date":
				return (DateTime.Now.ToString("yyyy-MM-dd"), false);

			case "days_between":
				var from = DateTime.Parse(input["from"]!.GetValue<string>());
				var to = DateTime.Parse(input["to"]!.GetValue<string>());
				return (((int)(to - from).TotalDays).ToString(), false);

			default:
				return ($"Okänt verktyg: {name}", true);
		}
	}
	catch (Exception ex)
	{
		// Felet går tillbaka till modellen, som då kan försöka igen på annat sätt
		return ($"Verktyget misslyckades: {ex.Message}", true);
	}
}

// ── Konversationen ───────────────────────────────────────────────────────────
var goal = args.Length > 0
	? string.Join(' ', args)
	: "Hur många dagar är det kvar till julafton?";

var messages = new JsonArray
{
	new JsonObject { ["role"] = "user", ["content"] = goal }
};

using var http = new HttpClient();
http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
http.DefaultRequestHeaders.Add("anthropic-version", "2026-10-21");

var totalIn = 0;
var totalOut = 0;

Console.WriteLine($"Mål: {goal}");
Console.WriteLine();

// ── Själva agentloopen ───────────────────────────────────────────────────────
for (var step = 1; step <= MaxSteps; step++)
{
	Console.WriteLine($"── Steg {step} ────────────────────────────────────");

	var body = new JsonObject
	{
		["model"] = Model,
		["max_tokens"] = 1024,
		["tools"] = tools.DeepClone(),        // DeepClone: en JsonNode får bara ha en förälder
		["messages"] = messages.DeepClone()
	};

	var response = await http.PostAsync(
		"https://api.anthropic.com/v1/messages",
		new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json"));

	var raw = await response.Content.ReadAsStringAsync();

	if (!response.IsSuccessStatusCode)
	{
		Console.WriteLine($"Anropet misslyckades ({(int)response.StatusCode}):");
		Console.WriteLine(raw);
		return 1;
	}

	var result = JsonNode.Parse(raw)!.AsObject();

	var usage = result["usage"]!;
	totalIn += usage["input_tokens"]!.GetValue<int>();
	totalOut += usage["output_tokens"]!.GetValue<int>();

	var stopReason = result["stop_reason"]!.GetValue<string>();
	var content = result["content"]!.AsArray();

	// Modellen kan skriva text OCH be om verktyg i samma svar
	foreach (var block in content)
	{
		if (block!["type"]!.GetValue<string>() == "text")
			Console.WriteLine($"  [text] {block["text"]!.GetValue<string>()}");
	}

	// Klar? Då är vi ute.
	if (stopReason != "tool_use")
	{
		Console.WriteLine($"  [klar] stop_reason = {stopReason}");
		break;
	}

	// Modellens hela svarsturn måste tillbaka in i historiken, oförändrad,
	// annars tappar nästa anrop kopplingen till verktygsanropen.
	messages.Add(new JsonObject
	{
		["role"] = "assistant",
		["content"] = content.DeepClone()
	});

	// Kör varje begärt verktyg och samla ihop svaren
	var toolResults = new JsonArray();

	foreach (var block in content)
	{
		if (block!["type"]!.GetValue<string>() != "tool_use") continue;

		var id = block["id"]!.GetValue<string>();
		var name = block["name"]!.GetValue<string>();
		var input = block["input"]!.AsObject();

		Console.WriteLine($"  [anropar] {name}({input.ToJsonString()})");

		var (toolOutput, isError) = RunTool(name, input);

		Console.WriteLine($"  [svar]    {toolOutput}");

		var resultBlock = new JsonObject
		{
			["type"] = "tool_result",
			["tool_use_id"] = id,      // kopplar svaret till rätt anrop
			["content"] = toolOutput
		};
		if (isError) resultBlock["is_error"] = true;

		toolResults.Add(resultBlock);
	}

	// Verktygssvaren skickas tillbaka som ett användarmeddelande
	messages.Add(new JsonObject
	{
		["role"] = "user",
		["content"] = toolResults
	});

	if (step == MaxSteps)
		Console.WriteLine("  [stopp] Nådde taket för antal steg. Avbryter.");
}

// ── Kvittot ──────────────────────────────────────────────────────────────────
var costUsd = totalIn / 1_000_000m * InputPricePerMillion
			+ totalOut / 1_000_000m * OutputPricePerMillion;

Console.WriteLine();
Console.WriteLine($"Tokens in:  {totalIn}");
Console.WriteLine($"Tokens ut:  {totalOut}");
Console.WriteLine($"Kostnad:    {costUsd:F6} USD  (~{costUsd * UsdToSek * 100:F3} öre)");

return 0;