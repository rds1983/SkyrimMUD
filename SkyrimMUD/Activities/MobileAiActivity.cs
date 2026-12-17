using SkyrimMUD.Gameplay;

namespace SkyrimMUD.Activities;

public sealed class MobileAiActivity : BaseActivity
{
	private readonly MobileManager _mobiles;

	public MobileAiActivity(MobileManager mobiles)
	{
		ArgumentNullException.ThrowIfNull(mobiles);
		_mobiles = mobiles;
	}

	public override TimeSpan Period => TimeSpan.FromSeconds(1);

	public override void Run(DateTimeOffset now)
	{
		_mobiles.Update(now);
	}
}
