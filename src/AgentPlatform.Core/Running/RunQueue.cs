using System.Data;
using AgentPlatform.Core.Data;
using AgentPlatform.Core.Domain;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace AgentPlatform.Core.Running;

/// <summary>
/// Kön är en tabell, inte en separat tjänst. Hela knepet ligger i att
/// plocka ett jobb atomärt, så att två arbetare aldrig tar samma rad.
/// </summary>
public class RunQueue(AgentPlatformDbContext db)
{
	/// <summary>
	/// Hämtar och låser nästa väntande körning i ett enda uttryck.
	///
	/// UPDLOCK  — lås raden direkt för uppdatering, inte först när vi skriver.
	/// READPAST — hoppa över rader som någon annan redan låst, vänta inte in dem.
	///
	/// Utan de två hintarna får du antingen dubbelkörning eller köbildning.
	///
	/// Körs med ren ADO.NET. EF Cores SqlQueryRaw försöker komponera om SQL:en
	/// och klarar inte en CTE med UPDATE och OUTPUT.
	/// </summary>
	public async Task<Guid?> ClaimNextAsync(string workerId, TimeSpan lease, CancellationToken ct)
	{
		const string sql = """
            WITH next AS (
                SELECT TOP (1) *
                FROM Runs WITH (ROWLOCK, UPDLOCK, READPAST)
                WHERE Status = @pending
                ORDER BY CreatedAt
            )
            UPDATE next
            SET Status         = @running,
                StartedAt      = COALESCE(StartedAt, SYSDATETIMEOFFSET()),
                WorkerId       = @workerId,
                LeaseExpiresAt = @leaseUntil,
                Attempts       = Attempts + 1
            OUTPUT inserted.Id;
            """;

		var connection = db.Database.GetDbConnection();

		if (connection.State != ConnectionState.Open)
			await connection.OpenAsync(ct);

		await using var command = connection.CreateCommand();

		command.CommandText = sql;
		command.Transaction = db.Database.CurrentTransaction?.GetDbTransaction();

		command.Parameters.Add(new SqlParameter("@pending", SqlDbType.Int)
		{
			Value = (int)RunStatus.Pending
		});
		command.Parameters.Add(new SqlParameter("@running", SqlDbType.Int)
		{
			Value = (int)RunStatus.Running
		});
		command.Parameters.Add(new SqlParameter("@workerId", SqlDbType.NVarChar, 200)
		{
			Value = workerId
		});
		command.Parameters.Add(new SqlParameter("@leaseUntil", SqlDbType.DateTimeOffset)
		{
			Value = DateTimeOffset.UtcNow.Add(lease)
		});

		var result = await command.ExecuteScalarAsync(ct);

		// Tom kö ger null, inte ett undantag
		return result is Guid id ? id : null;
	}

	/// <summary>
	/// Körningar vars arbetare slutat höra av sig. De läggs tillbaka i kön,
	/// eller märks som misslyckade om de redan försökts för många gånger.
	/// </summary>
	public async Task<int> ReleaseExpiredAsync(int maxAttempts, CancellationToken ct)
	{
		var now = DateTimeOffset.UtcNow;

		var stuck = await db.Runs
			.Where(r => r.Status == RunStatus.Running
					 && r.LeaseExpiresAt != null
					 && r.LeaseExpiresAt < now)
			.ToListAsync(ct);

		foreach (var run in stuck)
		{
			if (run.Attempts >= maxAttempts)
			{
				run.Status = RunStatus.Failed;
				run.Error = $"Gav upp efter {run.Attempts} försök — arbetaren slutade svara.";
				run.CompletedAt = now;
			}
			else
			{
				run.Status = RunStatus.Pending;
				run.WorkerId = null;
				run.LeaseExpiresAt = null;
			}
		}

		if (stuck.Count > 0) await db.SaveChangesAsync(ct);

		return stuck.Count;
	}
}