namespace SkyrimMUD.Model;

public sealed class MobileInstance : Creature
{
	public MobileInstance(MobileSpawnSlot slot, MobileDefinition definition, Room currentRoom)
	{
		ArgumentNullException.ThrowIfNull(slot);
		ArgumentNullException.ThrowIfNull(definition);
		ArgumentNullException.ThrowIfNull(currentRoom);
		Slot = slot;
		Definition = definition;
		Name = definition.Name;
		MoveTo(currentRoom);
		RestoreHealth();
	}

	public MobileSpawnSlot Slot { get; }

	public MobileDefinition Definition { get; }

	public Room HomeRoom => Slot.Room ?? throw new InvalidOperationException("Mobile spawn has no home room.");

	public override int MaxHealth => Definition.MaxHealth;

	public override string LookDescription => Definition.Description;

	public Creature? Target { get; internal set; }

	public DateTimeOffset? NextAttackAt { get; internal set; }
}
