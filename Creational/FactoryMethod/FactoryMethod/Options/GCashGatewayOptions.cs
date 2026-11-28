
namespace FactoryMethod.Options
{
    public class GCashGatewayOptions
    {
        public const string SectionName = "GCashGateway";

        [Required]
        public string MerchantId { get; set; } = string.Empty;

        [Required]
        public string MerchantSecret { get; set; } = string.Empty;
    }
}
