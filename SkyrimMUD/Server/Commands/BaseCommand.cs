namespace SkyrimMUD.Server.Commands;

internal abstract class BaseCommand
{
	public abstract IReadOnlyCollection<string> Names { get; }

	public abstract string Description { get; }

	public abstract string Usage { get; }

	public virtual bool AllowsPrefixMatch => true;

	public virtual bool IsTerminating => false;

	public virtual bool Matches(string command)
	{
		if (string.IsNullOrEmpty(command))
		{
			return false;
		}

		return AllowsPrefixMatch
			? Names.Any(name => name.StartsWith(command, StringComparison.OrdinalIgnoreCase))
			: Names.Any(name => string.Equals(name, command, StringComparison.OrdinalIgnoreCase));
	}

	public void Execute(CommandContext context)
	{
		ArgumentNullException.ThrowIfNull(context);
		ExecuteCore(context);
		context.Session?.Prompt();
	}

	protected abstract void ExecuteCore(CommandContext context);
}
