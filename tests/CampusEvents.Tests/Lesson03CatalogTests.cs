using CampusEvents.Controllers;
using CampusEvents.Data;
using CampusEvents.Models;
using CampusEvents.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace CampusEvents.Tests;

public class Lesson03CatalogTests
{
	private static FakeTimeProvider Clock()
	{
		var clock = new FakeTimeProvider(new DateTimeOffset(2026, 4, 15, 16, 0, 0, TimeSpan.Zero));
		clock.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("CemsL03UtcMinus4", TimeSpan.FromHours(-4), "CEMS", "CEMS"));
		return clock;
	}

	private static EventsController Controller(ApplicationDbContext db, FakeTimeProvider clock, string query = "")
	{
		var action = new ControllerContext
		{
			HttpContext = new DefaultHttpContext()
		};
		action.HttpContext.Request.QueryString = new QueryString(query);
		var controller = new EventsController(NullLogger<EventsController>.Instance, db, clock, null!)
		{
			ControllerContext = action,
			Url = new TestUrlHelper(action)
		};
		return controller;
	}

	private static async Task<(int AcademicId, int SocialId, string OrganizerId)> SeedAsync(
		IsolatedSqlServerDatabase database, int eventCount = 0)
	{
		await using var db = database.CreateContext();
		var academic = new Category { Name = "Academic" };
		var social = new Category { Name = "Social" };
		var organizer = new ApplicationUser { Id = "lesson3-test-organizer", DisplayName = "Lesson 3 Test" };
		db.Categories.AddRange(academic, social);
		db.Users.Add(organizer);
		await db.SaveChangesAsync();
		var start = new DateTime(2026, 4, 20, 12, 0, 0);
		for (var i = 1; i <= eventCount; i++)
		{
			db.Events.Add(new Event
			{
				Title = $"Workshop {i:00}", Description = "Test event", Location = i == 1 ? "Student Center" : "Campus",
				StartDateTime = start.AddDays((i - 1) / 2), EndDateTime = start.AddDays((i - 1) / 2).AddHours(2),
				Capacity = 30, Status = EventStatus.Published, CreatedAt = start.AddDays(-10),
				CategoryId = i == eventCount ? social.Id : academic.Id, OrganizerId = organizer.Id
			});
		}
		await db.SaveChangesAsync();
		return (academic.Id, social.Id, organizer.Id);
	}

	[Fact]
	public async Task Index_SearchAndCategoryIntersectAndKeepPublicEligibility()
	{
		var clock = Clock();
		await using var database = await IsolatedSqlServerDatabase.CreateAsync();
		var ids = await SeedAsync(database, 3);
		await using (var db = database.CreateContext())
		{
			db.Events.Add(new Event
			{
				Title = "Library Draft", Description = "Draft", Location = "Student Center",
				StartDateTime = clock.GetLocalNow().DateTime.AddDays(5), EndDateTime = clock.GetLocalNow().DateTime.AddDays(5).AddHours(2),
				Capacity = 30, Status = EventStatus.Draft, CreatedAt = clock.GetLocalNow().DateTime,
				CategoryId = ids.AcademicId, OrganizerId = ids.OrganizerId
			});
			await db.SaveChangesAsync();
		}
		await using var verify = database.CreateContext();
		var controller = Controller(verify, clock, $"?search=Student%20Center&categoryId={ids.AcademicId}&pageSize=10");
		var result = Assert.IsType<ViewResult>(await controller.Index("Student Center", ids.AcademicId, null, 10));
		var model = Assert.IsType<EventSearchViewModel>(result.Model);
		Assert.Single(model.Events);
		Assert.Equal("Workshop 01", model.Events[0].Title);
		Assert.Equal(1, model.TotalCount);
		Assert.Equal(ids.AcademicId, model.CategoryId);
	}

	[Theory]
	[InlineData(10, 6, 5)]
	[InlineData(25, 3, 5)]
	[InlineData(50, 2, 5)]
	public async Task Index_AllowedPageSizesBoundAndNormalizeResults(int size, int pages, int lastCount)
	{
		var clock = Clock();
		await using var database = await IsolatedSqlServerDatabase.CreateAsync();
		await SeedAsync(database, 55);
		await using var db = database.CreateContext();
		var controller = Controller(db, clock, $"?page=999&pageSize={size}");
		var result = Assert.IsType<ViewResult>(await controller.Index(null, null, 999, size));
		var model = Assert.IsType<EventSearchViewModel>(result.Model);
		Assert.Equal(55, model.TotalCount);
		Assert.Equal(pages, model.TotalPages);
		Assert.Equal(pages, model.CurrentPage);
		Assert.Equal(lastCount, model.Events.Count);
		Assert.Equal(new[] { 10, 25, 50 }, model.PageSizeOptions);
		Assert.All(model.Events.Zip(model.Events.Skip(1)), pair =>
			Assert.True(pair.First.StartDateTime < pair.Second.StartDateTime ||
				(pair.First.StartDateTime == pair.Second.StartDateTime && pair.First.Id < pair.Second.Id)));
	}

	[Theory]
	[InlineData(null, 1)]
	[InlineData(0, 1)]
	[InlineData(-3, 1)]
	[InlineData(999, 2)]
	public async Task Index_PageNumberNormalizesAgainstFilteredMatches(int? requestedPage, int expectedPage)
	{
		var clock = Clock();
		await using var database = await IsolatedSqlServerDatabase.CreateAsync();
		var ids = await SeedAsync(database, 21);
		await using var db = database.CreateContext();
		var pageQuery = requestedPage.HasValue ? $"&page={requestedPage.Value}" : string.Empty;
		var controller = Controller(db, clock, $"?categoryId={ids.AcademicId}&pageSize=10{pageQuery}");
		var result = Assert.IsType<ViewResult>(await controller.Index(null, ids.AcademicId, requestedPage, 10));
		var model = Assert.IsType<EventSearchViewModel>(result.Model);
		Assert.Equal(20, model.TotalCount);
		Assert.Equal(2, model.TotalPages);
		Assert.Equal(expectedPage, model.CurrentPage);
		Assert.Equal(10, model.Events.Count);
	}

	[Theory]
	[InlineData("1", 1)]
	[InlineData("0", 0)]
	[InlineData("abc", null)]
	public async Task Index_InvalidExplicitPageSizeReturnsHtml400(string value, int? boundValue)
	{
		var clock = Clock();
		await using var database = await IsolatedSqlServerDatabase.CreateAsync();
		await SeedAsync(database);
		await using var db = database.CreateContext();
		var controller = Controller(db, clock, $"?pageSize={value}");
		var result = Assert.IsType<ViewResult>(await controller.Index(null, null, null, boundValue));
		var model = Assert.IsType<ErrorPageViewModel>(result.Model);
		Assert.Equal("BadRequest", result.ViewName);
		Assert.Equal(StatusCodes.Status400BadRequest, controller.Response.StatusCode);
		Assert.Equal("Invalid Page Size", model.Title);
		Assert.Equal("/Events", model.ReturnUrl);
	}

	[Fact]
	public async Task Index_EmptyResultsReturnValidEmptyViewModel()
	{
		var clock = Clock();
		await using var database = await IsolatedSqlServerDatabase.CreateAsync();
		var ids = await SeedAsync(database, 3);
		await using var db = database.CreateContext();
		var result = Assert.IsType<ViewResult>(await Controller(db, clock, $"?categoryId={ids.SocialId}&pageSize=10")
			.Index("no-match", ids.SocialId, 1, 10));
		var model = Assert.IsType<EventSearchViewModel>(result.Model);
		Assert.Empty(model.Events);
		Assert.Equal(0, model.TotalCount);
		Assert.Equal(0, model.TotalPages);
		Assert.Equal(1, model.CurrentPage);
	}

	private sealed class TestUrlHelper(ActionContext actionContext) : IUrlHelper
	{
		public ActionContext ActionContext { get; } = actionContext;
		public string? Action(UrlActionContext context) => "/Events";
		public string? Content(string? contentPath) => contentPath;
		public bool IsLocalUrl(string? url) => url?.StartsWith("/", StringComparison.Ordinal) == true;
		public string? Link(string? routeName, object? values) => null;
		public string? RouteUrl(UrlRouteContext context) => null;
	}
}
