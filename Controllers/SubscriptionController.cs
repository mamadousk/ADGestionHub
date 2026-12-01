using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdGestionHub.Controllers;

/// The current plan and the comparison of the commercial offers. Billing itself is
/// handled outside this screen; the page states the plan, its period and what it includes.
[Authorize]
public sealed class SubscriptionController : Controller
{
    [HttpGet]
    public IActionResult Index() => View();
}
