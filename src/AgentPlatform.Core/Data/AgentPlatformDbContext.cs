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
			e.Property(r => r.CostUsd).HasPrecision(18, 8);
			e.Property(r => r.WorkerId).HasMaxLength(200);

			// Kön frågar exakt så här: äldsta väntande först
			e.HasIndex(r => new { r.Status, r.CreatedAt });

			// Städaren frågar så här: vilka löpande körningar har tappat sitt lease
			e.HasIndex(r => new { r.Status, r.LeaseExpiresAt });

			e.HasOne(r => r.Agent)
			 .WithMany(a => a.Runs)
			 .HasForeignKey(r => r.AgentId)
			 .OnDelete(DeleteBehavior.Restrict);
		});

		model.Entity<RunStep>(e =>
		{
			e.HasIndex(s => new { s.RunId, s.Number }).IsUnique();

			e.HasOne(s => s.Run)
			 .WithMany(r => r.Steps)
			 .HasForeignKey(s => s.RunId)
			 .OnDelete(DeleteBehavior.Cascade);
		});

		model.Entity<ToolCall>(e =>
		{
			e.Property(t => t.ToolName).HasMaxLength(100);
			e.Property(t => t.ToolUseId).HasMaxLength(100);

			e.HasOne(t => t.RunStep)
			 .WithMany(s => s.ToolCalls)
			 .HasForeignKey(t => t.RunStepId)
			 .OnDelete(DeleteBehavior.Cascade);
		});
	}
}