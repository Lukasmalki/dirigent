namespace AgentPlatform.Core.Models;

/// <summary>
/// USD per miljon tokens. Handmatad tabell — priser ändras, så den här
/// behöver ses över då och då. Okänd modell ger 0 i stället för krasch.
/// </summary>
public static class ModelPricing
{
	private static readonly Dictionary<string, (decimal Input, decimal Output)> Table = new()
	{
		["claude-haiku-5-5"] = (0.10m, 0.50m),
		["claude-sonnet-5-5"] = (2.00m, 10.00m),
		["claude-opus-5-5"] = (4.00m, 20.00m)
	};

	public static decimal CostUsd(string model, int inputTokens, int outputTokens)
	{
		if (!Table.TryGetValue(model, out var price)) return 0m;

		return inputTokens / 1_000_000m * price.Input
			 + outputTokens / 1_000_000m * price.Output;
	}
}