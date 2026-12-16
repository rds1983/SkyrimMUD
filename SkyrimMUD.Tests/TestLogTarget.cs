using NLog;
using NLog.Config;
using NLog.Targets;

namespace SkyrimMUD.Tests;

internal sealed class TestLogTarget : TargetWithLayout
{
	private readonly object _sync = new();
	private readonly List<string> _logs = [];
	private readonly Dictionary<string, TaskCompletionSource> _signals = new(StringComparer.Ordinal);

	public TestLogTarget()
	{
		Name = "test";
		Layout = "${message}";
	}

	public ILogger CreateLogger()
	{
		var configuration = new LoggingConfiguration();
		configuration.AddRule(LogLevel.Info, LogLevel.Fatal, this);

		var logFactory = new LogFactory();
		logFactory.Configuration = configuration;
		return logFactory.GetLogger("SkyrimMUD.Tests");
	}

	public Task WaitForAsync(string text)
	{
		lock (_sync)
		{
			if (_logs.Any(entry => entry.Contains(text, StringComparison.Ordinal)))
			{
				return Task.CompletedTask;
			}

			if (!_signals.TryGetValue(text, out var signal))
			{
				signal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
				_signals[text] = signal;
			}

			return signal.Task;
		}
	}

	public IReadOnlyList<string> Snapshot()
	{
		lock (_sync)
		{
			return _logs.ToArray();
		}
	}

	protected override void Write(LogEventInfo logEvent)
	{
		var message = RenderLogEvent(Layout, logEvent);
		lock (_sync)
		{
			_logs.Add(message);
			foreach (var (text, signal) in _signals)
			{
				if (message.Contains(text, StringComparison.Ordinal))
				{
					signal.TrySetResult();
				}
			}
		}
	}
}
