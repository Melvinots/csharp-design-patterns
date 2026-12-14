namespace Facade.Interfaces
{
    public interface ILoyaltyService
    {
        void Revoke(string customerId, int points);
    }
}
