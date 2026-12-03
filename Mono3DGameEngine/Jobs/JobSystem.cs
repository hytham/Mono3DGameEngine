using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Mono3DGameEngine.Jobs;

public enum JobPriority
{
    Low = 0,
    Normal = 1,
    High = 2
}

public sealed class JobHandle<T>
{
    private readonly CancellationTokenSource _cancellation;
    private readonly TaskCompletionSource<T> _completion;

    internal JobHandle(CancellationTokenSource cancellation, TaskCompletionSource<T> completion)
    {
        _cancellation = cancellation;
        _completion = completion;
    }

    public Task<T> Task => _completion.Task;
    public bool IsCompleted => _completion.Task.IsCompleted;
    public bool IsCancellationRequested => _cancellation.IsCancellationRequested;

    public void Cancel()
    {
        if (_completion.Task.IsCompleted)
            return;

        try
        {
            _cancellation.Cancel();
        }
        catch (ObjectDisposedException)
        {
        }
    }
}

/// <summary>
/// Runs background work on a fixed worker pool and queues actions for the game thread.
/// </summary>
public sealed class JobSystem : IDisposable
{
    private readonly object _gate = new();
    private readonly SortedDictionary<JobPriority, Queue<IWorkItem>> _workQueues = new(
        Comparer<JobPriority>.Create((left, right) => right.CompareTo(left)));
    private readonly List<Thread> _workers = new();
    private readonly HashSet<CancellationTokenSource> _activeCancellations = new();
    private readonly Queue<Action> _mainThreadActions = new();
    private readonly int _mainThreadId;
    private bool _disposed;

    public JobSystem(int workerCount = 0)
    {
        if (workerCount < 0)
            throw new ArgumentOutOfRangeException(nameof(workerCount), "Worker count cannot be negative.");

        _mainThreadId = Environment.CurrentManagedThreadId;
        int resolvedWorkerCount = workerCount == 0
            ? Math.Min(8, Math.Max(1, Environment.ProcessorCount - 1))
            : workerCount;

        for (int index = 0; index < resolvedWorkerCount; index++)
        {
            var worker = new Thread(WorkerLoop)
            {
                IsBackground = true,
                Name = $"Mono3D Job Worker {index + 1}"
            };
            _workers.Add(worker);
            worker.Start();
        }
    }

    public JobHandle<T> Schedule<T>(
        Func<CancellationToken, T> action,
        JobPriority priority = JobPriority.Normal,
        CancellationToken cancellationToken = default)
    {
        if (action == null)
            throw new ArgumentNullException(nameof(action));
        if (!Enum.IsDefined(typeof(JobPriority), priority))
            throw new ArgumentOutOfRangeException(nameof(priority));

        var linkedCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var workItem = new WorkItem<T>(action, linkedCancellation, completion);
        try
        {
            lock (_gate)
            {
                ThrowIfDisposed();
                if (!_workQueues.TryGetValue(priority, out Queue<IWorkItem> queue))
                {
                    queue = new Queue<IWorkItem>();
                    _workQueues.Add(priority, queue);
                }

                queue.Enqueue(workItem);
                Monitor.Pulse(_gate);
            }
        }
        catch
        {
            linkedCancellation.Dispose();
            throw;
        }

        return new JobHandle<T>(linkedCancellation, completion);
    }

    public void PostToMainThread(Action action)
    {
        if (action == null)
            throw new ArgumentNullException(nameof(action));

        lock (_gate)
        {
            ThrowIfDisposed();
            _mainThreadActions.Enqueue(action);
        }
    }

    /// <summary>
    /// Executes up to maxActions queued actions on the thread that created this system.
    /// An action exception is propagated; any not-yet-run actions remain queued.
    /// </summary>
    public int DrainMainThreadQueue(int maxActions = int.MaxValue)
    {
        if (maxActions < 0)
            throw new ArgumentOutOfRangeException(nameof(maxActions));
        if (Environment.CurrentManagedThreadId != _mainThreadId)
            throw new InvalidOperationException("The main-thread queue must be drained by the thread that created the job system.");

        int executed = 0;
        while (executed < maxActions)
        {
            Action action;
            lock (_gate)
            {
                if (_mainThreadActions.Count == 0)
                    break;
                action = _mainThreadActions.Dequeue();
            }

            action();
            executed++;
        }

        return executed;
    }

