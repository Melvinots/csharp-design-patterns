namespace Bridge.Models;

/// <summary>
/// The channel-neutral content. Notifications build it, channels render it.
/// Neither side knows anything about the other: this record is what they share.
/// </summary>
public sealed record Message
{
    public string Title { get; }

    public string Body { get; }

    public Message(string title, string body)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Title cannot be blank.", nameof(title));

        if (string.IsNullOrWhiteSpace(body))
            throw new ArgumentException("Body cannot be blank.", nameof(body));

        Title = title;
        Body = body;
    }
}
