namespace SkyrimMUD.Activities;

public abstract class BaseActivity
{
	public abstract TimeSpan Period { get; }

	public DateTimeOffset? LastRun { get; internal set; }

	public abstract void Run(DateTimeOffset now);
}
