
namespace FactoryMethod.Options
{
    public class StripeClientOptions
    {
        public const string SectionName = "StripeClient";

        [Required]
        public string ApiKey { get; set; } = string.Empty;
    }
}
