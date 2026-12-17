using SkyrimMUD.Gameplay;
using SkyrimMUD.Model;

namespace SkyrimMUD.Activities;

public sealed class RegenActivity : BaseActivity
{
	private readonly Func<IEnumerable<Creature>> _creaturesProvider;
	private readonly CharacterRules _rules;

	public RegenActivity(Func<IEnumerable<Creature>> creaturesProvider, CharacterRules rules)
	{
		ArgumentNullException.ThrowIfNull(creaturesProvider);
		ArgumentNullException.ThrowIfNull(rules);
		_creaturesProvider = creaturesProvider;
		_rules = rules;
	}

	public override TimeSpan Period => TimeSpan.FromSeconds(1);

	public override void Run(DateTimeOffset now)
	{
		foreach (var player in _creaturesProvider().OfType<Player>())
		{
			var modifiers = PerkEffectCalculator.CalculateModifiers(player);
			var stats = CharacterStatsCalculator.Derive(_rules, player.AttributePoints, modifiers);
			player.Resources.Regenerate(stats, Period);
		}
	}
}
