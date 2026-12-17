using SkyrimMUD.Activities;
using SkyrimMUD.Data;
using SkyrimMUD.Model;

namespace SkyrimMUD.Tests;

public class ActivitySchedulerTests : IDisposable
{
	public ActivitySchedulerTests()
	{
		GameContext.Reset();
	}

	public void Dispose()
	{
		GameContext.Reset();
	}
	[Fact]
	public void Scheduled_cooldown_runs_once_when_due()
	{
		var clock = new ManualTimeProvider();
		using var scheduler = new ActivityScheduler(clock);
		var calls = 0;

		scheduler.Schedule(TimeSpan.FromSeconds(5), () => calls++);

		scheduler.Tick();
		Assert.Equal(0, calls);

		clock.Advance(TimeSpan.FromSeconds(4));
		scheduler.Tick();
		Assert.Equal(0, calls);

		clock.Advance(TimeSpan.FromSeconds(1));
		scheduler.Tick();
		Assert.Equal(1, calls);

		clock.Advance(TimeSpan.FromSeconds(30));
		scheduler.Tick();
		Assert.Equal(1, calls);
	}

	[Fact]
	public void Scheduled_callbacks_run_in_due_time_then_registration_order()
	{
		var clock = new ManualTimeProvider();
		using var scheduler = new ActivityScheduler(clock);
		var calls = new List<string>();

		scheduler.Schedule(TimeSpan.FromSeconds(10), () => calls.Add("ten"));
		scheduler.Schedule(TimeSpan.FromSeconds(5), () => calls.Add("five-a"));
		scheduler.Schedule(TimeSpan.FromSeconds(5), () => calls.Add("five-b"));
		scheduler.Schedule(TimeSpan.Zero, () => calls.Add("zero"));

		clock.Advance(TimeSpan.FromSeconds(10));
		scheduler.Tick();

		Assert.Equal(["zero", "five-a", "five-b", "ten"], calls);
	}

	[Fact]
	public void Scheduled_callback_can_be_cancelled_before_due()
	{
		var clock = new ManualTimeProvider();
		using var scheduler = new ActivityScheduler(clock);
		var ran = false;

		var handle = scheduler.Schedule(TimeSpan.FromSeconds(2), () => ran = true);
		handle.Dispose();
		handle.Dispose();

		clock.Advance(TimeSpan.FromSeconds(2));
		scheduler.Tick();

		Assert.False(ran);
	}

	[Fact]
	public void Timed_effects_are_removed_when_scheduled_expiry_is_due()
	{
		var clock = new ManualTimeProvider();
		using var scheduler = new ActivityScheduler(clock);
		var effects = new List<string> { "blessing", "poison" };

		scheduler.Schedule(TimeSpan.FromSeconds(5), () => effects.Remove("poison"));
		scheduler.Schedule(TimeSpan.FromSeconds(10), () => effects.Remove("blessing"));

		clock.Advance(TimeSpan.FromSeconds(5));
		scheduler.Tick();
		Assert.Equal(["blessing"], effects);

		clock.Advance(TimeSpan.FromSeconds(5));
		scheduler.Tick();
		Assert.Empty(effects);
	}

	[Fact]
	public void Recurring_activities_run_in_registration_order_and_catch_up()
	{
		var clock = new ManualTimeProvider();
		using var scheduler = new ActivityScheduler(clock);
		var calls = new List<string>();
		var spawning = new RecordingActivity(TimeSpan.FromSeconds(2), now => calls.Add("spawn-" + now.ToUnixTimeSeconds()));
		var ai = new RecordingActivity(TimeSpan.FromSeconds(2), now => calls.Add("ai-" + now.ToUnixTimeSeconds()));

		scheduler.AddActivity(spawning);
		scheduler.AddActivity(ai);
		scheduler.Tick();
		Assert.Empty(calls);

		clock.Advance(TimeSpan.FromSeconds(2));
		scheduler.Tick();
		Assert.Equal(["spawn-2", "ai-2"], calls);

		calls.Clear();
		clock.Advance(TimeSpan.FromSeconds(4));
		scheduler.Tick();
		Assert.Equal(["spawn-4", "ai-4", "spawn-6", "ai-6"], calls);
	}

	[Fact]
	public void Activity_failure_is_reported_and_other_work_continues()
	{
		var clock = new ManualTimeProvider();
		var errors = new List<Exception>();
		using var scheduler = new ActivityScheduler(clock, errors.Add);
		var laterWorkRan = false;

		scheduler.Schedule(TimeSpan.FromSeconds(1), () => throw new InvalidOperationException("failure"));
		scheduler.Schedule(TimeSpan.FromSeconds(1), () => laterWorkRan = true);

		clock.Advance(TimeSpan.FromSeconds(1));
		scheduler.Tick();

		var error = Assert.Single(errors);
		Assert.IsType<InvalidOperationException>(error);
		Assert.True(laterWorkRan);
	}

