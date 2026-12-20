using Proxy.Interfaces;
using Proxy.Models;
using Proxy.Services;
using Proxy.Tests.Fakes;

namespace Proxy.Tests;

public sealed class DocumentProxyTests
{
    private const int DocumentId = 101;

    private static readonly DateTimeOffset FixedTime =
        new(2026, 12, 16, 10, 0, 0, TimeSpan.Zero);

    private static DocumentProxy CreateProxy(
        FakeDocumentStorage storage,
        FakeAccessPolicy? policy = null,
        FakeAuditLog? audit = null,
        IDocument? realDocument = null)
    {
        return new DocumentProxy(
            realDocument ?? new RemoteDocument(DocumentId, "Financial Report", storage),
            policy ?? new FakeAccessPolicy(),
            audit ?? new FakeAuditLog(),
            new CurrentUser("Melvin", "Finance"),
            new FixedTimeProvider(FixedTime));
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    /// <summary>A real document that is NOT a <see cref="RemoteDocument"/>, e.g. a wrapped one.</summary>
    private sealed class StubDocument(int id) : IDocument
    {
        public int Id => id;
        public string Title => "Wrapped document";
        public Task<string> GetContentAsync(CancellationToken ct = default)
            => Task.FromResult("Stub content");
    }

    // ---------- Virtual (lazy) proxy

    [Fact]
    public void IdAndTitle_NeverTouchPolicyAuditOrStorage()
    {
        var storage = new FakeDocumentStorage();
        var policy = new FakeAccessPolicy();
        var audit = new FakeAuditLog();

        var proxy = CreateProxy(storage, policy, audit);

        Assert.Equal(DocumentId, proxy.Id);
        Assert.Equal("Financial Report", proxy.Title);

        Assert.Equal(0, storage.DownloadCount);
        Assert.Empty(policy.CheckedDocumentIds);
        Assert.Empty(audit.Attempts);
    }

    [Fact]
    public async Task GetContentAsync_WhenAllowed_ReturnsRealContent()
    {
        var storage = new FakeDocumentStorage();
        var proxy = CreateProxy(storage);

        var content = await proxy.GetContentAsync();

        Assert.Equal("Content of document 101", content);
    }

    [Fact]
    public async Task GetContentAsync_WhenCalledAgain_ReusesDownloadedContent()
    {
        var storage = new FakeDocumentStorage();
        var audit = new FakeAuditLog();
        var proxy = CreateProxy(storage, audit: audit);

        var first = await proxy.GetContentAsync();
        var second = await proxy.GetContentAsync();

        Assert.Equal(first, second);
        Assert.Equal(1, storage.DownloadCount);
        Assert.Equal(2, audit.Attempts.Count); // reuse is not an excuse to skip the audit
    }

    // ---------- Protection proxy

    [Fact]
    public async Task GetContentAsync_WhenAccessDenied_NeverDownloads()
    {
        var storage = new FakeDocumentStorage();
        var policy = new FakeAccessPolicy { IsAllowed = false };
        var audit = new FakeAuditLog();

        var proxy = CreateProxy(storage, policy, audit);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => proxy.GetContentAsync());

        Assert.Equal(0, storage.DownloadCount);
        Assert.Empty(storage.RequestedIds);

        var attempt = Assert.Single(audit.Attempts);
        Assert.False(attempt.IsAllowed);
    }

    [Fact]
    public async Task GetContentAsync_WhenAccessRevokedAfterLoad_StillDenies()
    {
        var storage = new FakeDocumentStorage();
        var policy = new FakeAccessPolicy();
        var proxy = CreateProxy(storage, policy);

        await proxy.GetContentAsync();        // allowed, content is now cached
        policy.IsAllowed = false;             // access revoked

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => proxy.GetContentAsync());

