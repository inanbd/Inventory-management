using System.Security.Claims;
using InventoryManagement.Web.Models.Entities;
using Microsoft.AspNetCore.Identity;

namespace InventoryManagement.Web.Services;

public class CurrentUserContext : ICurrentUserContext
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly UserManager<ApplicationUser> _userManager;
    private ApplicationUser? _cachedUser;
    private bool _loaded;

    public CurrentUserContext(
        IHttpContextAccessor httpContextAccessor,
        UserManager<ApplicationUser> userManager)
    {
        _httpContextAccessor = httpContextAccessor;
        _userManager = userManager;
    }

    public int? UserId
    {
        get
        {
            var id = _httpContextAccessor.HttpContext?.User
                .FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(id, out var value) ? value : null;
        }
    }

    public async Task<ApplicationUser?> GetUserAsync()
    {
        if (_loaded)
            return _cachedUser;

        var principal = _httpContextAccessor.HttpContext?.User;
        if (principal?.Identity?.IsAuthenticated == true)
            _cachedUser = await _userManager.GetUserAsync(principal);

        _loaded = true;
        return _cachedUser;
    }

    public async Task<int?> GetCompanyIdAsync()
    {
        var user = await GetUserAsync();
        return user?.CompanyId;
    }
}
