namespace SkyrimMUD.Server;

internal readonly record struct ClientInput(string Text, bool TooLong);

internal interface IClientConnection : IAsyncDisposable
{
	bool SupportsColor { get; set; }

	bool IsConnected { get; }

	ClientInput? TryTakeInput();

	void Send(string text);

	void SendLine(string text);

	Task FlushAsync();
}
