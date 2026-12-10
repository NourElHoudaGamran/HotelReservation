using System.Threading;

namespace Hotel.Admin.ViewModels;

/// <summary>Runs list loads in call order so an older response can never finish after a newer one.</summary>
public sealed class AsyncRequestQueue
{
    private readonly object _sync = new();
    private Task _tail = Task.CompletedTask;

    public Task EnqueueAsync(Func<Task> operation) => EnqueueAsync(async () =>
    {
        await operation();
        return true;
    });

    public Task<T> EnqueueAsync<T>(Func<Task<T>> operation)
    {
        Task previous;
        Task<T> next;
        lock (_sync)
        {
            previous = _tail;
            next = RunAfterAsync(previous, operation);
            _tail = ObserveAsync(next);
        }
        return next;
    }

    public Task DrainAsync()
    {
        lock (_sync) return _tail;
    }

    private static async Task<T> RunAfterAsync<T>(Task previous, Func<Task<T>> operation)
    {
        try { await previous; }
        catch { /* A failed load must not block later refreshes. */ }
        return await operation();
    }

    private static async Task ObserveAsync(Task task)
    {
        try { await task; }
        catch { /* The caller observes the error; the queue remains usable. */ }
    }
}


