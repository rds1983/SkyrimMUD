namespace SkyrimMUD.Activities;

public sealed class ActivityScheduler : IDisposable
{
	private readonly TimeProvider _timeProvider;
	private readonly Action<Exception>? _onError;
	private readonly List<ScheduledEntry> _entries = [];
	private long _nextSequence;
	private bool _stopped;

	public ActivityScheduler(TimeProvider? timeProvider = null, Action<Exception>? onError = null)
	{
		_timeProvider = timeProvider ?? TimeProvider.System;
		_onError = onError;
	}

	public DateTimeOffset Now => _timeProvider.GetUtcNow();

	public void AddActivity(BaseActivity activity)
	{
		ArgumentNullException.ThrowIfNull(activity);
		ThrowIfStopped();
		if (activity.Period <= TimeSpan.Zero)
		{
			throw new ArgumentOutOfRangeException(nameof(activity), "Activity period must be positive.");
		}

		var dueAt = _timeProvider.GetUtcNow() + activity.Period;
		_entries.Add(new ActivityEntry(activity, dueAt, _nextSequence++));
	}

	public IDisposable Schedule(TimeSpan delay, Action callback)
	{
		ArgumentNullException.ThrowIfNull(callback);
		if (delay < TimeSpan.Zero)
		{
			throw new ArgumentOutOfRangeException(nameof(delay));
		}

		return ScheduleAt(_timeProvider.GetUtcNow() + delay, callback);
	}

	public IDisposable ScheduleAt(DateTimeOffset dueAt, Action callback)
	{
		ArgumentNullException.ThrowIfNull(callback);
		ThrowIfStopped();
		var entry = new CallbackEntry(callback, dueAt, _nextSequence++);
		_entries.Add(entry);
		return new ScheduleHandle(this, entry);
	}

	public void Tick()
	{
		if (_stopped)
		{
			return;
		}

		var now = _timeProvider.GetUtcNow();
		while (!_stopped)
		{
			ScheduledEntry? next = null;
			foreach (var entry in _entries)
			{
				if (entry.Cancelled || entry.DueAt > now)
				{
					continue;
				}

				if (next is null
					|| entry.DueAt < next.DueAt
					|| (entry.DueAt == next.DueAt && entry.Sequence < next.Sequence))
				{
					next = entry;
				}
			}

			if (next is null)
			{
				break;
			}

			var runAt = next.DueAt;
			if (next is ActivityEntry activityEntry)
			{
				activityEntry.DueAt = runAt + activityEntry.Activity.Period;
				activityEntry.Activity.LastRun = runAt;
			}
			else
			{
				_entries.Remove(next);
				next.Cancelled = true;
			}

			try
			{
				next.Execute(runAt);
			}
			catch (Exception exception)
			{
				_onError?.Invoke(exception);
			}
		}
	}

	public void Stop()
	{
		if (_stopped)
		{
			return;
		}

		_stopped = true;
		foreach (var entry in _entries)
		{
			entry.Cancelled = true;
		}

		_entries.Clear();
	}

	public void Dispose()
	{
		Stop();
	}

	private void Cancel(ScheduledEntry entry)
	{
		if (entry.Cancelled)
		{
			return;
		}

		entry.Cancelled = true;
		_entries.Remove(entry);
	}

	private void ThrowIfStopped()
	{
		if (_stopped)
		{
			throw new InvalidOperationException("Activity scheduler has stopped.");
		}
	}

	private abstract class ScheduledEntry
	{
		protected ScheduledEntry(DateTimeOffset dueAt, long sequence)
		{
			DueAt = dueAt;
			Sequence = sequence;
		}

		public DateTimeOffset DueAt { get; set; }

		public long Sequence { get; }

		public bool Cancelled { get; set; }

		public abstract void Execute(DateTimeOffset runAt);
	}

	private sealed class CallbackEntry : ScheduledEntry
	{
		private readonly Action _callback;

		public CallbackEntry(Action callback, DateTimeOffset dueAt, long sequence)
			: base(dueAt, sequence)
		{
			_callback = callback;
		}

		public override void Execute(DateTimeOffset runAt)
		{
			_callback();
		}
	}

	private sealed class ActivityEntry : ScheduledEntry
	{
		public ActivityEntry(BaseActivity activity, DateTimeOffset dueAt, long sequence)
			: base(dueAt, sequence)
		{
			Activity = activity;
		}

		public BaseActivity Activity { get; }

		public override void Execute(DateTimeOffset runAt)
		{
			Activity.Run(runAt);
		}
	}

	private sealed class ScheduleHandle : IDisposable
	{
		private ActivityScheduler? _scheduler;
		private ScheduledEntry? _entry;

		public ScheduleHandle(ActivityScheduler scheduler, ScheduledEntry entry)
		{
			_scheduler = scheduler;
			_entry = entry;
		}

		public void Dispose()
		{
			var scheduler = _scheduler;
			var entry = _entry;
			_scheduler = null;
			_entry = null;
			if (scheduler is not null && entry is not null)
			{
				scheduler.Cancel(entry);
			}
		}
	}
}
