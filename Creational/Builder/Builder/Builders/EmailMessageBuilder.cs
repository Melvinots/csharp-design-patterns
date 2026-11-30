using Builder.Models;

namespace Builder.Builders
{
    public class EmailMessageBuilder
    {
        private readonly List<string> _to = new();
        private readonly List<string> _cc = new();
        private readonly List<string> _bcc = new();
        private readonly List<EmailAttachment> _attachments = new();

        private string? _subject;
        private string? _textBody;
        private string? _htmlBody;

        private const long MaxTotalAttachmentBytes = 10 * 1024 * 1024;

        public EmailMessageBuilder To(string recipient)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(recipient);
            _to.Add(recipient);
            return this;
        }

        public EmailMessageBuilder Cc(string recipient)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(recipient);
            _cc.Add(recipient);
            return this;
        }

        public EmailMessageBuilder Bcc(string recipient)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(recipient);
            _bcc.Add(recipient);
            return this;
        }

        public EmailMessageBuilder WithSubject(string subject)
        {
            _subject = subject;
            return this;
        }

        public EmailMessageBuilder WithTextBody(string body)
        {
            _textBody = body;
            return this;
        }

        public EmailMessageBuilder WithHtmlBody(string body)
        {
            _htmlBody = body;
            return this;
        }

        public EmailMessageBuilder AddAttachment(EmailAttachment attachment)
        {
            ArgumentNullException.ThrowIfNull(attachment);
            _attachments.Add(attachment);
            return this;
        }

        public EmailMessage Build()
        {
            if (_to.Count == 0 && _cc.Count == 0 && _bcc.Count == 0)
                throw new InvalidOperationException("At least one recipient is required.");
            if (string.IsNullOrWhiteSpace(_subject))
                throw new InvalidOperationException("Subject is required.");
            if (string.IsNullOrWhiteSpace(_textBody) && string.IsNullOrWhiteSpace(_htmlBody))
                throw new InvalidOperationException("At least one body (text or HTML) is required.");
            if (_attachments.Sum(a => a.SizeBytes) > MaxTotalAttachmentBytes)
                throw new InvalidOperationException("The total size of attachments exceeds the maximum limit.");

            return new EmailMessage(
                _to.ToList().AsReadOnly(),
                _cc.ToList().AsReadOnly(),
                _bcc.ToList().AsReadOnly(),
                _subject, _textBody, _htmlBody,
                _attachments.ToList().AsReadOnly());
        }
    }
}
