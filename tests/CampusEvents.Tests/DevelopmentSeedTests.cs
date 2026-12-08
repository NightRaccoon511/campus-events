using CampusEvents.Data;
using CampusEvents.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

namespace CampusEvents.Tests;

public class DevelopmentSeedTests
{
	[Theory]
	[InlineData(0)]
	[InlineData(1)]
	[InlineData(2)]
	public async Task SeedAsync_IsIdempotentWithEmptyAndPartialDevelopmentData(int scenario)
	{
		var clock = new FakeTimeProvider(new DateTimeOffset(2026, 4, 15, 16, 0, 0, TimeSpan.Zero));
		var zone = TimeZoneInfo.CreateCustomTimeZone(
			"CemsSeedUtcMinus4", TimeSpan.FromHours(-4), "CEMS seed UTC-04 test zone",
			"CEMS seed UTC-04 test zone");
		clock.SetLocalTimeZone(zone);
		await using var database = await IsolatedSqlServerDatabase.CreateAsync();

		if (scenario is 1 or 2)
		{
			await using var arrange = database.CreateContext();
			var academic = new Category { Name = "Academic" };
			var organizer = new ApplicationUser
			{
				Id = scenario == 2 ? "seed-organizer-001" : "other-owner-001",
				DisplayName = scenario == 2 ? "Existing Seed Organizer" : "Other Organizer"
			};
			arrange.Categories.Add(academic);
			arrange.Users.Add(organizer);
			await arrange.SaveChangesAsync();

			var existing = new Event
			{
				Title = scenario == 2 ? "Library Research Night" : "Unrelated Existing Event",
				Description = "Preexisting Development data",
				Location = scenario == 2 ? "Retained Existing Location" : "Other Room",
				StartDateTime = new DateTime(2026, 8, 1, 18, 0, 0),
				EndDateTime = new DateTime(2026, 8, 1, 20, 0, 0),
				Capacity = 40,
				Status = EventStatus.Published,
				CreatedAt = new DateTime(2026, 4, 1, 12, 0, 0),
				CategoryId = academic.Id,
				OrganizerId = organizer.Id
			};
			arrange.Events.Add(existing);
			await arrange.SaveChangesAsync();
		}

		await using (var seedContext = database.CreateContext())
		{
			await DbInitializer.SeedAsync(seedContext, clock);
			await DbInitializer.SeedAsync(seedContext, clock);
		}

		await using var verify = database.CreateContext();
		Assert.Equal(3, await verify.Categories.CountAsync());
		Assert.Equal(1, await verify.Users.CountAsync(user => user.Id == "seed-organizer-001"));

		var seedEvents = await verify.Events
			.Where(item => item.OrganizerId == "seed-organizer-001")
			.OrderBy(item => item.Title)
			.ToListAsync();
		Assert.Equal(5, seedEvents.Count);
		Assert.Equal(5, seedEvents.Select(item => item.Title).Distinct(StringComparer.Ordinal).Count());

		if (scenario == 1)
		{
			var unrelated = await verify.Events.SingleAsync(item => item.Title == "Unrelated Existing Event");
			Assert.Equal("other-owner-001", unrelated.OrganizerId);
			Assert.Equal(6, await verify.Events.CountAsync());
		}

		if (scenario == 2)
		{
			var retained = await verify.Events.SingleAsync(item => item.Title == "Library Research Night");
			Assert.Equal("Retained Existing Location", retained.Location);
		}
	}
}
