using System.Text;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;

namespace AgentPlatform.Core.Models;

/// <summary>
/// Allt som vet hur Anthropics API ser ut bor här. Byter du leverantör
/// skriver du en ny IModelClient och rör ingenting annat.
/// </summary>
public class AnthropicModelClient(HttpClient http) : IModelClient
{
	public async Task<ModelResponse> SendAsync(ModelRequest request, CancellationToken ct)
	{
		var body = new JsonObject
		{
			["model"] = request.Model,
			["max_tokens"] = request.MaxTokens,
			["messages"] = request.Messages.DeepClone(),
			["tools"] = request.Tools.DeepClone()
		};

		if (!string.IsNullOrWhiteSpace(request.System))
			body["system"] = request.System;

		using var content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json");
		using var response = await http.PostAsync("v1/messages", content, ct);

		var raw = await response.Content.ReadAsStringAsync(ct);

		if (!response.IsSuccessStatusCode)
			throw new ModelCallException($"Modellanropet misslyckades ({(int)response.StatusCode}): {raw}");

		var json = JsonNode.Parse(raw)!.AsObject();

		var stopReason = json["stop_reason"]?.GetValue<string>() ?? "unknown";
		var blocks = json["content"]!.AsArray();
		var usage = json["usage"]!;

		var texts = new List<string>();
		var calls = new List<ModelToolCall>();

		foreach (var block in blocks)
		{
			switch (block?["type"]?.GetValue<string>())
			{
				case "text":
					texts.Add(block["text"]!.GetValue<string>());
					break;

				case "tool_use":
					calls.Add(new ModelToolCall(
						block["id"]!.GetValue<string>(),
						block["name"]!.GetValue<string>(),
						block["input"]!.DeepClone().AsObject()));
					break;
			}
		}

		return new ModelResponse(
			stopReason,
			texts.Count > 0 ? string.Join("\n\n", texts) : null,
			calls,
			blocks.DeepClone().AsArray(),
			usage["input_tokens"]!.GetValue<int>(),
			usage["output_tokens"]!.GetValue<int>());
	}
}