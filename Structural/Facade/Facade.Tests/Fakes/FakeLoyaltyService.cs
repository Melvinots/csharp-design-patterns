using Facade.Interfaces;

namespace Facade.Tests.Fakes
{
    public sealed class FakeLoyaltyService : ILoyaltyService
    {
        public Exception? ExceptionToThrow { get; set; }

        public List<(string CustomerId, int Points)> Revoked { get; } = [];

        public int Calls { get; private set; }

        public void Revoke(string customerId, int points)
        {
            Calls++;
            Revoked.Add((customerId, points));

            if (ExceptionToThrow is not null)
            {
                throw ExceptionToThrow;
            }
        }
    }
}
