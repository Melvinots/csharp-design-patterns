using Bridge.Models;

namespace Bridge.Tests.Models;

public sealed class MessageTests
{
    [Fact]
    public void Message_KeepsTitleAndBody()
    {
        var message = new Message("Title", "Body");

        Assert.Equal("Title", message.Title);
        Assert.Equal("Body", message.Body);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t")]
    public void Message_RejectsBlankTitle(string title)
    {
        Assert.Throws<ArgumentException>(() => new Message(title, "Valid body"));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Message_RejectsBlankBody(string body)
    {
        Assert.Throws<ArgumentException>(() => new Message("Valid title", body));
    }

    [Fact]
    public void Message_RejectsNullTitle()
    {
        Assert.Throws<ArgumentException>(() => new Message(null!, "Valid body"));
    }

    [Fact]
    public void Message_RejectsNullBody()
    {
        Assert.Throws<ArgumentException>(() => new Message("Valid title", null!));
    }
}
