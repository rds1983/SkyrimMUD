using SkyrimMUD.Activities;
using SkyrimMUD.Model;

namespace SkyrimMUD.Gameplay;

public sealed class MobileManager
{
	private readonly GameData _data;
	private readonly ActivityScheduler _scheduler;
	private readonly Func<IEnumerable<Creature>> _creaturesProvider;
	private readonly Random _random;
	private readonly Action<Creature, string>? _notify;
	private readonly List<MobileInstance> _instances = [];

	public MobileManager(
		GameData data,
		ActivityScheduler scheduler,
		Func<IEnumerable<Creature>> creaturesProvider,
		Random? random = null,
		Action<Creature, string>? notify = null)
	{
		ArgumentNullException.ThrowIfNull(data);
		ArgumentNullException.ThrowIfNull(scheduler);
		ArgumentNullException.ThrowIfNull(creaturesProvider);
		_data = data;
		_scheduler = scheduler;
		_creaturesProvider = creaturesProvider;
		_random = random ?? Random.Shared;
		_notify = notify;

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
					ResetMobile(mobile, creatures);
					continue;
				}

				if (ReferenceEquals(mobile.CurrentRoom, targetRoom))
				{
					TryAttack(mobile, target, creatures, now);
					continue;
				}

				if (!TryPursue(mobile, targetRoom, creatures))
				{
					ResetMobile(mobile, creatures);
				}

				continue;
			}

			var newTarget = FindAggroTarget(mobile, creatures);
			if (newTarget is not null)
			{
				mobile.Target = newTarget;
				NotifyRoom(
					creatures,
					newTarget,
					recipient => ReferenceEquals(recipient, newTarget)
						? "The " + mobile.Name + " notices you."
						: "The " + mobile.Name + " notices " + newTarget.Name + ".",
					mobile.CurrentRoom,
					newTarget.CurrentRoom);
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

	private bool TryPursue(MobileInstance mobile, Room targetRoom, IReadOnlyList<Creature> creatures)
	{
		var fromRoom = mobile.CurrentRoom;
		var nextRoom = RoomPathfinder.GetNextRoom(fromRoom!, targetRoom);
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
		if (fromRoom is not null)
		{
			NotifyMovement(mobile, fromRoom, nextRoom, creatures);
		}

		return true;
	}

	private bool IsWithinLeash(MobileInstance mobile, Room targetRoom)
	{
		var distance = RoomPathfinder.GetDistance(mobile.HomeRoom, targetRoom);
		return distance is { } value && value <= mobile.Definition.LeashRange;
	}

	private void TryAttack(MobileInstance mobile, Creature target, IReadOnlyList<Creature> creatures, DateTimeOffset now)
	{
		if (mobile.NextAttackAt is { } nextAttackAt && now < nextAttackAt)
		{
			return;
		}

		var definition = mobile.Definition;
		var damage = _random.Next(definition.MinDamage, definition.MaxDamage + 1);
		target.TakeDamage(damage);
		NotifyRoom(
			creatures,
			target,
			recipient => ReferenceEquals(recipient, target)
				? "The " + mobile.Name + " hits you for " + damage + " damage."
				: "The " + mobile.Name + " hits " + target.Name + " for " + damage + " damage.",
			mobile.CurrentRoom);

		mobile.NextAttackAt = now + TimeSpan.FromSeconds(definition.AttackIntervalSeconds);
	}

	private void ResetMobile(MobileInstance mobile, IReadOnlyList<Creature> creatures)
	{
		var oldTarget = mobile.Target;
		var fromRoom = mobile.CurrentRoom;
		mobile.Target = null;
		mobile.NextAttackAt = null;
		mobile.MoveTo(mobile.HomeRoom);
		mobile.RestoreHealth();
		if (oldTarget is not null)
		{
			NotifyRoom(
				creatures,
				oldTarget,
				recipient => ReferenceEquals(recipient, oldTarget)
					? "The " + mobile.Name + " loses interest in you."
					: "The " + mobile.Name + " loses interest in " + oldTarget.Name + ".",
				mobile.CurrentRoom,
				oldTarget.CurrentRoom);
		}

		if (fromRoom is not null)
		{
			NotifyMovement(mobile, fromRoom, mobile.HomeRoom, creatures);
		}
	}

	private void NotifyMovement(
		MobileInstance mobile,
		Room fromRoom,
		Room toRoom,
		IReadOnlyList<Creature> creatures)
	{
		if (ReferenceEquals(fromRoom, toRoom))
		{
			return;
		}

		var direction = FindDirection(fromRoom, toRoom);
		if (direction is { } step)
		{
			var outward = Directions.ToKey(step);
			var inward = Directions.ToKey(Directions.Opposite(step));
			NotifyRoom(
				creatures,
				null,
				_ => "The " + mobile.Name + " leaves " + outward + ".",
				fromRoom);
			NotifyRoom(
				creatures,
				null,
				_ => "The " + mobile.Name + " arrives from the " + inward + ".",
				toRoom);
			return;
		}

		NotifyRoom(
			creatures,
			null,
			_ => "The " + mobile.Name + " vanishes.",
			fromRoom);
		NotifyRoom(
			creatures,
			null,
			_ => "The " + mobile.Name + " appears.",
			toRoom);
	}

	private static Direction? FindDirection(Room fromRoom, Room toRoom)
	{
		foreach (var direction in Directions.All)
		{
			if (fromRoom.Exits.TryGetValue(direction, out var destination)
				&& ReferenceEquals(destination, toRoom))
			{
				return direction;
			}
		}

		return null;
	}

	private void NotifyRoom(
		IReadOnlyList<Creature> creatures,
		Creature? target,
		Func<Creature, string> render,
		params Room?[] rooms)
	{
		var recipients = new HashSet<Creature>();
		if (target is not null)
		{
			recipients.Add(target);
		}

		foreach (var creature in creatures)
		{
			var room = creature.CurrentRoom;
			if (room is not null && rooms.Any(candidate => ReferenceEquals(candidate, room)))
			{
				recipients.Add(creature);
			}
		}

		foreach (var recipient in recipients)
		{
			Notify(recipient, render(recipient));
		}
	}

	private void Notify(Creature creature, string message)
	{
		_notify?.Invoke(creature, message);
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
