
namespace FactoryMethod.Factory
{
    public interface IPaymentFactory
    {
        IPayment Create(PaymentMethod method);
    }
}
