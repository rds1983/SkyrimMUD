namespace SkyrimMUD.Tests;

internal sealed class ManualTimeProvider : TimeProvider
{
	private readonly object _sync = new();
	private DateTimeOffset _utcNow = DateTimeOffset.UnixEpoch;

	public override DateTimeOffset GetUtcNow()
	{
		lock (_sync)
		{
			return _utcNow;
		}
	}

	public void Advance(TimeSpan duration)
	{
		lock (_sync)
		{
			_utcNow += duration;
		}
	}
}
