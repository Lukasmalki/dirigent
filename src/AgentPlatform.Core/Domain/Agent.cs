namespace AgentPlatform.Core.Domain;

/// <summary>
/// En agent är inte kod. Det är en rad i databasen: instruktioner,
/// vilken modell som ska användas, och vilka verktyg den får röra.
/// Därför kan nya agenter läggas till utan att någon kompilerar om något.
/// </summary>
public class Agent
{
	public Guid Id { get; set; } = Guid.NewGuid();

	public required string Name { get; set; }

	/// <summary>Systemprompten — agentens uppdrag och ramar.</summary>
	public required string Instructions { get; set; }

	public string Model { get; set; } = "claude-haiku-5-5";

	/// <summary>Kostnadsspärren. Ingen körning får fler varv än så här.</summary>
	public int MaxSteps { get; set; } = 8;

	/// <summary>
	/// Hur mycket modellen får skriva i ett enda steg. Räknar in både text
	/// och argumenten till verktygsanrop. För lågt värde klipper av svaret
	/// mitt i; för högt är inte dyrare i sig, men tillåter dyrare misstag.
	/// </summary>
	public int MaxTokens { get; set; } = 1024;

	/// <summary>Namnen på de verktyg agenten får använda.</summary>
	public List<string> ToolNames { get; set; } = [];

	public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

	public List<Run> Runs { get; set; } = [];
}