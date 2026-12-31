namespace Tesla.Telemetry.Server;

internal sealed class ConnectionRateLimiter
{
    private readonly int _limit;
    private readonly TimeSpan _window;
    private readonly TimeProvider _timeProvider;
    private readonly Queue<DateTimeOffset> _timestamps = new();

    public ConnectionRateLimiter(int limit, TimeSpan window, TimeProvider timeProvider)
    {
        _limit = limit;
        _window = window;
        _timeProvider = timeProvider;
    }

    public bool TryAcquire()
    {
        DateTimeOffset now = _timeProvider.GetUtcNow();
        while (_timestamps.Count > 0 && now - _timestamps.Peek() > _window)
        {
            _timestamps.Dequeue();
        }

        if (_timestamps.Count >= _limit)
        {
            return false;
        }

        _timestamps.Enqueue(now);
        return true;
    }
}
