using Composite.Items;

namespace Composite.Tests.Items;

public sealed class SubscriptionTests
{
    [Fact]
    public void Subscription_ReturnsMonthlyPriceAndZeroWeight()
    {
        var subscription = new Subscription("Cloud Storage", 300m);

        Assert.Equal(300m, subscription.GetPrice());
        Assert.Equal(0m, subscription.GetWeightKg());
    }

    [Fact]
    public void Subscription_CanBeAddedToBundle()
    {
        var bundle = new Bundle("Developer Kit", 0m);

        bundle.Add(new Subscription("Cloud Storage", 300m));

        Assert.Equal(300m, bundle.GetPrice());
        Assert.Equal(0m, bundle.GetWeightKg());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Subscription_EmptyName_Throws(string name)
    {
        Assert.Throws<ArgumentException>(() => new Subscription(name, 300m));
    }

    [Fact]
    public void Subscription_NegativePrice_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Subscription("Cloud Storage", -1m));
    }

    [Fact]
    public void Subscription_ToInvoiceLines_IsOneLineAtDepthZero()
    {
        var subscription = new Subscription("Cloud Storage", 300m);

        var line = Assert.Single(subscription.ToInvoiceLines());

        Assert.Equal(0, line.Depth);
        Assert.Equal("Cloud Storage", line.Name);
        Assert.Equal(300m, line.Amount);
    }
}
