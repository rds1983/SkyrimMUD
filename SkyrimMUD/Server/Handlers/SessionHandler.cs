namespace SkyrimMUD.Server.Handlers;

internal abstract class SessionHandler
{
	protected SessionHandler(ClientSession session)
	{
		Session = session;
	}

	protected ClientSession Session { get; }

	public abstract void OnEnter();

	public abstract void Process(string input);

	protected void Send(string text)
	{
		Session.Send(text);
	}

	protected void SendLine(string text = "")
	{
		Session.SendLine(text);
	}
}