    public void Dispose()
    {
        IWorkItem[] queuedItems;
        CancellationTokenSource[] activeCancellations;
        lock (_gate)
        {
            if (_disposed)
                return;

            _disposed = true;
            queuedItems = _workQueues.Values.SelectMany(queue => queue).ToArray();
            foreach (Queue<IWorkItem> queue in _workQueues.Values)
                queue.Clear();
            activeCancellations = _activeCancellations.ToArray();
            _mainThreadActions.Clear();
            Monitor.PulseAll(_gate);
        }

        var cancellationFailures = new List<Exception>();
        foreach (IWorkItem item in queuedItems)
        {
            try
            {
                item.CancelQueued();
            }
            catch (Exception exception)
            {
                cancellationFailures.Add(exception);
            }
        }
        foreach (CancellationTokenSource cancellation in activeCancellations)
        {
            try
            {
                cancellation.Cancel();
            }
            catch (ObjectDisposedException)
            {
            }
            catch (Exception exception)
            {
                cancellationFailures.Add(exception);
            }
        }

        foreach (Thread worker in _workers)
        {
            if (worker != Thread.CurrentThread)
                worker.Join();
        }

        if (cancellationFailures.Count > 0)
            throw new AggregateException("One or more job cancellation callbacks failed during shutdown.", cancellationFailures);
    }

    private void WorkerLoop()
    {
        while (true)
        {
            IWorkItem workItem = null;
            lock (_gate)
            {
                while (!_disposed && !TryDequeue(out workItem))
                    Monitor.Wait(_gate);

                if (_disposed)
                    return;

                _activeCancellations.Add(workItem.Cancellation);
            }

            try
            {
                workItem.Execute();
            }
            finally
            {
                lock (_gate)
                    _activeCancellations.Remove(workItem.Cancellation);
            }
        }
    }

    private bool TryDequeue(out IWorkItem workItem)
    {
        foreach (Queue<IWorkItem> queue in _workQueues.Values)
        {
            if (queue.Count == 0)
                continue;

            workItem = queue.Dequeue();
            return true;
        }

        workItem = null;
        return false;
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(JobSystem));
    }

    private interface IWorkItem
    {
        CancellationTokenSource Cancellation { get; }
        void Execute();
        void CancelQueued();
    }

    private sealed class WorkItem<T> : IWorkItem
    {
        private readonly Func<CancellationToken, T> _action;
        private readonly TaskCompletionSource<T> _completion;

        public WorkItem(
            Func<CancellationToken, T> action,
            CancellationTokenSource cancellation,
            TaskCompletionSource<T> completion)
        {
            _action = action;
            Cancellation = cancellation;
            _completion = completion;
        }

        public CancellationTokenSource Cancellation { get; }

        public void Execute()
        {
            if (_completion.Task.IsCompleted)
            {
                Cancellation.Dispose();
                return;
            }

            try
            {
                Cancellation.Token.ThrowIfCancellationRequested();
                T result = _action(Cancellation.Token);
                Cancellation.Token.ThrowIfCancellationRequested();
                _completion.TrySetResult(result);
            }
            catch (OperationCanceledException) when (Cancellation.IsCancellationRequested)
            {
                _completion.TrySetCanceled(Cancellation.Token);
            }
            catch (Exception exception)
            {
                _completion.TrySetException(exception);
            }
            finally
            {
                Cancellation.Dispose();
            }
        }

        public void CancelQueued()
        {
            try
            {
                Cancellation.Cancel();
            }
            catch (ObjectDisposedException)
            {
            }
            finally
            {
                _completion.TrySetCanceled();
                Cancellation.Dispose();
            }
        }
    }
}
