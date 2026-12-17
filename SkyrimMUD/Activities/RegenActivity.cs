using SkyrimMUD.Gameplay;
using SkyrimMUD.Model;

namespace SkyrimMUD.Activities;

public sealed class RegenActivity : BaseActivity
{
	private readonly Func<IEnumerable<Player>> _playersProvider;
	private readonly CharacterRules _rules;

	public RegenActivity(Func<IEnumerable<Player>> playersProvider, CharacterRules rules)
	{
		ArgumentNullException.ThrowIfNull(playersProvider);
		ArgumentNullException.ThrowIfNull(rules);
		_playersProvider = playersProvider;
		_rules = rules;
	}

	public override TimeSpan Period => TimeSpan.FromSeconds(1);

	public override void Run(DateTimeOffset now)
	{
		foreach (var player in _playersProvider())
		{
			var modifiers = PerkEffectCalculator.CalculateModifiers(player);
			var stats = CharacterStatsCalculator.Derive(_rules, player.AttributePoints, modifiers);
			player.Resources.Regenerate(stats, Period);
		}
	}
}
