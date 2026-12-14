using System.Collections.Concurrent;

namespace VedhanthFoundation.Services;

/// <summary>
/// Small in-process limiter for public form submissions. It complements, but does not
/// replace, edge rate limiting in production deployments.
/// </summary>
public class SubmissionRateLimiter
{
    private readonly ConcurrentDictionary<string, Queue<DateTime>> _hits = new();
    private readonly int _limit;
    private readonly TimeSpan _window;

    public SubmissionRateLimiter(int limit = 5, TimeSpan? window = null)
    {
        _limit = limit;
        _window = window ?? TimeSpan.FromMinutes(15);
    }

    public bool IsAllowed(string key)
    {
        var now = DateTime.UtcNow;
        var queue = _hits.GetOrAdd(key, _ => new Queue<DateTime>());

        lock (queue)
        {
            while (queue.Count > 0 && now - queue.Peek() > _window)
            {
                queue.Dequeue();
            }

            if (queue.Count >= _limit) return false;

            queue.Enqueue(now);
            return true;
        }
    }

    public void Reset(string key) => _hits.TryRemove(key, out _);
}
