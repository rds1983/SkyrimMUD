using SkyrimMUD.Server;

namespace SkyrimMUD.Tests;

internal sealed class TestClientConnection : IClientConnection
{
	public bool SupportsColor { get; set; } = true;

	public bool IsConnected => true;

	public List<string> Lines { get; } = [];

	public ClientInput? TryTakeInput() => null;

	public void Send(string text)
	{
		if (!string.IsNullOrEmpty(text))
		{
			Lines.Add(text);
		}
	}

	public void SendLine(string text)
	{
		Lines.Add(text);
	}

	public Task FlushAsync() => Task.CompletedTask;

	public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
