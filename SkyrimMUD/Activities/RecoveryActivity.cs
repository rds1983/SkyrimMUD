using SkyrimMUD.Gameplay;
using SkyrimMUD.Model;
using SkyrimMUD.Server.Commands;

namespace SkyrimMUD.Activities;

public sealed class RecoveryActivity : BaseActivity
{
	private readonly CharacterRules _rules;
	private readonly Room _startRoom;

	public RecoveryActivity(CharacterRules rules, Room startRoom)
	{
		ArgumentNullException.ThrowIfNull(rules);
		ArgumentNullException.ThrowIfNull(startRoom);
		_rules = rules;
		_startRoom = startRoom;
	}

	public override TimeSpan Period => TimeSpan.FromSeconds(1);

	public override void Run(DateTimeOffset now)
	{
		var recoveryDelay = TimeSpan.FromSeconds(_rules.Combat.PlayerRecoverySeconds);
		foreach (var player in GameContext.GetAllCreatures().OfType<Player>().ToArray())
		{
			if (player.IsAlive
				|| player.DiedAt is not { } diedAt
				|| now - diedAt < recoveryDelay)
			{
				continue;
			}

			Recover(player);
		}
	}

	private void Recover(Player player)
	{
		var oldRoom = player.CurrentRoom;
		var modifiers = PerkEffectCalculator.CalculateModifiers(player);
		var stats = CharacterStatsCalculator.Derive(_rules, player.AttributePoints, modifiers);
		player.Resources.RestoreAll(stats.MaxHealth, stats.MaxMagicka, stats.MaxStamina);
		player.RestoreHealth();
		player.NextAttackAt = null;
		player.MoveTo(_startRoom);

		if (player.Session is null)
		{
			return;
		}

		var context = new CommandContext(player.Session, "recover", string.Empty);
		if (oldRoom is not null && !ReferenceEquals(oldRoom, _startRoom))
		{
			context.TellRoom(oldRoom, player, "[gray]" + player.Name + " vanishes.[/gray]");
			context.TellRoom(_startRoom, player, "[gray]" + player.Name + " appears.[/gray]");
		}

		context.WriteLine("[gray]You awaken at " + _startRoom.Name + ".[/gray]");
		RoomRenderer.Show(context);
		player.Session.Prompt();
	}
}
