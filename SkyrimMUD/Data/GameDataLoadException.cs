using System.Text;

namespace SkyrimMUD.Data;

public sealed class GameDataLoadException : Exception
{
	public GameDataLoadException(IReadOnlyList<string> errors)
		: base(BuildMessage(errors))
	{
		Errors = errors.ToArray();
	}

	public IReadOnlyList<string> Errors { get; }

	private static string BuildMessage(IReadOnlyList<string> errors)
	{
		var message = new StringBuilder("Game data could not be loaded:");
		foreach (var error in errors)
		{
			message.AppendLine();
			message.Append("- ");
			message.Append(error);
		}

		return message.ToString();
	}
}
