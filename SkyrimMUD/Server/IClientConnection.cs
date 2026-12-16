namespace SkyrimMUD.Server;

internal interface IClientConnection : IAsyncDisposable
{
	bool SupportsColor { get; set; }

	bool IsConnected { get; }

	string? TryTakeLine();

	void Send(string text);

	void SendLine(string text);

	Task FlushAsync();
}
