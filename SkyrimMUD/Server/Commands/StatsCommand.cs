using SkyrimMUD.Gameplay;
using SkyrimMUD.Model;

namespace SkyrimMUD.Server.Commands;

internal sealed class StatsCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = ["stats", "score"];

	public override string Usage => "stats (score)";

	public override string Description => "view your character's level, derived stats, and available points";

	protected override void ExecuteCore(CommandContext context)
	{
		var player = ProgressionCommandSupport.RequirePlayer(context);
		if (player is null)
		{
			return;
		}

		var data = GameContext.GameData;
		var progression = new ProgressionEngine(data.ProgressionRules);
		var modifiers = PerkEffectCalculator.CalculateModifiers(player);
		var stats = CharacterStatsCalculator.Derive(data.CharacterRules, player.AttributePoints, modifiers);
		var levelProgressRequired = progression.GetLevelProgressRequired(player.CharacterLevel);

		context.WriteLine("[boldcyan]" + player.Name + " - Level " + player.CharacterLevel + "[/boldcyan]");
		context.WriteLine(
			"XP: " + player.Experience
			+ "  Level progress: " + player.LevelProgress + "/" + levelProgressRequired
			+ "  Attribute points: " + player.AvailableAttributePoints
			+ "  Perk points: " + player.AvailablePerkPoints);
		context.WriteLine(
			"Health: " + player.Resources.Health + "/" + stats.MaxHealth
			+ "  Magicka: " + player.Resources.Magicka + "/" + stats.MaxMagicka
			+ "  Stamina: " + player.Resources.Stamina + "/" + stats.MaxStamina);
		context.WriteLine(
			"Regen/min: Health " + ProgressionCommandSupport.FormatNumber(stats.HealthRegenerationPercentPerMinute)
			+ "%, Magicka " + ProgressionCommandSupport.FormatNumber(stats.MagickaRegenerationPercentPerMinute)
			+ "%, Stamina " + ProgressionCommandSupport.FormatNumber(stats.StaminaRegenerationPercentPerMinute) + "%");
		context.WriteLine(
			"Attack: " + stats.AttackPower
			+ "  Crit: " + ProgressionCommandSupport.FormatNumber(stats.CriticalChancePercent) + "%"
			+ "  Armor: " + stats.Armor
			+ "  Defense: " + stats.Defense);
		context.WriteLine(
			"Resistances: Magic " + ProgressionCommandSupport.FormatNumber(stats.MagicResistancePercent)
			+ "%, Fire " + ProgressionCommandSupport.FormatNumber(stats.FireResistancePercent)
			+ "%, Frost " + ProgressionCommandSupport.FormatNumber(stats.FrostResistancePercent)
			+ "%, Shock " + ProgressionCommandSupport.FormatNumber(stats.ShockResistancePercent)
			+ "%, Poison " + ProgressionCommandSupport.FormatNumber(stats.PoisonResistancePercent) + "%");
		context.WriteLine(
			"Allocated points: Health " + player.AttributePoints.Health
			+ ", Magicka " + player.AttributePoints.Magicka
			+ ", Stamina " + player.AttributePoints.Stamina);
	}
}