namespace SkyrimMUD.Tests;

internal sealed class TempDataDirectory : IDisposable
{
	public const string ValidConfig = """
		{
			"gameName": "Test Game",
			"startRoomId": 1,
			"server": {
				"host": "127.0.0.1",
				"port": 4000
			}
		}
		""";

	public const string ValidArea = """
		{
			"id": "test-area",
			"name": "Test Area",
			"roomIdRange": {
				"min": 1,
				"max": 100
			},
			"rooms": [
				{
					"id": 1,
					"name": "Hub",
					"description": "A hub room.",
					"exits": {
						"west": 2,
						"east": 3,
						"north": 4,
						"south": 5,
						"up": 6,
						"down": 7
					}
				},
				{
					"id": 2,
					"name": "West Room",
					"description": "A west room.",
					"exits": { "east": 1 }
				},
				{
					"id": 3,
					"name": "East Room",
					"description": "An east room.",
					"exits": { "west": 1 }
				},
				{
					"id": 4,
					"name": "North Room",
					"description": "A north room.",
					"exits": { "south": 1 }
				},
				{
					"id": 5,
					"name": "South Room",
					"description": "A south room.",
					"exits": { "north": 1 }
				},
				{
					"id": 6,
					"name": "Up Room",
					"description": "An upper room.",
					"exits": { "down": 1 }
				},
				{
					"id": 7,
					"name": "Down Room",
					"description": "A lower room.",
					"exits": { "up": 1 }
				}
			]
		}
		""";

	public TempDataDirectory()
	{
		Root = Path.Combine(Path.GetTempPath(), "SkyrimMUD.Tests", Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(Root);
	}

	public string Root { get; }

	public void Write(string relativePath, string content)
	{
		var fullPath = Path.Combine(Root, relativePath.Replace('/', Path.DirectorySeparatorChar));
		Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
		File.WriteAllText(fullPath, content);
	}

	public void WriteValidGame()
	{
		Write("config.json", ValidConfig);
		Write("world/areas/test-area.json", ValidArea);
	}

	public void Dispose()
	{
		if (Directory.Exists(Root))
		{
			Directory.Delete(Root, recursive: true);
		}
	}
}
