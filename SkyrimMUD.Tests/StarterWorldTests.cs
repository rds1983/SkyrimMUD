using SkyrimMUD.Data;
using SkyrimMUD.Model;

namespace SkyrimMUD.Tests;

public class StarterWorldTests
{
	private const string TownArea = """
		{
			"id": "starter-town",
			"name": "Test Town",
			"roomIdRange": { "min": 1, "max": 100 },
			"repopPeriodSeconds": 300,
			"rooms": [
				{ "id": 1, "name": "Gate", "description": "The town gate.", "exits": { "north": 2, "south": 101 } },
				{ "id": 2, "name": "Square", "description": "The market square.", "exits": { "south": 1 } }
			]
		}
		""";

	private const string HuntingArea = """
		{
			"id": "hunting-grounds",
			"name": "Test Hunting Grounds",
			"roomIdRange": { "min": 101, "max": 200 },
			"repopPeriodSeconds": 120,
			"rooms": [
				{ "id": 101, "name": "Old Road", "description": "A road south of town.", "exits": { "north": 1, "south": 102 } },
				{ "id": 102, "name": "Pinewood Edge", "description": "A clearing in the pines.", "exits": { "north": 101 }, "mobileSpawns": [ "test-wolf" ] }
			]
		}
		""";

	[Fact]
	public void Town_and_hunting_ground_areas_load_with_cross_area_route_and_spawns()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		dataDirectory.WriteValidMobiles();
		File.Delete(Path.Combine(dataDirectory.Root, "world", "areas", "test-area.json"));
		dataDirectory.Write("world/areas/starter-town.json", TownArea);
		dataDirectory.Write("world/areas/hunting-grounds.json", HuntingArea);

		var data = GameDataLoader.Load(dataDirectory.Root);

		Assert.Equal(2, data.Areas.Count);
		Assert.Same(data.Rooms[101], data.Rooms[1].Exits[Direction.South]);
		Assert.Same(data.Rooms[1], data.Rooms[101].Exits[Direction.North]);
		var slot = Assert.Single(data.Rooms[102].MobileSpawns);
		Assert.Same(data.Mobiles["test-wolf"], slot.Mobile);
		var hunting = Assert.Single(data.Areas, area => area.Id == "hunting-grounds");
		Assert.Equal(120, hunting.RepopPeriodSeconds);
	}
}
