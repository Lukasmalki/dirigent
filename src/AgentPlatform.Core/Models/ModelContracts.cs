using System.Text.Json.Nodes;

namespace AgentPlatform.Core.Models;

public record ModelToolCall(string Id, string Name, JsonObject Input);

public record ModelRequest(
	string Model,
	string? System,
	JsonArray Messages,
	JsonArray Tools,
	int MaxTokens = 1024);

public record ModelResponse(
	string StopReason,
	string? Text,
	IReadOnlyList<ModelToolCall> ToolCalls,
	/// <summary>Modellens svar oförändrat — måste tillbaka in i historiken.</summary>
	JsonArray RawContent,
	int InputTokens,
	int OutputTokens);

public class ModelCallException(string message) : Exception(message);

public interface IModelClient
{
	Task<ModelResponse> SendAsync(ModelRequest request, CancellationToken ct);
}