	[Fact]
	public void Stop_clears_pending_work_and_blocks_new_work()
	{
		var clock = new ManualTimeProvider();
		using var scheduler = new ActivityScheduler(clock);
		var calls = 0;
		var activity = new RecordingActivity(TimeSpan.FromSeconds(1), _ => calls++);

		scheduler.Schedule(TimeSpan.FromSeconds(1), () => calls++);
		scheduler.AddActivity(activity);
		scheduler.Stop();

		clock.Advance(TimeSpan.FromSeconds(5));
		scheduler.Tick();

		Assert.Equal(0, calls);
		Assert.Throws<InvalidOperationException>(
			() => scheduler.Schedule(TimeSpan.Zero, () => calls++));
		Assert.Throws<InvalidOperationException>(() => scheduler.AddActivity(activity));
	}

	[Fact]
	public void Invalid_schedules_are_rejected()
	{
		using var scheduler = new ActivityScheduler(new ManualTimeProvider());

		Assert.Throws<ArgumentOutOfRangeException>(
			() => scheduler.Schedule(TimeSpan.FromSeconds(-1), () => { }));
		Assert.Throws<ArgumentOutOfRangeException>(
			() => scheduler.AddActivity(new RecordingActivity(TimeSpan.Zero, _ => { })));
	}

	[Fact]
	public void RegenActivity_accumulates_fractional_points_and_caps_at_maximum()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		var data = GameDataLoader.Load(dataDirectory.Root);
		var store = new AccountStore(data);
		var account = store.RegisterAccount("hero", "secret1");
		var player = store.CreatePlayer(account, "Adventurer");

		Assert.Equal(120, player.Resources.Health);
		Assert.Equal(80, player.Resources.Magicka);
		Assert.Equal(90, player.Resources.Stamina);

		player.Resources.Health = 60;
		player.Resources.Magicka = 70;
		player.Resources.Stamina = 80;
		GameContext.GameData = data;
		GameContext.RegisterCreature(player);

		var clock = new ManualTimeProvider();
		using var scheduler = new ActivityScheduler(clock);
		scheduler.AddActivity(new RegenActivity(data.CharacterRules));

		scheduler.Tick();
		Assert.Equal(60, player.Resources.Health);
		Assert.Equal(70, player.Resources.Magicka);
		Assert.Equal(80, player.Resources.Stamina);

		clock.Advance(TimeSpan.FromSeconds(30));
		scheduler.Tick();
		Assert.Equal(60, player.Resources.Health);
		Assert.Equal(71, player.Resources.Magicka);
		Assert.Equal(82, player.Resources.Stamina);
		Assert.Equal(0.6, player.Resources.HealthFraction, 6);

		clock.Advance(TimeSpan.FromSeconds(30));
		scheduler.Tick();
		Assert.Equal(61, player.Resources.Health);
		Assert.Equal(72, player.Resources.Magicka);
		Assert.Equal(85, player.Resources.Stamina);

		player.Resources.Magicka = 79;
		player.Resources.Stamina = 89;
		clock.Advance(TimeSpan.FromSeconds(30));
		scheduler.Tick();

		Assert.Equal(80, player.Resources.Magicka);
		Assert.Equal(90, player.Resources.Stamina);
		Assert.Equal(0d, player.Resources.MagickaFraction);
		Assert.Equal(0d, player.Resources.StaminaFraction);
	}

	[Fact]
	public void RegenActivity_applies_perk_regeneration_bonus()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		var data = GameDataLoader.Load(dataDirectory.Root);
		var store = new AccountStore(data);
		var account = store.RegisterAccount("hero", "secret1");
		var player = store.CreatePlayer(account, "Adventurer");
		player.Perks["destruction-mastery"] = new PlayerPerk(data.Perks["destruction-mastery"], 1);
		player.Resources.Magicka = 50;
		GameContext.GameData = data;
		GameContext.RegisterCreature(player);

		var clock = new ManualTimeProvider();
		using var scheduler = new ActivityScheduler(clock);
		scheduler.AddActivity(new RegenActivity(data.CharacterRules));

		clock.Advance(TimeSpan.FromSeconds(30));
		scheduler.Tick();

		Assert.Equal(90, CharacterStatsCalculatorDerivedMaxMagicka(player, data));
		Assert.Equal(51, player.Resources.Magicka);
		Assert.Equal(0.8, player.Resources.MagickaFraction, 6);
	}

	private static int CharacterStatsCalculatorDerivedMaxMagicka(Player player, GameData data)
	{
		var modifiers = SkyrimMUD.Gameplay.PerkEffectCalculator.CalculateModifiers(player);
		var stats = SkyrimMUD.Gameplay.CharacterStatsCalculator.Derive(
			data.CharacterRules,
			player.AttributePoints,
			modifiers);
		return stats.MaxMagicka;
	}

	private sealed class RecordingActivity : BaseActivity
	{
		private readonly Action<DateTimeOffset> _onRun;

		public RecordingActivity(TimeSpan period, Action<DateTimeOffset> onRun)
		{
			Period = period;
			_onRun = onRun;
		}

		public override TimeSpan Period { get; }

		public override void Run(DateTimeOffset now)
		{
			_onRun(now);
		}
	}
}
