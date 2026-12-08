using CampusEvents.Data;
using CampusEvents.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using System.Net;

namespace CampusEvents.Tests;

public class EventsHttpTests
{
	private static FakeTimeProvider Clock()
	{
		var clock = new FakeTimeProvider(new DateTimeOffset(2026, 4, 15, 16, 0, 0, TimeSpan.Zero));
		clock.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("CemsL03HttpUtcMinus4", TimeSpan.FromHours(-4), "CEMS", "CEMS"));
		return clock;
	}

	private static string FindWebProjectRoot()
	{
		for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
		{
			var candidate = Path.Combine(directory.FullName, "src", "CampusEvents");
			if (File.Exists(Path.Combine(candidate, "CampusEvents.csproj")))
			{
				return candidate;
			}
		}
		throw new DirectoryNotFoundException("Cannot locate src/CampusEvents/CampusEvents.csproj above test output.");
	}

	private static WebApplicationFactory<Program> CreateHost(IsolatedSqlServerDatabase database)
	{
		return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
		{
			builder.UseEnvironment("Testing");
			builder.UseSetting("ConnectionStrings:DefaultConnection", database.ConnectionString);
			builder.UseContentRoot(FindWebProjectRoot());
			builder.ConfigureTestServices(services =>
			{
				services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
				services.RemoveAll<ApplicationDbContext>();
				services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(database.ConnectionString));
				services.RemoveAll<TimeProvider>();
				services.AddSingleton<TimeProvider>(Clock());
			});
		});
	}

	private static async Task SeedAsync(IsolatedSqlServerDatabase database)
	{
		await using var db = database.CreateContext();
		var category = new Category { Name = "Academic" };
		var organizer = new ApplicationUser { Id = "http-lesson3-organizer", DisplayName = "HTTP Test Organizer" };
		db.Categories.Add(category);
		db.Users.Add(organizer);
		await db.SaveChangesAsync();
		var start = new DateTime(2026, 4, 20, 12, 0, 0);
		for (var i = 1; i <= 11; i++)
		{
			db.Events.Add(new Event
			{
				Title = $"HTTP Event {i:00}", Description = "HTTP pagination test", Location = "Campus",
				StartDateTime = start.AddDays(i), EndDateTime = start.AddDays(i).AddHours(2), Capacity = 50,
				Status = EventStatus.Published, CreatedAt = start.AddDays(-7), CategoryId = category.Id,
				OrganizerId = organizer.Id
			});
		}
		await db.SaveChangesAsync();
	}

	[Theory]
	[InlineData("/Events?page=abc&pageSize=10", HttpStatusCode.OK)]
	[InlineData("/Events?pageSize=abc", HttpStatusCode.BadRequest)]
	[InlineData("/Events?pageSize=0", HttpStatusCode.BadRequest)]
	public async Task Index_BindsMalformedQueryAndReturnsExpectedHttpResponse(string path, HttpStatusCode expected)
	{
		await using var database = await IsolatedSqlServerDatabase.CreateAsync();
		await SeedAsync(database);
		using var host = CreateHost(database);
		using var client = host.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
		using var response = await client.GetAsync(path);
		var html = await response.Content.ReadAsStringAsync();
		Assert.Equal(expected, response.StatusCode);
		if (expected == HttpStatusCode.OK)
		{
			Assert.Contains("Page 1 of 2", html);
			Assert.Contains("HTTP Event 01", html);
			Assert.DoesNotContain("HTTP Event 11", html);
		}
		else
		{
			Assert.Contains("Choose a page size of 10, 25, or 50.", html);
			Assert.Contains("Return to Events", html);
		}
	}
}
