namespace AgentPlatform.Core.Running;

public class WorkerOptions
{
	public const string SectionName = "Worker";

	/// <summary>Stäng av arbetaren om du vill köra API:t rent.</summary>
	public bool Enabled { get; set; } = true;

	/// <summary>Hur många körningar som får pågå samtidigt i den här processen.</summary>
	public int Concurrency { get; set; } = 2;

	/// <summary>Hur ofta kön frågas när den är tom.</summary>
	public TimeSpan PollInterval { get; set; } = TimeSpan.FromSeconds(2);

	/// <summary>Hur länge en arbetare får hålla en körning utan att höra av sig.</summary>
	public TimeSpan LeaseDuration { get; set; } = TimeSpan.FromMinutes(2);

	/// <summary>Hur många gånger en körning får plockas om innan vi ger upp.</summary>
	public int MaxAttempts { get; set; } = 3;
}