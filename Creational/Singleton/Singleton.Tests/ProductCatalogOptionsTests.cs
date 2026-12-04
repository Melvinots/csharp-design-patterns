using System.ComponentModel.DataAnnotations;
using Singleton.Features.ProductCatalog;

namespace Singleton.Tests
{
    public class ProductCatalogOptionsTests
    {
        [Fact]
        public void Default_IsTenMinutes_AndValid()
        {
            var options = new ProductCatalogOptions();

            Assert.Equal(TimeSpan.FromMinutes(10), options.RefreshInterval);
            Assert.True(IsValid(options));
        }

        [Theory]
        [InlineData(10)]
        [InlineData(600)]
        [InlineData(86_400)]
        public void RefreshInterval_WithinRange_IsValid(int seconds)
        {
            var options = new ProductCatalogOptions { RefreshInterval = TimeSpan.FromSeconds(seconds) };

            Assert.True(IsValid(options));
        }

        [Theory]
        [InlineData(-30)]
        [InlineData(0)]
        [InlineData(9)]
        [InlineData(86_401)]
        public void RefreshInterval_OutOfRange_IsInvalid(int seconds)
        {
            var options = new ProductCatalogOptions { RefreshInterval = TimeSpan.FromSeconds(seconds) };

            Assert.False(IsValid(options));
        }

        private static bool IsValid(ProductCatalogOptions options)
            => Validator.TryValidateObject(
                options,
                new ValidationContext(options),
                new List<ValidationResult>(),
                validateAllProperties: true);
    }
}
