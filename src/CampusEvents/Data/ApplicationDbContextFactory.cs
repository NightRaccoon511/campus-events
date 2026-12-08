using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CampusEvents.Data;

/// <summary>
/// Supplies EF Core tooling with a context without starting the web app or connecting to SQL Server.
/// </summary>
public sealed class ApplicationDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
	public ApplicationDbContext CreateDbContext(string[] args)
	{
		var configuration = new ConfigurationBuilder()
			.AddUserSecrets<ApplicationDbContextFactory>(optional: true)
			.AddEnvironmentVariables()
			.Build();

		var connectionString = configuration.GetConnectionString("DefaultConnection")
			?? "Server=(localdb)\\MSSQLLocalDB;Database=CampusEventsDesignTime;Trusted_Connection=True;MultipleActiveResultSets=true";

		var options = new DbContextOptionsBuilder<ApplicationDbContext>()
			.UseSqlServer(connectionString)
			.Options;

		return new ApplicationDbContext(options);
	}
}
