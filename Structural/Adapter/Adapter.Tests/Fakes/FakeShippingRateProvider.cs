using Adapter.Interfaces;
using Adapter.Models;

namespace Adapter.Tests.Fakes
{
    /// <summary>Hand-written fake that records every call it receives.</summary>
    public sealed class FakeShippingRateProvider : IShippingRateProvider
    {
        private readonly List<Call> _calls = [];

        public ShippingRate Rate { get; set; } = new(150m, "PHP");

        public Exception? ExceptionToThrow { get; set; }

        public IReadOnlyList<Call> Calls => _calls;

        public Task<ShippingRate> GetRateAsync(
            string fromZip,
            string toZip,
            double weightKg,
            CancellationToken ct = default)
        {
            _calls.Add(new Call(fromZip, toZip, weightKg, ct));

            return ExceptionToThrow is null
                ? Task.FromResult(Rate)
                : Task.FromException<ShippingRate>(ExceptionToThrow);
        }

        public sealed record Call(string FromZip, string ToZip, double WeightKg, CancellationToken Ct);
    }
}
