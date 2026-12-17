using SkyrimMUD.Gameplay;

namespace SkyrimMUD.Activities;

public sealed class RespawnActivity : BaseActivity
{
	private readonly MobileManager _mobiles;

	public RespawnActivity(MobileManager mobiles)
	{
		ArgumentNullException.ThrowIfNull(mobiles);
		_mobiles = mobiles;
	}

	public override TimeSpan Period => TimeSpan.FromSeconds(1);

	public override void Run(DateTimeOffset now)
	{
		_mobiles.RespawnDueAreas(now);
	}
}
