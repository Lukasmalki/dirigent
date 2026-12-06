namespace AgentPlatform.Core.Models;

public class AnthropicOptions
{
	public const string SectionName = "Anthropic";

	public string ApiKey { get; set; } = "";
	public string BaseUrl { get; set; } = "https://api.anthropic.com/";
	public string ApiVersion { get; set; } = "2026-10-21";
}