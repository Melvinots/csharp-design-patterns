using System.ComponentModel.DataAnnotations;
using Facade.Models;

namespace Facade.Tests
{
    public class CancelOrderRequestTests
    {
        private static bool IsValid(CancelOrderRequest request)
            => Validator.TryValidateObject(
                request,
                new ValidationContext(request),
                new List<ValidationResult>(),
                validateAllProperties: true);

        [Fact]
        public void Reason_WithText_IsValid()
        {
            Assert.True(IsValid(new CancelOrderRequest("Changed my mind")));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Reason_NullOrBlank_IsInvalid(string? reason)
        {
            Assert.False(IsValid(new CancelOrderRequest(reason!)));
        }

        [Fact]
        public void Reason_LongerThan500Characters_IsInvalid()
        {
            Assert.False(IsValid(new CancelOrderRequest(new string('x', 501))));
        }

        [Fact]
        public void Reason_Exactly500Characters_IsValid()
        {
            Assert.True(IsValid(new CancelOrderRequest(new string('x', 500))));
        }
    }
}
