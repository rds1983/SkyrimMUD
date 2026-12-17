using SkyrimMUD.Activities;
using SkyrimMUD.Model;

namespace SkyrimMUD.Gameplay;

public sealed class MobileManager
{
	private readonly GameData _data;
	private readonly ActivityScheduler _scheduler;
	private readonly Func<IEnumerable<Creature>> _creaturesProvider;
	private readonly Random _random;
	private readonly List<MobileInstance> _instances = [];

	public MobileManager(
		GameData data,
		ActivityScheduler scheduler,
		Func<IEnumerable<Creature>> creaturesProvider,
		Random? random = null)
	{
		ArgumentNullException.ThrowIfNull(data);
		ArgumentNullException.ThrowIfNull(scheduler);
		ArgumentNullException.ThrowIfNull(creaturesProvider);
		_data = data;
		_scheduler = scheduler;
		_creaturesProvider = creaturesProvider;
		_random = random ?? Random.Shared;

		foreach (var area in data.Areas)
		{
			foreach (var room in area.Rooms)
			{
				foreach (var slot in room.MobileSpawns)
				{
					slot.Room = room;
					slot.Instance = null;
				}
			}
		}
	}

	public IReadOnlyList<MobileInstance> Instances => _instances;

	public void SpawnAll()
	{
		var now = _scheduler.Now;
		foreach (var area in _data.Areas)
		{
			foreach (var room in area.Rooms)
			{
				foreach (var slot in room.MobileSpawns)
				{
					if (slot.Instance is null)
					{
						SpawnSlot(slot);
					}
				}
			}

			area.LastRespawn = now;
		}
	}

	public IReadOnlyList<MobileInstance> RespawnDueAreas(DateTimeOffset now)
	{
		var spawned = new List<MobileInstance>();
		foreach (var area in _data.Areas)
		{
			if (area.LastRespawn is { } lastRespawn && now - lastRespawn < area.RepopPeriod)
			{
				continue;
			}

			spawned.AddRange(RespawnArea(area, now));
		}

		return spawned;
	}

	public IReadOnlyList<MobileInstance> RespawnArea(Area area, DateTimeOffset now)
	{
		ArgumentNullException.ThrowIfNull(area);
		var spawned = new List<MobileInstance>();
		foreach (var room in area.Rooms)
		{
			foreach (var slot in room.MobileSpawns)
			{
				if (slot.Instance is null)
				{
					spawned.Add(SpawnSlot(slot));
				}
			}
		}

		area.LastRespawn = now;
		return spawned;
	}

	public IReadOnlyList<MobileInstance> GetMobilesInRoom(Room room)
	{
		ArgumentNullException.ThrowIfNull(room);
		return _instances
			.Where(mobile => ReferenceEquals(mobile.CurrentRoom, room))
			.ToArray();
	}

	public bool RemoveMobile(MobileInstance mobile)
	{
		ArgumentNullException.ThrowIfNull(mobile);
		if (!_instances.Remove(mobile))
		{
			return false;
		}

		mobile.Slot.Instance = null;
		mobile.Target = null;
		mobile.NextAttackAt = null;
		mobile.CurrentHealth = 0;
		return true;
	}

	public void Update(DateTimeOffset now)
	{
		var creatures = _creaturesProvider()
			.Where(creature => creature is not null && creature.IsAlive && creature.IsInWorld)
			.ToArray();

		foreach (var mobile in _instances.ToArray())
		{
			if (!mobile.IsInWorld)
			{
				continue;
			}

			if (mobile.Target is { } target)
			{
				var targetRoom = target.CurrentRoom;
				if (!creatures.Contains(target)
					|| targetRoom is null
					|| !IsWithinLeash(mobile, targetRoom))
				{
					ResetMobile(mobile);
					continue;
				}

				if (ReferenceEquals(mobile.CurrentRoom, targetRoom))
				{
					TryAttack(mobile, target, now);
					continue;
				}

				if (!TryPursue(mobile, targetRoom))
				{
					ResetMobile(mobile);
				}

				continue;
			}

			var newTarget = FindAggroTarget(mobile, creatures);
			if (newTarget is not null)
			{
				mobile.Target = newTarget;
			}
		}
	}

	private Creature? FindAggroTarget(MobileInstance mobile, IReadOnlyList<Creature> creatures)
	{
		Creature? best = null;
		var bestDistance = int.MaxValue;
		foreach (var creature in creatures)
		{
			var creatureRoom = creature.CurrentRoom;
			if (creatureRoom is null)
			{
				continue;
			}

			var distance = RoomPathfinder.GetDistance(mobile.CurrentRoom!, creatureRoom);
			if (distance is not { } value || value > mobile.Definition.AggroRange || value >= bestDistance)
			{
				continue;
			}

			best = creature;
			bestDistance = value;
		}

		return best;
	}

	private bool TryPursue(MobileInstance mobile, Room targetRoom)
	{
		var nextRoom = RoomPathfinder.GetNextRoom(mobile.CurrentRoom!, targetRoom);
		if (nextRoom is null)
		{
			return false;
		}

		var homeDistance = RoomPathfinder.GetDistance(mobile.HomeRoom, nextRoom);
		if (homeDistance is not { } distance || distance > mobile.Definition.LeashRange)
		{
			return false;
		}

		mobile.MoveTo(nextRoom);
		return true;
	}

	private bool IsWithinLeash(MobileInstance mobile, Room targetRoom)
	{
		var distance = RoomPathfinder.GetDistance(mobile.HomeRoom, targetRoom);
		return distance is { } value && value <= mobile.Definition.LeashRange;
	}

	private void TryAttack(MobileInstance mobile, Creature target, DateTimeOffset now)
	{
		if (mobile.NextAttackAt is { } nextAttackAt && now < nextAttackAt)
		{
			return;
		}

		var definition = mobile.Definition;
		var damage = _random.Next(definition.MinDamage, definition.MaxDamage + 1);
		target.TakeDamage(damage);
		mobile.NextAttackAt = now + TimeSpan.FromSeconds(definition.AttackIntervalSeconds);
	}

	private void ResetMobile(MobileInstance mobile)
	{
		mobile.Target = null;
		mobile.NextAttackAt = null;
		mobile.MoveTo(mobile.HomeRoom);
		mobile.RestoreHealth();
	}

	private MobileInstance SpawnSlot(MobileSpawnSlot slot)
	{
		var definition = slot.Mobile
			?? throw new InvalidOperationException($"Mobile spawn '{slot.Mobile?.Id}' has no resolved definition.");
		var room = slot.Room
			?? throw new InvalidOperationException($"Mobile spawn '{slot.Mobile?.Id}' has no room.");
		var instance = new MobileInstance(slot, definition, room);
		slot.Instance = instance;
		_instances.Add(instance);
		return instance;
	}
}
