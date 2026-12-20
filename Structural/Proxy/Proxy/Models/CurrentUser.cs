namespace Proxy.Models;

/// <summary>
/// The caller. In ASP.NET Core this would be built per request from <c>HttpContext.User</c>.
/// </summary>
public sealed record CurrentUser(string Name, string Role);
