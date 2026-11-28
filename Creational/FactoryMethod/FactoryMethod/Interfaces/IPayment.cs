
namespace FactoryMethod.Interfaces
{
    public interface IPayment
    {
        PaymentMethod Method { get; }
        Task<PaymentResult> PayAsync(Order order, CancellationToken ct = default);
    }
}
