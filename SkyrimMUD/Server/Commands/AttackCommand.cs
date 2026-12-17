using SkyrimMUD.Gameplay;
using SkyrimMUD.Model;

namespace SkyrimMUD.Server.Commands;

internal sealed class AttackCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = ["attack", "kill"];

	public override string Usage => "attack <target> (kill)";

	public override string Description => "attack a creature in the room";

	protected override void ExecuteCore(CommandContext context)
	{
		var attacker = context.Actor;
		if (!attacker.IsAlive)
		{
			if (attacker is Player)
			{
				context.WriteLine("[red]You are dead.[/red]");
			}

			return;
		}

		if (string.IsNullOrWhiteSpace(context.Argument))
		{
			if (attacker is Player)
			{
				context.WriteLine("[red]Attack what?[/red]");
			}

			return;
		}

		var target = context.FindCreature(context.Argument);
		if (target is null || ReferenceEquals(target, attacker))
		{
			if (attacker is Player)
			{
				context.WriteLine("[red]You do not see that here.[/red]");
			}

			return;
		}

		if (!target.IsAlive)
		{
			if (attacker is Player)
			{
				context.WriteLine("[red]" + target.Name + " is dead already.[/red]");
			}

			return;
		}

		if (attacker is Player && target is Player)
		{
			context.WriteLine("[red]You cannot attack other players.[/red]");
			return;
		}

		var result = GameContext.Combat.TryAttack(attacker, target, context.Now);
		if (result is null)
		{
			if (attacker is Player)
			{
				context.WriteLine("[red]You are not ready to attack.[/red]");
			}

			return;
		}

		RenderResult(context, result);
	}

	private static void RenderResult(CommandContext context, CombatAttackResult result)
	{
		var attacker = result.Attacker;
		var defender = result.Defender;
		var attackerName = DisplayName(attacker);
		var defenderName = DisplayName(defender);

		if (!result.Hit)
		{
			if (attacker is Player)
			{
				context.WriteLine("[gray]You miss " + defenderName + ".[/gray]");
			}
			else
			{
				context.WriteLine("[gray]" + attackerName + " misses " + defenderName + ".[/gray]");
			}

			context.TellRoom(
				context.CurrentRoom,
				attacker,
				recipient => ReferenceEquals(recipient, defender)
					? attackerName + " misses you."
					: attackerName + " misses " + defenderName + ".");
			return;
		}

		var attackVerb = result.Critical ? " critically hits " : " hits ";
		if (attacker is Player)
		{
			context.WriteLine(
				"[gray]You " + (result.Critical ? "critically hit " : "hit ") + defenderName
				+ " for " + result.Damage + " damage.[/gray]");
		}
		else
		{
			context.WriteLine(
				"[gray]" + attackerName + attackVerb + defenderName
				+ " for " + result.Damage + " damage.[/gray]");
		}

		context.TellRoom(
			context.CurrentRoom,
			attacker,
			recipient => ReferenceEquals(recipient, defender)
				? attackerName + (result.Critical ? " critically hits you for " : " hits you for ") + result.Damage + " damage."
				: attackerName + attackVerb + defenderName + " for " + result.Damage + " damage.");

		if (result.LowStamina && attacker is Player)
		{
			context.WriteLine("[gray]You are exhausted; your attack is weakened.[/gray]");
		}

		if (result.DefenderDied)
		{
			if (attacker is Player)
			{
				context.WriteLine("[green]You have slain " + defenderName + "![/green]");
			}

			context.TellRoom(
				context.CurrentRoom,
				attacker,
				recipient => ReferenceEquals(recipient, defender)
					? "You are dead! " + attackerName + " has slain you."
					: defenderName + " is dead, slain by " + attackerName + ".");
		}

		if (result.ExperienceAwarded > 0 && attacker is Player)
		{
			context.WriteLine("[yellow]You gain " + result.ExperienceAwarded + " experience.[/yellow]");
		}
	}

	private static string DisplayName(Creature creature)
	{
		return creature is MobileInstance ? "The " + creature.Name : creature.Name;
	}
}
