using Proxy.Models;
using Proxy.Services;

namespace Proxy.Tests;

public sealed class FinanceAccessPolicyTests
{
    [Theory]
    [InlineData("Finance", true)]
    [InlineData("Support", false)]
    [InlineData("finance", false)] // case-sensitive on purpose: fail closed
    [InlineData("", false)]
    public void CanAccess_DependsOnRole(string role, bool expected)
    {
        var policy = new FinanceAccessPolicy(new CurrentUser("Melvin", role));

        Assert.Equal(expected, policy.CanAccess(101));
    }
}