        Assert.Equal(1, storage.DownloadCount);
    }

    [Fact]
    public async Task GetContentAsync_DeniedMessage_DoesNotLeakUserName()
    {
        var policy = new FakeAccessPolicy { IsAllowed = false };
        var proxy = CreateProxy(new FakeDocumentStorage(), policy);

        var ex = await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => proxy.GetContentAsync());

        Assert.DoesNotContain("Melvin", ex.Message);
    }

    // ---------- Audit

    [Fact]
    public async Task GetContentAsync_RecordsAllowedAndDeniedAttempts()
    {
        var storage = new FakeDocumentStorage();
        var policy = new FakeAccessPolicy();
        var audit = new FakeAuditLog();

        var proxy = CreateProxy(storage, policy, audit);

        await proxy.GetContentAsync();        // allowed

        policy.IsAllowed = false;
        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => proxy.GetContentAsync());   // denied

        Assert.Equal(2, audit.Attempts.Count);

        var allowed = audit.Attempts[0];
        var denied = audit.Attempts[1];

        Assert.True(allowed.IsAllowed);
        Assert.False(denied.IsAllowed);

        Assert.Equal("Melvin", allowed.UserName);
        Assert.Equal("Melvin", denied.UserName);

        Assert.Equal(DocumentId, allowed.DocumentId);
        Assert.Equal(DocumentId, denied.DocumentId);

        Assert.Equal(FixedTime, allowed.Timestamp);
        Assert.Equal(FixedTime, denied.Timestamp);

        // Only the allowed attempt downloads content.
        Assert.Equal(1, storage.DownloadCount);
    }

    [Fact]
    public async Task GetContentAsync_UsesRealDocumentId_EvenWhenRealDocumentIsNotRemoteDocument()
    {
        var policy = new FakeAccessPolicy();
        var audit = new FakeAuditLog();

        var proxy = CreateProxy(
            new FakeDocumentStorage(), policy, audit, realDocument: new StubDocument(202));

        await proxy.GetContentAsync();

        var attempt = Assert.Single(audit.Attempts);
        Assert.Equal(202, attempt.DocumentId);

        Assert.Equal(1, policy.CheckedDocumentIds.Count);
        Assert.Equal(202, policy.CheckedDocumentIds[0]);
    }

    // ---------- Shared, at-most-once loading

    [Fact]
    public async Task GetContentAsync_WhenCalledConcurrently_DownloadsOnlyOnce()
    {
        // These calls interleave on ONE thread (each runs until its first await).
        // That checks de-duplication; the many-threads test below checks the lock.
        var storage = new FakeDocumentStorage();

        var downloadStarted = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseDownload = new TaskCompletionSource<string>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        storage.OnDownloadAsync = _ =>
        {
            downloadStarted.SetResult();
            return releaseDownload.Task;
        };

        var proxy = CreateProxy(storage);

        const int concurrentCalls = 20;

        var tasks = Enumerable.Range(0, concurrentCalls)
            .Select(_ => proxy.GetContentAsync())
            .ToArray();

        await downloadStarted.Task;

        // Assert while the download is still running.
        Assert.Equal(1, storage.DownloadCount);

        releaseDownload.SetResult("Financial content");

        var results = await Task.WhenAll(tasks);

        Assert.Equal(concurrentCalls, results.Length);
        Assert.All(results, result => Assert.Equal("Financial content", result));
        Assert.Equal(1, storage.DownloadCount);
    }

    [Fact]
    public async Task GetContentAsync_WhenCalledFromManyThreads_DownloadsOnlyOnce()
    {
        // Dedicated threads give real parallelism even on a 1-core machine.
        // The storage blocks briefly on purpose: that widens the window in which a proxy
        // WITHOUT its lock would let a second thread start a second download.
        for (var round = 0; round < 20; round++)
        {
            var storage = new FakeDocumentStorage
            {
                OnDownloadAsync = _ =>
                {
                    Thread.Sleep(5); // synchronous on purpose
                    return Task.FromResult("content");
                },
            };

            var proxy = CreateProxy(storage);

            using var startGate = new ManualResetEventSlim(false);

            var tasks = Enumerable.Range(0, 8)
                .Select(_ => Task.Factory.StartNew(
                    () =>
                    {
                        startGate.Wait();
                        return proxy.GetContentAsync();
                    },
                    TaskCreationOptions.LongRunning).Unwrap())
                .ToArray();

            startGate.Set();

            var results = await Task.WhenAll(tasks);

            Assert.Equal(1, storage.DownloadCount);
            Assert.All(results, result => Assert.Equal("content", result));
        }
    }

    // ---------- Failure recovery

    [Fact]
    public async Task GetContentAsync_WhenFirstDownloadFails_RetriesNextCall()
    {
        var storage = new FakeDocumentStorage();

        storage.OnDownloadAsync = _ =>
        {
            if (storage.DownloadCount == 1)
            {
                throw new HttpRequestException("Simulated network failure.");
            }

            return Task.FromResult("Recovered content");
        };

        var proxy = CreateProxy(storage);

        await Assert.ThrowsAsync<HttpRequestException>(
            () => proxy.GetContentAsync());

        var result = await proxy.GetContentAsync();

        Assert.Equal("Recovered content", result);
        Assert.Equal(2, storage.DownloadCount);
    }

    [Fact]
    public async Task GetContentAsync_WhenSharedDownloadFails_AllWaitersFail_ThenNextCallRetries()
    {
        var storage = new FakeDocumentStorage();

        var downloadStarted = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseDownload = new TaskCompletionSource<string>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        var attempt = 0;

        storage.OnDownloadAsync = _ =>
        {
            if (Interlocked.Increment(ref attempt) == 1)
            {
                downloadStarted.SetResult();
                return releaseDownload.Task;
            }

            return Task.FromResult("Recovered content");
        };

        var proxy = CreateProxy(storage);

        var waiters = Enumerable.Range(0, 5)
            .Select(_ => proxy.GetContentAsync())
            .ToArray();

        await downloadStarted.Task;

        releaseDownload.SetException(new HttpRequestException("Simulated network failure."));

        foreach (var waiter in waiters)
        {
            await Assert.ThrowsAsync<HttpRequestException>(() => waiter);
        }

        Assert.Equal(1, storage.DownloadCount); // one shared failure, not five attempts

        var recovered = await proxy.GetContentAsync();

        Assert.Equal("Recovered content", recovered);
        Assert.Equal(2, storage.DownloadCount);
    }

    [Fact]
    public async Task GetContentAsync_WhenSharedDownloadFailsAfterEveryWaiterLeft_NextCallRetries()
    {
        var storage = new FakeDocumentStorage();

        var downloadStarted = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseDownload = new TaskCompletionSource<string>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        var attempt = 0;

        storage.OnDownloadAsync = _ =>
        {
            if (Interlocked.Increment(ref attempt) == 1)
            {
                downloadStarted.SetResult();
                return releaseDownload.Task;
            }

            return Task.FromResult("Recovered content");
        };

        var proxy = CreateProxy(storage);

        using var cts = new CancellationTokenSource();

        var onlyCaller = proxy.GetContentAsync(cts.Token);
        await downloadStarted.Task;

        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => onlyCaller);

        // The download now fails while nobody is waiting for it.
        releaseDownload.SetException(new HttpRequestException("Simulated network failure."));
        await Assert.ThrowsAsync<HttpRequestException>(() => storage.LastDownload!);

        // The next caller must get a fresh attempt, not the stale failure nobody saw.
        var content = await proxy.GetContentAsync();

        Assert.Equal("Recovered content", content);
        Assert.Equal(2, storage.DownloadCount);
    }

    [Fact]
    public async Task GetContentAsync_WhenDownloadItselfIsCancelled_NextCallRetries()
    {
        // For example a storage timeout: the download is cancelled, but the CALLER never cancelled.
        var storage = new FakeDocumentStorage();
        var attempt = 0;

        storage.OnDownloadAsync = _ =>
            Interlocked.Increment(ref attempt) == 1
                ? Task.FromCanceled<string>(new CancellationToken(canceled: true))
                : Task.FromResult("Recovered content");

        var proxy = CreateProxy(storage);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => proxy.GetContentAsync());

        var content = await proxy.GetContentAsync();

        Assert.Equal("Recovered content", content);
        Assert.Equal(2, storage.DownloadCount);
    }

    // ---------- Cancellation

    [Fact]
    public async Task GetContentAsync_WhenOneCallerCancels_OthersStillComplete()
    {
        var storage = new FakeDocumentStorage();

        var downloadStarted = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseDownload = new TaskCompletionSource<string>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        storage.OnDownloadAsync = _ =>
        {
            downloadStarted.SetResult();
            return releaseDownload.Task;
        };

        var proxy = CreateProxy(storage);

        using var cts = new CancellationTokenSource();

        var callerA = proxy.GetContentAsync(cts.Token);

        await downloadStarted.Task;

        var callerB = proxy.GetContentAsync();

        cts.Cancel();

        // Caller A stops waiting.
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => callerA);

        // The shared download is still running.
        Assert.Equal(1, storage.DownloadCount);

        releaseDownload.SetResult("Shared content");

        // Caller B still receives the content.
        var result = await callerB;

        Assert.Equal("Shared content", result);
        Assert.Equal(1, storage.DownloadCount);
    }

    [Fact]
    public async Task GetContentAsync_WhenOneCallerCancels_LaterCallerJoinsSameDownload()
    {
        var storage = new FakeDocumentStorage();

        var downloadStarted = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseDownload = new TaskCompletionSource<string>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        storage.OnDownloadAsync = _ =>
        {
            downloadStarted.SetResult();
            return releaseDownload.Task;
        };

        var proxy = CreateProxy(storage);

        using var cts = new CancellationTokenSource();

        var callerA = proxy.GetContentAsync(cts.Token);
        await downloadStarted.Task;

        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => callerA);

        // A new caller arrives AFTER the cancellation: it must join, not restart, the load.
        var callerC = proxy.GetContentAsync();

        Assert.Equal(1, storage.DownloadCount);

        releaseDownload.SetResult("Shared content");

        Assert.Equal("Shared content", await callerC);
        Assert.Equal(1, storage.DownloadCount);
    }

    [Fact]
    public async Task GetContentAsync_WhenTokenAlreadyCancelled_DoesNothing()
    {
        var storage = new FakeDocumentStorage();
        var policy = new FakeAccessPolicy();
        var audit = new FakeAuditLog();
        var proxy = CreateProxy(storage, policy, audit);

        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => proxy.GetContentAsync(cts.Token));

        Assert.Equal(0, storage.DownloadCount);
        Assert.Empty(policy.CheckedDocumentIds);
        Assert.Empty(audit.Attempts);
    }

    // ---------- Construction

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void Constructor_WithNullDependency_Throws(int nullIndex)
    {
        var storage = new FakeDocumentStorage();

        IDocument? realDocument = new RemoteDocument(DocumentId, "Report", storage);
        IAccessPolicy? policy = new FakeAccessPolicy();
        IAuditLog? audit = new FakeAuditLog();
        CurrentUser? user = new("Melvin", "Finance");
        TimeProvider? time = TimeProvider.System;

        switch (nullIndex)
        {
            case 0: realDocument = null; break;
            case 1: policy = null; break;
            case 2: audit = null; break;
            case 3: user = null; break;
            case 4: time = null; break;
        }

        Assert.Throws<ArgumentNullException>(
            () => new DocumentProxy(realDocument!, policy!, audit!, user!, time!));
    }
}
