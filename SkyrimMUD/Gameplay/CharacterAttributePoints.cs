using SkyrimMUD.Model;

namespace SkyrimMUD.Gameplay;

public sealed class CharacterAttributePoints
{
	public int Health { get; set; }

	public int Magicka { get; set; }

	public int Stamina { get; set; }

	public void Validate()
	{
		if (Health < 0 || Magicka < 0 || Stamina < 0)
		{
			throw new GameActionException("Attribute points cannot be negative.");
		}
	}
}
