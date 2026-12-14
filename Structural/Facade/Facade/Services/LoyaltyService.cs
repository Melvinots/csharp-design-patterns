using Facade.Interfaces;

namespace Facade.Services
{
    /// <summary>SIMULATED loyalty programme.</summary>
    public sealed class LoyaltyService : ILoyaltyService
    {
        public void Revoke(string customerId, int points)
        {
            Console.WriteLine($"[Loyalty] Revoked {points} points from {customerId}.");
        }
    }
}
