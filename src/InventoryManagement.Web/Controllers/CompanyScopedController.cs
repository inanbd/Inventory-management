using InventoryManagement.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace InventoryManagement.Web.Controllers;

/// <summary>
/// Base controller for modules that operate on company-scoped data. Guarantees the
/// signed-in user belongs to a company and exposes <see cref="CompanyId"/> to actions.
/// </summary>
[Authorize]
public abstract class CompanyScopedController : Controller
{
    private readonly ICurrentUserContext _currentUser;

    protected CompanyScopedController(ICurrentUserContext currentUser)
    {
        _currentUser = currentUser;
    }

    protected int CompanyId { get; private set; }

    public override async Task OnActionExecutionAsync(
        ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var companyId = await _currentUser.GetCompanyIdAsync();
        if (companyId is null)
        {
            context.Result = RedirectToAction("Create", "Company");
            return;
        }

        CompanyId = companyId.Value;
        await next();
    }
}
