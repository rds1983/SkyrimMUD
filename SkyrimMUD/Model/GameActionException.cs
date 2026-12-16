namespace SkyrimMUD.Model;

public sealed class GameActionException : Exception
{
	public GameActionException(string message)
		: base(message)
	{
	}
}
