using CampusEvents.Models;
using CampusEvents.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CampusEvents.Data;

public enum AdminBootstrapOutcome
{
	NotConfigured,
	IncompleteSettings,
	SkippedAdministratorExists,
	SkippedEmailInUse,
	Created,
	Failed
}

/// <summary>
/// Lesson 10: one-time creation of the first Administrator on a hosted (non-Development) environment.
/// It runs only while the operator has set both AdminBootstrap:Email and AdminBootstrap:Password in protected
/// host configuration. It never changes an existing account, never runs when any Administrator already exists,
/// and never logs the email or password. The operator removes both settings after the first successful start.
/// </summary>
public static class ProductionAdminBootstrap
{
	public const string EmailKey = "AdminBootstrap:Email";
	public const string PasswordKey = "AdminBootstrap:Password";
	public const string DisplayNameKey = "AdminBootstrap:DisplayName";
	private const string DefaultDisplayName = "CEMS Administrator";

	public static async Task<AdminBootstrapOutcome> RunAsync(
		IServiceProvider services, IConfiguration configuration, ILogger logger)
	{
		var email = configuration[EmailKey];
		var password = configuration[PasswordKey];

		if (string.IsNullOrWhiteSpace(email) && string.IsNullOrWhiteSpace(password))
		{
			return AdminBootstrapOutcome.NotConfigured;
		}

		if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
		{
			logger.LogWarning("Administrator bootstrap skipped: both settings are required.");
			return AdminBootstrapOutcome.IncompleteSettings;
		}

		try
		{
			using var scope = services.CreateScope();
			var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
			var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

			foreach (var roleName in new[] { RoleNames.Administrator, RoleNames.Organizer })
			{
				if (!await roleManager.RoleExistsAsync(roleName))
				{
					var roleResult = await roleManager.CreateAsync(new IdentityRole(roleName));
					if (!roleResult.Succeeded)
					{
						logger.LogError("Administrator bootstrap failed while creating a role: {Errors}",
							string.Join(", ", roleResult.Errors.Select(error => error.Code)));
						return AdminBootstrapOutcome.Failed;
					}
				}
			}

			var administrators = await userManager.GetUsersInRoleAsync(RoleNames.Administrator);
			if (administrators.Count > 0)
			{
				logger.LogInformation("Administrator bootstrap skipped: an Administrator already exists. " +
					"Remove the bootstrap settings from the host configuration.");
				return AdminBootstrapOutcome.SkippedAdministratorExists;
			}

			if (await userManager.FindByEmailAsync(email) is not null)
			{
				logger.LogWarning("Administrator bootstrap skipped: the configured email belongs to an existing account.");
				return AdminBootstrapOutcome.SkippedEmailInUse;
			}

			var displayName = configuration[DisplayNameKey];
			var user = new ApplicationUser
			{
				UserName = email,
				Email = email,
				DisplayName = string.IsNullOrWhiteSpace(displayName) ? DefaultDisplayName : displayName
			};

			var createResult = await userManager.CreateAsync(user, password);
			if (!createResult.Succeeded)
			{
				logger.LogError("Administrator bootstrap failed while creating the account: {Errors}",
					string.Join(", ", createResult.Errors.Select(error => error.Code)));
				return AdminBootstrapOutcome.Failed;
			}

			var addResult = await userManager.AddToRoleAsync(user, RoleNames.Administrator);
			if (!addResult.Succeeded)
			{
				logger.LogError("Administrator bootstrap failed while assigning the role: {Errors}",
					string.Join(", ", addResult.Errors.Select(error => error.Code)));
				return AdminBootstrapOutcome.Failed;
			}

			logger.LogWarning("Security action {Action} by {ActorId} on {TargetType}/{TargetId}: {Outcome}. " +
				"Remove the bootstrap settings from the host configuration.",
				"AdminBootstrap", "host-configuration", "User", user.Id, "Succeeded");
			return AdminBootstrapOutcome.Created;
		}
		catch (Exception exception)
		{
			// The type only: no message, which could include connection details.
			logger.LogError("Administrator bootstrap failed with {ExceptionType}.", exception.GetType().Name);
			return AdminBootstrapOutcome.Failed;
		}
	}
}
