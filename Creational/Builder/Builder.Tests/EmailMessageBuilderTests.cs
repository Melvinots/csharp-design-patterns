using Builder.Builders;
using Builder.Models;

namespace Builder.Tests
{
    public class EmailMessageBuilderTests
    {
        private const long MaxTotalAttachmentBytes = 10 * 1024 * 1024;

        [Fact]
        public void Build_BuilderModifiedAfterBuild_OriginalMessageRemainsUnchanged()
        {
            // Arrange
            var builder = new EmailMessageBuilder()
                .To("first@example.com")
                .WithSubject("Test Email")
                .WithTextBody("Hello!");

            // Act
            var firstMessage = builder.Build();

            builder.To("second@example.com");

            // Assert
            Assert.Single(firstMessage.To);
            Assert.Contains("first@example.com", firstMessage.To);
            Assert.DoesNotContain("second@example.com", firstMessage.To);
        }

        [Fact]
        public void Build_ValidMessage_ReturnsEmailMessage()
        {
            // Arrange
            var builder = new EmailMessageBuilder()
                .To("customer@example.com")
                .Cc("manager@example.com")
                .WithSubject("Order Confirmation")
                .WithTextBody("Your order has been confirmed.")
                .AddAttachment(new EmailAttachment("invoice.pdf", 2_000_000));

            // Act
            var message = builder.Build();

            // Assert
            Assert.Equal("Order Confirmation", message.Subject);
            Assert.Equal("Your order has been confirmed.", message.TextBody);
            Assert.Contains("customer@example.com", message.To);
            Assert.Contains("manager@example.com", message.Cc);
            Assert.Single(message.Attachments);
        }

        [Fact]
        public void Build_NoRecipient_ThrowsInvalidOperationException()
        {
            // Arrange
            var builder = new EmailMessageBuilder()
                .WithSubject("Test Email")
                .WithTextBody("Hello!");

            // Act & Assert
            Assert.Throws<InvalidOperationException>(() => builder.Build());
        }

        [Theory]
        [InlineData("", "Hello")]  // Empty subject
        [InlineData("Hi", "")]     // Empty body
        public void Build_MissingRequiredPart_ThrowsInvalidOperationException(string subject, string body)
        {
            // Arrange
            var builder = new EmailMessageBuilder()
                .To("customer@example.com")
                .WithSubject(subject)
                .WithTextBody(body);

            // Act & Assert
            Assert.Throws<InvalidOperationException>(() => builder.Build());
        }

        [Fact]
        public void Build_HtmlOnlyBody_ReturnsEmailMessage()
        {
            // Arrange
            var builder = new EmailMessageBuilder()
                .To("customer@example.com")
                .WithSubject("HTML Email")
                .WithHtmlBody("<h1>Hello!</h1>");

            // Act
            var message = builder.Build();

            // Assert
            Assert.Equal("<h1>Hello!</h1>", message.HtmlBody);
            Assert.Null(message.TextBody);
        }

        [Fact]
        public void Build_AttachmentsAtExactLimit_ReturnsEmailMessage()
        {
            // Arrange
            var builder = new EmailMessageBuilder()
                .To("customer@example.com")
                .WithSubject("Test Email")
                .WithTextBody("Hello!")
                .AddAttachment(new EmailAttachment("file1.zip", 5 * 1024 * 1024))
                .AddAttachment(new EmailAttachment("file2.zip", 5 * 1024 * 1024));

            // Act
            var message = builder.Build();

            // Assert
            Assert.Equal(2, message.Attachments.Count);
        }

        [Fact]
        public void Build_AttachmentsOneByteOverLimit_ThrowsInvalidOperationException()
        {
            // Arrange
            var builder = new EmailMessageBuilder()
                .To("customer@example.com")
                .WithSubject("Test Email")
                .WithTextBody("Hello!")
                .AddAttachment(new EmailAttachment("file1.zip", MaxTotalAttachmentBytes))
                .AddAttachment(new EmailAttachment("file2.zip", 1));

            // Act & Assert
            Assert.Throws<InvalidOperationException>(() => builder.Build());
        }
    }
}
