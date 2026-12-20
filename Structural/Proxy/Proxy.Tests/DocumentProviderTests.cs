using Proxy.Models;
using Proxy.Services;
using Proxy.Tests.Fakes;

namespace Proxy.Tests;

public sealed class DocumentProviderTests
{
    private static DocumentProvider CreateProvider(
        FakeDocumentStorage storage,
        FakeAccessPolicy? policy = null,
        FakeAuditLog? audit = null)
    {
        var catalog = new FakeDocumentCatalog(
            new DocumentInfo(101, "Financial Report"),
            new DocumentInfo(102, "Payroll Summary"));

        return new DocumentProvider(
            catalog,
            storage,
            policy ?? new FakeAccessPolicy(),
            audit ?? new FakeAuditLog(),
            new CurrentUser("Melvin", "Finance"),
            TimeProvider.System);
    }

    [Fact]
    public async Task GetAsync_WhenIdIsUnknown_ReturnsNull()
    {
        var provider = CreateProvider(new FakeDocumentStorage());

        var document = await provider.GetAsync(999);

        Assert.Null(document);
    }

    [Fact]
    public async Task GetAsync_WhenIdIsKnown_ReturnsTitleWithoutDownloading()
    {
        var storage = new FakeDocumentStorage();
        var provider = CreateProvider(storage);

        var document = await provider.GetAsync(102);

        Assert.NotNull(document);
        Assert.Equal(102, document!.Id);
        Assert.Equal("Payroll Summary", document.Title);
        Assert.Equal(0, storage.DownloadCount);
    }

    [Fact]
    public async Task GetAsync_ReturnedDocument_IsProtected()
    {
        var storage = new FakeDocumentStorage();
        var policy = new FakeAccessPolicy { IsAllowed = false };
        var audit = new FakeAuditLog();
        var provider = CreateProvider(storage, policy, audit);

        var document = await provider.GetAsync(101);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => document!.GetContentAsync());

        Assert.Equal(0, storage.DownloadCount);
        Assert.Single(audit.Attempts);
    }

    [Fact]
    public async Task GetAsync_ReturnedDocument_LoadsContentOfTheRequestedId()
    {
        var storage = new FakeDocumentStorage();
        var audit = new FakeAuditLog();
        var provider = CreateProvider(storage, audit: audit);

        var document = await provider.GetAsync(102);
        var content = await document!.GetContentAsync();

        Assert.Equal("Content of document 102", content);
        Assert.Equal(1, storage.RequestedIds.Count);
        Assert.Equal(102, storage.RequestedIds[0]);

        var attempt = Assert.Single(audit.Attempts);
        Assert.Equal("Melvin", attempt.UserName);
        Assert.Equal(102, attempt.DocumentId);
    }
}
