using Microsoft.AspNetCore.Mvc;

namespace CampusEvents.Tests;

// Test-only endpoint that raises an unexpected exception. It exists only in the test assembly
// and is added to a test host explicitly; the application itself has no fault route.
[Route("__test-only/fault")]
public sealed class TestOnlyFaultController : Controller
{
	public const string SecretDetail = "Lesson9-SecretFaultDetail-7731";

	[HttpGet]
	public IActionResult Index() => throw new InvalidOperationException(SecretDetail);
}
