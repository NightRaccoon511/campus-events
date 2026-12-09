using System.Net;
using System.Text.RegularExpressions;
using CampusEvents.Data;
using CampusEvents.Models;
using CampusEvents.Security;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

namespace CampusEvents.Tests;

public class AuthenticationHttpTests
{
	private const string ParticipantEmail = "student@example.test";
	private const string ParticipantPassword = "CampusTestPassword1!";

	private static FakeTimeProvider FixedClock()
	{
		var clock = new FakeTimeProvider(new DateTimeOffset(2026, 4, 15, 16, 0, 0, TimeSpan.Zero));
		clock.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone(
			"CemsFixedUtcMinus4", TimeSpan.FromHours(-4),
			"CEMS fixed UTC-04 test zone", "CEMS fixed UTC-04 test zone"));
		return clock;
	}

	private static WebApplicationFactory<Program> CreateHost(
		IsolatedSqlServerDatabase database, FakeTimeProvider clock) =>
		new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
		{
			builder.UseEnvironment("Testing");
			builder.UseSetting("ConnectionStrings:DefaultConnection", database.ConnectionString);
			var solutionRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
			builder.UseContentRoot(Path.Combine(solutionRoot, "src", "CampusEvents"));
			builder.ConfigureAppConfiguration((_, configuration) =>
				configuration.AddInMemoryCollection(new Dictionary<string, string?>
				{
					["ConnectionStrings:DefaultConnection"] = database.ConnectionString
				}));
			builder.ConfigureTestServices(services =>
			{
				services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
				services.RemoveAll<ApplicationDbContext>();
				services.AddDbContext<ApplicationDbContext>(options =>
					options.UseSqlServer(database.ConnectionString));
				services.RemoveAll<TimeProvider>();
				services.AddSingleton<TimeProvider>(clock);
				services.AddControllersWithViews()
					.AddApplicationPart(typeof(TestOnlyOrganizerController).Assembly);
			});
		});

	private static HttpClient CreateBrowserClient(WebApplicationFactory<Program> host) =>
		host.CreateClient(new WebApplicationFactoryClientOptions
		{
			AllowAutoRedirect = false,
			HandleCookies = true,
			BaseAddress = new Uri("https://localhost")
		});

	private static Uri RedirectLocation(HttpResponseMessage response)
	{
		Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
		var location = Assert.IsType<Uri>(response.Headers.Location);
		var destination = location.IsAbsoluteUri ? location : new Uri(new Uri("https://localhost"), location);
		Assert.Equal("https", destination.Scheme);
		Assert.Equal("localhost", destination.Host);
		return destination;
	}

	private static async Task CreateParticipantAsync(WebApplicationFactory<Program> host)
	{
		using var scope = host.Services.CreateScope();
		var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
		var user = new ApplicationUser
		{
			UserName = ParticipantEmail,
			Email = ParticipantEmail,
			DisplayName = "Student Tester"
		};
		var result = await users.CreateAsync(user, ParticipantPassword);
		Assert.True(result.Succeeded, string.Join("; ", result.Errors.Select(error => error.Description)));
	}

	private static async Task<string> AntiforgeryTokenAsync(HttpClient browser, string getPath)
	{
		using var page = await browser.GetAsync(getPath);
		Assert.Equal(HttpStatusCode.OK, page.StatusCode);
		var html = await page.Content.ReadAsStringAsync();
		foreach (Match input in Regex.Matches(html, @"<input\b[^>]*>", RegexOptions.IgnoreCase))
		{
			var name = Regex.Match(input.Value, @"\bname\s*=\s*['""]([^'""]+)['""]", RegexOptions.IgnoreCase);
			if (!name.Success || name.Groups[1].Value != "__RequestVerificationToken")
			{
				continue;
			}
			var value = Regex.Match(input.Value, @"\bvalue\s*=\s*['""]([^'""]+)['""]", RegexOptions.IgnoreCase);
			Assert.True(value.Success, $"Missing antiforgery token value on {getPath}");
			return WebUtility.HtmlDecode(value.Groups[1].Value);
		}
		throw new InvalidOperationException($"Missing antiforgery token on {getPath}");
	}

	private static async Task<HttpResponseMessage> LoginAttemptAsync(
		HttpClient browser, string email, string password, string? returnUrl = null)
	{
		var token = await AntiforgeryTokenAsync(browser, "/Account/Login");
		return await browser.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
		{
			["Email"] = email,
			["Password"] = password,
			["ReturnUrl"] = returnUrl ?? string.Empty,
			["__RequestVerificationToken"] = token
		}));
	}

	private static async Task<HttpResponseMessage> RegisterThroughFormAsync(HttpClient browser, string email)
	{
		var token = await AntiforgeryTokenAsync(browser, "/Account/Register");
		return await browser.PostAsync("/Account/Register", new FormUrlEncodedContent(new Dictionary<string, string>
		{
			["DisplayName"] = "New Student",
			["Email"] = email,
			["Password"] = ParticipantPassword,
			["ConfirmPassword"] = ParticipantPassword,
			["__RequestVerificationToken"] = token
		}));
	}

	private static async Task SignInThroughLoginFormAsync(HttpClient browser)
	{
		using var response = await LoginAttemptAsync(browser, ParticipantEmail, ParticipantPassword, "/Participant");
		Assert.Equal("/Participant", RedirectLocation(response).AbsolutePath);
		Assert.True(response.Headers.TryGetValues("Set-Cookie", out var cookies));
		Assert.Contains(".AspNetCore.Identity.Application", string.Join(";", cookies!));
	}

	[Fact]
	public async Task AnonymousParticipantRequest_RedirectsToLoginWithLocalReturnUrl()
	{
		await using var database = await IsolatedSqlServerDatabase.CreateAsync();
		using var host = CreateHost(database, FixedClock());
		using var browser = CreateBrowserClient(host);
		using var response = await browser.GetAsync("/Participant");
		var location = RedirectLocation(response);
		Assert.Equal("/Account/Login", location.AbsolutePath);
		Assert.Equal("/Participant", QueryHelpers.ParseQuery(location.Query)["ReturnUrl"].ToString());
	}

	[Fact]
	public async Task AuthenticatedParticipant_CanAccessProtectedPage()
	{
		await using var database = await IsolatedSqlServerDatabase.CreateAsync();
		using var host = CreateHost(database, FixedClock());
		await CreateParticipantAsync(host);
		using var browser = CreateBrowserClient(host);
		await SignInThroughLoginFormAsync(browser);
		using var response = await browser.GetAsync("/Participant");
		Assert.Equal(HttpStatusCode.OK, response.StatusCode);
		var html = await response.Content.ReadAsStringAsync();
		Assert.Contains("Participant Area", html);
		Assert.Contains(ParticipantEmail, html);
	}

	[Fact]
	public async Task ParticipantWithoutOrganizerRole_IsForbidden()
	{
		await using var database = await IsolatedSqlServerDatabase.CreateAsync();
		using var host = CreateHost(database, FixedClock());
		await CreateParticipantAsync(host);
		using var browser = CreateBrowserClient(host);
		await SignInThroughLoginFormAsync(browser);
		using var response = await browser.GetAsync("/__test-only/organizer");
		Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
	}

	[Fact]
	public async Task DuplicateRegistration_IsRejected()
	{
		await using var database = await IsolatedSqlServerDatabase.CreateAsync();
		using var host = CreateHost(database, FixedClock());
		using var browser = CreateBrowserClient(host);
		using var first = await RegisterThroughFormAsync(browser, "newstudent@example.test");
		RedirectLocation(first);
		using var second = await RegisterThroughFormAsync(browser, "newstudent@example.test");
		Assert.Equal(HttpStatusCode.OK, second.StatusCode);
		Assert.Contains("already taken", await second.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
		using var scope = host.Services.CreateScope();
		var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
		Assert.Equal(1, await users.Users.CountAsync());
	}

	[Fact]
	public async Task UnknownEmailAndWrongPassword_ShowSameGenericError()
	{
		await using var database = await IsolatedSqlServerDatabase.CreateAsync();
		using var host = CreateHost(database, FixedClock());
		await CreateParticipantAsync(host);
		using var browser = CreateBrowserClient(host);
		using var unknown = await LoginAttemptAsync(browser, "unknown@example.test", "IncorrectPassword1!");
		using var wrong = await LoginAttemptAsync(browser, ParticipantEmail, "IncorrectPassword1!");
		Assert.Equal(HttpStatusCode.OK, unknown.StatusCode);
		Assert.Equal(HttpStatusCode.OK, wrong.StatusCode);
		Assert.Contains("Invalid login attempt.", await unknown.Content.ReadAsStringAsync());
		Assert.Contains("Invalid login attempt.", await wrong.Content.ReadAsStringAsync());
	}

	[Fact]
	public async Task ExternalReturnUrl_FallsBackToEvents()
	{
		await using var database = await IsolatedSqlServerDatabase.CreateAsync();
		using var host = CreateHost(database, FixedClock());
		await CreateParticipantAsync(host);
		using var browser = CreateBrowserClient(host);
		using var response = await LoginAttemptAsync(
			browser, ParticipantEmail, ParticipantPassword, "https://attacker.example/path");
		Assert.StartsWith("/Events", RedirectLocation(response).AbsolutePath);
	}

	[Fact]
	public async Task LogoutRequiresAntiforgeryAndEndsSession()
	{
		await using var database = await IsolatedSqlServerDatabase.CreateAsync();
		using var host = CreateHost(database, FixedClock());
		await CreateParticipantAsync(host);
		using var browser = CreateBrowserClient(host);
		await SignInThroughLoginFormAsync(browser);
		using var missingToken = await browser.PostAsync(
			"/Account/Logout", new FormUrlEncodedContent(new Dictionary<string, string>()));
		Assert.Equal(HttpStatusCode.BadRequest, missingToken.StatusCode);
		using var stillSignedIn = await browser.GetAsync("/Participant");
		Assert.Equal(HttpStatusCode.OK, stillSignedIn.StatusCode);
		var token = await AntiforgeryTokenAsync(browser, "/Participant");
		using var logout = await browser.PostAsync("/Account/Logout",
			new FormUrlEncodedContent(new Dictionary<string, string> { ["__RequestVerificationToken"] = token }));
		RedirectLocation(logout);
		using var afterLogout = await browser.GetAsync("/Participant");
		Assert.Equal("/Account/Login", RedirectLocation(afterLogout).AbsolutePath);
	}

	[Fact]
	public async Task OrganizerRole_AllowsProtectedTestEndpoint()
	{
		await using var database = await IsolatedSqlServerDatabase.CreateAsync();
		using var host = CreateHost(database, FixedClock());
		await CreateParticipantAsync(host);
		using (var scope = host.Services.CreateScope())
		{
			var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
			var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
			Assert.True((await roles.CreateAsync(new IdentityRole(RoleNames.Organizer))).Succeeded);
			var user = await users.FindByEmailAsync(ParticipantEmail);
			Assert.NotNull(user);
			Assert.True((await users.AddToRoleAsync(user!, RoleNames.Organizer)).Succeeded);
		}
		using var browser = CreateBrowserClient(host);
		await SignInThroughLoginFormAsync(browser);
		using var response = await browser.GetAsync("/__test-only/organizer");
		Assert.Equal(HttpStatusCode.OK, response.StatusCode);
	}
}
