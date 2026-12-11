using CampusEvents.Data;
using CampusEvents.Models;
using CampusEvents.Security;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace CampusEvents.Tests;

public class ProductionAdminBootstrapTests
{
	private const string BootstrapEmail = "first-admin@example.test";
	private const string BootstrapPassword = "BootstrapTest1Password";

	private static WebApplicationFactory<Program> CreateHost(IsolatedSqlServerDatabase database)
	{
		return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
		{
			builder.UseEnvironment("Testing");
			builder.UseSetting("ConnectionStrings:DefaultConnection", database.ConnectionString);
			string solutionRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
			builder.UseContentRoot(Path.Combine(solutionRoot, "src", "CampusEvents"));
			builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
				new Dictionary<string, string?> { ["ConnectionStrings:DefaultConnection"] = database.ConnectionString }));
			builder.ConfigureTestServices(services =>
			{
				services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
				services.RemoveAll<ApplicationDbContext>();
				services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(database.ConnectionString));
			});
		});
	}

	private static IConfiguration Settings(string? email, string? password) =>
		new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
		{
			[ProductionAdminBootstrap.EmailKey] = email,
			[ProductionAdminBootstrap.PasswordKey] = password
		}).Build();

	[Fact]
	public async Task Bootstrap_WithSettingsAndNoAdministrator_CreatesOneAdministratorAndRoles()
	{
		await using var database = await IsolatedSqlServerDatabase.CreateAsync();
		using var host = CreateHost(database);

		var notConfigured = await ProductionAdminBootstrap.RunAsync(host.Services, Settings(null, null), NullLogger.Instance);
		Assert.Equal(AdminBootstrapOutcome.NotConfigured, notConfigured);

		var outcome = await ProductionAdminBootstrap.RunAsync(
			host.Services, Settings(BootstrapEmail, BootstrapPassword), NullLogger.Instance);
		Assert.Equal(AdminBootstrapOutcome.Created, outcome);

		using var scope = host.Services.CreateScope();
		var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
		var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
		Assert.True(await roleManager.RoleExistsAsync(RoleNames.Administrator));
		Assert.True(await roleManager.RoleExistsAsync(RoleNames.Organizer));

		var administrators = await userManager.GetUsersInRoleAsync(RoleNames.Administrator);
		var administrator = Assert.Single(administrators);
		Assert.Equal(BootstrapEmail, administrator.Email);
		Assert.True(await userManager.CheckPasswordAsync(administrator, BootstrapPassword));
		Assert.False(await userManager.IsInRoleAsync(administrator, RoleNames.Organizer));
	}

	[Fact]
	public async Task Bootstrap_WhenAdministratorExistsOrEmailInUse_ChangesNothing()
	{
		await using var database = await IsolatedSqlServerDatabase.CreateAsync();
		using var host = CreateHost(database);

		Assert.Equal(AdminBootstrapOutcome.Created, await ProductionAdminBootstrap.RunAsync(
			host.Services, Settings(BootstrapEmail, BootstrapPassword), NullLogger.Instance));

		// A second run with different values must not create or alter anything.
		Assert.Equal(AdminBootstrapOutcome.SkippedAdministratorExists, await ProductionAdminBootstrap.RunAsync(
			host.Services, Settings("second-admin@example.test", "AnotherTest1Password"), NullLogger.Instance));

		// Incomplete settings are refused.
		Assert.Equal(AdminBootstrapOutcome.IncompleteSettings, await ProductionAdminBootstrap.RunAsync(
			host.Services, Settings("second-admin@example.test", null), NullLogger.Instance));

		using var scope = host.Services.CreateScope();
		var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
		var administrator = Assert.Single(await userManager.GetUsersInRoleAsync(RoleNames.Administrator));
		Assert.Equal(BootstrapEmail, administrator.Email);
		Assert.True(await userManager.CheckPasswordAsync(administrator, BootstrapPassword));
		Assert.Null(await userManager.FindByEmailAsync("second-admin@example.test"));
	}

	[Fact]
	public async Task Bootstrap_EmailOfExistingParticipant_IsNotPromoted()
	{
		await using var database = await IsolatedSqlServerDatabase.CreateAsync();
		using var host = CreateHost(database);

		using (var scope = host.Services.CreateScope())
		{
			var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
			var participant = new ApplicationUser
			{
				UserName = BootstrapEmail, Email = BootstrapEmail, DisplayName = "Existing Participant"
			};
			Assert.True((await userManager.CreateAsync(participant, "ParticipantTest1Password")).Succeeded);
		}

		Assert.Equal(AdminBootstrapOutcome.SkippedEmailInUse, await ProductionAdminBootstrap.RunAsync(
			host.Services, Settings(BootstrapEmail, BootstrapPassword), NullLogger.Instance));

		using var verify = host.Services.CreateScope();
		var verifyUsers = verify.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
		Assert.Empty(await verifyUsers.GetUsersInRoleAsync(RoleNames.Administrator));
		var existing = await verifyUsers.FindByEmailAsync(BootstrapEmail);
		Assert.NotNull(existing);
		Assert.False(await verifyUsers.CheckPasswordAsync(existing!, BootstrapPassword));
	}
}
