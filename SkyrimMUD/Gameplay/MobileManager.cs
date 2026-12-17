using SkyrimMUD.Activities;
using SkyrimMUD.Model;
using SkyrimMUD.Server.Commands;

namespace SkyrimMUD.Gameplay;

public sealed class MobileManager
{
	private readonly GameData _data;
	private readonly ActivityScheduler _scheduler;
	private readonly Random _random;
	private readonly List<MobileInstance> _instances = [];
	private readonly AttackCommand _attackCommand;
	private readonly MoveCommand _moveCommand = new();

	public MobileManager(GameData data, ActivityScheduler scheduler, Random? random = null)
	{
		ArgumentNullException.ThrowIfNull(data);
		ArgumentNullException.ThrowIfNull(scheduler);
		_data = data;
		_scheduler = scheduler;
		_random = random ?? Random.Shared;
		_attackCommand = new AttackCommand(_random);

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
		GameContext.UnregisterCreature(mobile);
		return true;
	}

	public void Update(DateTimeOffset now)
	{
		var creatures = GameContext.GetAllCreatures()
			.Where(creature => creature is Player && creature.IsAlive && creature.IsInWorld)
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
				NotifyAggro(mobile, newTarget);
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

		var direction = RoomPathfinder.GetDirection(fromRoom!, nextRoom);
		if (direction is null)
		{
			return false;
		}

		ExecuteMobileCommand(mobile, _moveCommand, Directions.ToKey(direction.Value), string.Empty);
		return ReferenceEquals(mobile.CurrentRoom, nextRoom);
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

		ExecuteMobileCommand(mobile, _attackCommand, "attack", target.Name);
		mobile.NextAttackAt = now + TimeSpan.FromSeconds(mobile.Definition.AttackIntervalSeconds);
	}

	private void ResetMobile(MobileInstance mobile)
	{
		var oldTarget = mobile.Target;
		mobile.Target = null;
		mobile.NextAttackAt = null;
		mobile.RestoreHealth();

		if (oldTarget is not null)
		{
			NotifyDisengage(mobile, oldTarget);
		}

		MoveHome(mobile);
	}

	private void NotifyAggro(MobileInstance mobile, Creature target)
	{
		var context = CreateMobileContext(mobile, "notice", target.Name);
		if (ReferenceEquals(target.CurrentRoom, mobile.CurrentRoom))
		{
			context.TellRoom(
				context.CurrentRoom,
				mobile,
				recipient => ReferenceEquals(recipient, target)
					? "The " + mobile.Name + " notices you."
					: "The " + mobile.Name + " notices " + target.Name + ".");
			return;
		}

		context.SendTo(target, _ => "The " + mobile.Name + " notices you.");
		context.TellRoom(
			context.CurrentRoom,
			mobile,
			_ => "The " + mobile.Name + " notices " + target.Name + ".");
		if (target.CurrentRoom is { } targetRoom)
		{
			context.TellRoom(
				targetRoom,
				target,
				_ => "The " + mobile.Name + " notices " + target.Name + ".");
		}
	}

	private void NotifyDisengage(MobileInstance mobile, Creature oldTarget)
	{
		var context = CreateMobileContext(mobile);
		if (ReferenceEquals(oldTarget.CurrentRoom, mobile.CurrentRoom))
		{
			context.TellRoom(
				context.CurrentRoom,
				mobile,
				recipient => ReferenceEquals(recipient, oldTarget)
					? "The " + mobile.Name + " loses interest in you."
					: "The " + mobile.Name + " loses interest in " + oldTarget.Name + ".");
			return;
		}

		context.SendTo(oldTarget, _ => "The " + mobile.Name + " loses interest in you.");
		context.TellRoom(
			context.CurrentRoom,
			mobile,
			_ => "The " + mobile.Name + " loses interest in " + oldTarget.Name + ".");
		if (oldTarget.CurrentRoom is { } targetRoom)
		{
			context.TellRoom(
				targetRoom,
				oldTarget,
				_ => "The " + mobile.Name + " loses interest in " + oldTarget.Name + ".");
		}
	}

	private void MoveHome(MobileInstance mobile)
	{
		var steps = 0;
		while (mobile.CurrentRoom is { } currentRoom
			&& !ReferenceEquals(currentRoom, mobile.HomeRoom)
			&& steps < 256)
		{
			var nextRoom = RoomPathfinder.GetNextRoom(currentRoom, mobile.HomeRoom);
			var direction = nextRoom is null ? null : RoomPathfinder.GetDirection(currentRoom, nextRoom);
			if (direction is null)
			{
				mobile.MoveTo(mobile.HomeRoom);
				return;
			}

			ExecuteMobileCommand(mobile, _moveCommand, Directions.ToKey(direction.Value), string.Empty);
			steps++;
		}
	}

	private CommandContext CreateMobileContext(MobileInstance mobile, string command = "", string argument = "")
	{
		return new CommandContext(mobile, command, argument);
	}

	private void ExecuteMobileCommand(MobileInstance mobile, BaseCommand command, string word, string argument)
	{
		var context = CreateMobileContext(mobile, word, argument);
		command.Execute(context);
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
		GameContext.RegisterCreature(instance);
		return instance;
	}
}
