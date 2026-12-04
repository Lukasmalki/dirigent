using AgentPlatform.Core.Domain;
using Microsoft.EntityFrameworkCore;

namespace AgentPlatform.Core.Data;

public class AgentPlatformDbContext(DbContextOptions<AgentPlatformDbContext> options)
	: DbContext(options)
{
	public DbSet<Agent> Agents => Set<Agent>();
	public DbSet<Run> Runs => Set<Run>();
	public DbSet<RunStep> RunSteps => Set<RunStep>();
	public DbSet<ToolCall> ToolCalls => Set<ToolCall>();

	protected override void OnModelCreating(ModelBuilder model)
	{
		model.Entity<Agent>(e =>
		{
			e.Property(a => a.Name).HasMaxLength(100);
			e.HasIndex(a => a.Name).IsUnique();
		});

		model.Entity<Run>(e =>
		{
			// decimal utan precision ger varning och tappar ören
			e.Property(r => r.CostUsd).HasPrecision(18, 8);

			// Index för kön i steg 3: "ge mig nästa väntande körning"
			e.HasIndex(r => new { r.Status, r.CreatedAt });

			e.HasOne(r => r.Agent)
			 .WithMany(a => a.Runs)
			 .HasForeignKey(r => r.AgentId)
			 .OnDelete(DeleteBehavior.Restrict);
		});

		model.Entity<RunStep>(e =>
		{
			// Två steg med samma nummer i samma körning ska vara omöjligt
			e.HasIndex(s => new { s.RunId, s.Number }).IsUnique();

			e.HasOne(s => s.Run)
			 .WithMany(r => r.Steps)
			 .HasForeignKey(s => s.RunId)
			 .OnDelete(DeleteBehavior.Cascade);
		});

		model.Entity<ToolCall>(e =>
		{
			e.Property(t => t.ToolName).HasMaxLength(100);

			e.HasOne(t => t.RunStep)
			 .WithMany(s => s.ToolCalls)
			 .HasForeignKey(t => t.RunStepId)
			 .OnDelete(DeleteBehavior.Cascade);
		});
	}
}