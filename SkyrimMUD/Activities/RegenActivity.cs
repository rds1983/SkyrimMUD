using SkyrimMUD.Gameplay;
using SkyrimMUD.Model;

namespace SkyrimMUD.Activities;

public sealed class RegenActivity : BaseActivity
{
	private readonly CharacterRules _rules;

	public RegenActivity(CharacterRules rules)
	{
		ArgumentNullException.ThrowIfNull(rules);
		_rules = rules;
	}

	public override TimeSpan Period => TimeSpan.FromSeconds(1);

	public override void Run(DateTimeOffset now)
	{
		foreach (var player in GameContext.GetAllCreatures().OfType<Player>())
		{
			var stats = CharacterStatsCalculator.Derive(_rules, player);
			player.Resources.Regenerate(stats, Period);
		}
	}
}
