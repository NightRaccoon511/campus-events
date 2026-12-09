using CampusEvents.Data;
using CampusEvents.Models;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Services;

/// <summary>
/// The one Event-row lock protocol shared by every writer that decides on mutable Event state.
/// The caller must already have an open transaction.
/// </summary>
public static class EventWriteLock
{
	public static Task<Event?> LoadAsync(ApplicationDbContext context, int eventId)
	{
		return context.Events.FromSqlInterpolated($@"
			SELECT * FROM [Events] WITH (UPDLOCK, HOLDLOCK)
			WHERE [Id] = {eventId}").SingleOrDefaultAsync();
	}
}
