using System.Collections.Concurrent;
using Mono3DGameEngine.Jobs;
using Xunit;

namespace Mono3DGameEngine.GamePackage.Tests;

public class RuntimeJobSystemTests
{
    [Fact]
    public async Task ScheduleRunsJobsByPriorityAndCapturesResults()
    {
        using var jobs = new JobSystem(workerCount: 1);
        using var started = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var executionOrder = new ConcurrentQueue<string>();

        JobHandle<int> blocker = jobs.Schedule(_ =>
        {
            started.Set();
            release.Wait();
            return 0;
        });
        Assert.True(started.Wait(TimeSpan.FromSeconds(5)));

        JobHandle<string> low = jobs.Schedule(_ =>
        {
            executionOrder.Enqueue("low");
            return "low-result";
        }, JobPriority.Low);
        JobHandle<string> high = jobs.Schedule(_ =>
        {
            executionOrder.Enqueue("high");
            return "high-result";
        }, JobPriority.High);

        release.Set();
        Assert.Equal(0, await blocker.Task.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Equal("high-result", await high.Task.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Equal("low-result", await low.Task.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Equal(new[] { "high", "low" }, executionOrder.ToArray());
    }

    [Fact]
    public async Task QueuedJobCanBeCancelledBeforeItExecutes()
    {
        using var jobs = new JobSystem(workerCount: 1);
        using var started = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        int workInvocations = 0;

        JobHandle<int> blocker = jobs.Schedule(_ =>
        {
            started.Set();
            release.Wait();
            return 0;
        });
        Assert.True(started.Wait(TimeSpan.FromSeconds(5)));

        JobHandle<int> queued = jobs.Schedule(_ => Interlocked.Increment(ref workInvocations));
        queued.Cancel();
        release.Set();

        await blocker.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await queued.Task);
        Assert.Equal(0, workInvocations);
    }

    [Fact]
    public async Task MainThreadActionsRunOnlyWhenDrainedOnOwningThread()
    {
        using var jobs = new JobSystem(workerCount: 1);
        int ownerThread = Environment.CurrentManagedThreadId;
        int executedThread = 0;

        Task.Run(() => jobs.PostToMainThread(() => executedThread = Environment.CurrentManagedThreadId))
            .GetAwaiter()
            .GetResult();
        Assert.Equal(0, executedThread);
        Assert.Equal(1, jobs.DrainMainThreadQueue());
        Assert.Equal(ownerThread, executedThread);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => Task.Run(() => jobs.DrainMainThreadQueue()));
    }

    [Fact]
    public async Task ExternalCancellationTokenCancelsScheduledWork()
    {
        using var jobs = new JobSystem(workerCount: 1);
        using var started = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        using var cancellation = new CancellationTokenSource();

        JobHandle<int> job = jobs.Schedule(token =>
        {
            started.Set();
            release.Wait();
            token.ThrowIfCancellationRequested();
            return 1;
        }, cancellationToken: cancellation.Token);
        Assert.True(started.Wait(TimeSpan.FromSeconds(5)));
        cancellation.Cancel();
        release.Set();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await job.Task);
    }

    [Fact]
    public async Task DisposeCancelsActiveAndQueuedWork()
    {
        var jobs = new JobSystem(workerCount: 1);
        using var started = new ManualResetEventSlim();
        JobHandle<int> active = jobs.Schedule(token =>
        {
            started.Set();
            token.WaitHandle.WaitOne();
            token.ThrowIfCancellationRequested();
            return 1;
        });
        Assert.True(started.Wait(TimeSpan.FromSeconds(5)));
        JobHandle<int> queued = jobs.Schedule(_ => 2);

        jobs.Dispose();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await active.Task);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await queued.Task);
        Assert.Throws<ObjectDisposedException>(() => jobs.Schedule(_ => 3));
    }

    [Fact]
    public async Task WorkerExceptionsPropagateThroughJobTask()
    {
        using var jobs = new JobSystem(workerCount: 1);
        JobHandle<int> job = jobs.Schedule<int>(_ => throw new InvalidOperationException("job failed"));

        InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await job.Task.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Equal("job failed", exception.Message);
    }
}
