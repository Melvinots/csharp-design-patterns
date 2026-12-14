using Builder.Builders;
using Builder.Models;
using Shared;

DemoConsole.Title("Builder Pattern: Email Message Construction Demo");

DemoConsole.Section($"Building email...");
var message = new EmailMessageBuilder()
    .To("customer@example.com")
    .To("another@example.com")
    .Cc("manager@example.com")
    .Bcc("boss@example.com")
    .WithSubject("Order Confirmation")
    .WithTextBody("Your order has been confirmed.")
    .WithHtmlBody("<p>Your order has been <strong>confirmed</strong>.</p>")
    .AddAttachment(new EmailAttachment("invoice.pdf", 2_000_000))
    .Build();

DemoConsole.Info($"To: ", string.Join(", ", message.To));
DemoConsole.Info($"Cc: ", string.Join(", ", message.Cc));
DemoConsole.Info($"Bcc: ", string.Join(", ", message.Bcc));
DemoConsole.Info($"Subject: ", message.Subject);
DemoConsole.Info($"Text Body: ", message.TextBody);
DemoConsole.Info($"Html Body: ", message.HtmlBody);
DemoConsole.Info($"Attachments: ", string.Join(", ", message.Attachments.Select(a => a.FileName)));

DemoConsole.WaitForExit();