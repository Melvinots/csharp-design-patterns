namespace Iterator.Orders;

/// <summary>A service that hands out orders in pages. Loading a page is slow, so nobody should load more than needed.</summary>
public interface IOrderSource
{
    /// <param name="pageNumber">The first page is 1.</param>
    OrderPage LoadPage(int pageNumber);
}

public sealed record OrderPage(IReadOnlyList<Order> Orders, bool HasMore);
