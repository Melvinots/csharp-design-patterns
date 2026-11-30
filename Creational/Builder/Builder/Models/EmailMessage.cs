
namespace Builder.Models
{
    public class EmailMessage
    {
        public IReadOnlyList<string> To { get; }
        public IReadOnlyList<string> Cc { get; }
        public IReadOnlyList<string> Bcc { get; }

        public string Subject { get; }

        public string? TextBody { get; }
        public string? HtmlBody { get; }

        public IReadOnlyList<EmailAttachment> Attachments { get; }

        internal EmailMessage
        (
            IReadOnlyList<string> to,
            IReadOnlyList<string> cc,
            IReadOnlyList<string> bcc,
            string subject,
            string? textBody,
            string? htmlBody,
            IReadOnlyList<EmailAttachment> attachments
        )
        {
            To = to;
            Cc = cc;
            Bcc = bcc;
            Subject = subject;
            TextBody = textBody;
            HtmlBody = htmlBody;
            Attachments = attachments;
        }
    }
}
