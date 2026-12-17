using SkyrimMUD.Model;

namespace SkyrimMUD.Server.Commands;

internal sealed class AttackCommand : BaseCommand
{
	private readonly Random _random;

	public AttackCommand(Random? random = null)
	{
		_random = random ?? Random.Shared;
	}

	public override IReadOnlyCollection<string> Names { get; } = ["attack"];

	public override string Usage => "attack <target>";

	public override string Description => "attack a creature in the room";

	protected override void ExecuteCore(CommandContext context)
	{
		var attacker = context.Actor;
		if (string.IsNullOrWhiteSpace(context.Argument))
		{
			context.WriteLine("[red]Attack what?[/red]");
			return;
		}

		var target = context.FindCreature(context.Argument);
		if (target is null || ReferenceEquals(target, attacker))
		{
			context.WriteLine("[red]You do not see that here.[/red]");
			return;
		}

		if (!attacker.IsAlive || !target.IsAlive)
		{
			return;
		}

		if (attacker is not MobileInstance mobile)
		{
			context.WriteLine("[red]You are not ready to fight.[/red]");
			return;
		}

		var definition = mobile.Definition;
		var damage = definition.MinDamage == definition.MaxDamage
			? definition.MinDamage
			: _random.Next(definition.MinDamage, definition.MaxDamage + 1);
		target.TakeDamage(damage);
		context.TellRoom(
			context.CurrentRoom,
			attacker,
			recipient => ReferenceEquals(recipient, target)
				? "The " + attacker.Name + " hits you for " + damage + " damage."
				: "The " + attacker.Name + " hits " + target.Name + " for " + damage + " damage.");
	}
}
