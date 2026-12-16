using System.Text.Json;
using System.Text.RegularExpressions;
using SkyrimMUD.Configuration;
using SkyrimMUD.World;

namespace SkyrimMUD.Data;

public static class GameDataLoader
{
	public const string ConfigFileName = "config.json";
	public const string AreasDirectoryRelativePath = "world/areas";

	private static readonly Regex IdPattern = new(
		"^[a-z0-9]+(?:-[a-z0-9]+)*$",
		RegexOptions.CultureInvariant);

	private static readonly string ValidDirections = string.Join(", ", Directions.All.Select(Directions.ToKey));

	public static string DefaultDataDirectory => Path.Combine(AppContext.BaseDirectory, "Data");

	public static GameData Load(string dataDirectory)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);

		var root = Path.GetFullPath(dataDirectory);
		if (!Directory.Exists(root))
		{
			throw new GameDataLoadException([$"Data directory not found: {root}"]);
		}

		var errors = new List<string>();
		var config = LoadConfig(root, errors);
		var areas = LoadAreas(root, errors, out var rooms);

		if (errors.Count > 0)
		{
			throw new GameDataLoadException(errors);
		}

		return new GameData
		{
			Config = config!,
			Areas = areas,
			Rooms = rooms
		};
	}

	private static GameConfig? LoadConfig(string root, List<string> errors)
	{
		var path = Path.Combine(root, ConfigFileName);
		if (!File.Exists(path))
		{
			errors.Add($"{ConfigFileName}: File not found.");
			return null;
		}

		var config = Deserialize<GameConfig>(path, ConfigFileName, errors);
		if (config is null)
		{
			return null;
		}

		if (string.IsNullOrWhiteSpace(config.GameName))
		{
			errors.Add($"{ConfigFileName}: gameName is required and cannot be blank.");
		}

		if (config.Server is null)
		{
			errors.Add($"{ConfigFileName}: server is required.");
		}
		else
		{
			if (string.IsNullOrWhiteSpace(config.Server.Host))
			{
				errors.Add($"{ConfigFileName}: server.host is required and cannot be blank.");
			}

			if (config.Server.Port is < 1 or > 65535)
			{
				errors.Add($"{ConfigFileName}: server.port must be between 1 and 65535 (got {config.Server.Port}).");
			}
		}

		return config;
	}

	private static List<Area> LoadAreas(
		string root,
		List<string> errors,
		out Dictionary<int, Room> rooms)
	{
		rooms = new Dictionary<int, Room>();
		var areas = new List<Area>();
		var areasDirectory = Path.Combine(root, "world", "areas");
		if (!Directory.Exists(areasDirectory))
		{
			errors.Add($"{AreasDirectoryRelativePath}: Directory not found.");
			return areas;
		}

		var files = Directory.GetFiles(areasDirectory, "*.json", SearchOption.TopDirectoryOnly)
			.OrderBy(path => path, StringComparer.Ordinal)
			.ToArray();
		if (files.Length == 0)
		{
			errors.Add($"{AreasDirectoryRelativePath}: No area JSON files found.");
			return areas;
		}

		var areaIds = new HashSet<string>(StringComparer.Ordinal);
		var areaRanges = new List<(string AreaId, int Min, int Max)>();
		var roomLocations = new List<(Room Room, string Location)>();
		foreach (var file in files)
		{
			var displayPath = ToDisplayPath(root, file);
			var area = Deserialize<Area>(file, displayPath, errors);
			if (area is null)
			{
				continue;
			}

			areas.Add(area);
			ValidateArea(area, displayPath, areaIds, errors);
			ValidateRoomIdRange(area, displayPath, areaRanges, errors);

			if (area.Rooms is null)
			{
				errors.Add($"{AreaLocation(area, displayPath)}: rooms is required.");
				continue;
			}

			if (area.Rooms.Count == 0)
			{
				errors.Add($"{AreaLocation(area, displayPath)}: rooms must contain at least one room.");
				continue;
			}

			for (var index = 0; index < area.Rooms.Count; index++)
			{
				var room = area.Rooms[index];
				if (room is null)
				{
					errors.Add($"{displayPath}: rooms[{index}]: room cannot be null.");
					continue;
				}

				var roomLocation = room.Id > 0
					? $"{displayPath}: room {room.Id}"
					: $"{displayPath}: rooms[{index}]";
				ValidateRoom(room, roomLocation, area.RoomIdRange, rooms, roomLocations, errors);
			}
		}

		ValidateExits(rooms, roomLocations, errors);
		return areas;
	}

	private static void ValidateArea(Area area, string displayPath, HashSet<string> areaIds, List<string> errors)
	{
		if (string.IsNullOrWhiteSpace(area.Id))
		{
			errors.Add($"{displayPath}: area id is required and cannot be blank.");
		}
		else if (!IdPattern.IsMatch(area.Id))
		{
			errors.Add($"{displayPath}: area id '{area.Id}' must contain only lowercase letters, digits, and single hyphens (for example, 'starter-area').");
		}
		else if (!areaIds.Add(area.Id))
		{
			errors.Add($"{displayPath}: duplicate area id '{area.Id}'.");
		}

		if (string.IsNullOrWhiteSpace(area.Name))
		{
			errors.Add($"{AreaLocation(area, displayPath)}: name is required and cannot be blank.");
		}
	}

	private static void ValidateRoomIdRange(
		Area area,
		string displayPath,
		List<(string AreaId, int Min, int Max)> areaRanges,
		List<string> errors)
	{
		var areaLocation = AreaLocation(area, displayPath);
		var range = area.RoomIdRange;
		if (range is null)
		{
			errors.Add($"{areaLocation}: roomIdRange is required.");
			return;
		}

		var valid = true;
		if (range.Min <= 0)
		{
			errors.Add($"{areaLocation}: roomIdRange.min must be a positive integer (got {range.Min}).");
			valid = false;
		}

		if (range.Max < range.Min)
		{
			errors.Add($"{areaLocation}: roomIdRange.max must be greater than or equal to roomIdRange.min (got {range.Min}-{range.Max}).");
			valid = false;
		}

		if (!valid)
		{
			return;
		}

		foreach (var existing in areaRanges)
		{
			if (range.Min <= existing.Max && range.Max >= existing.Min)
			{
				errors.Add($"{areaLocation}: roomIdRange {range.Min}-{range.Max} overlaps roomIdRange {existing.Min}-{existing.Max} of area '{existing.AreaId}'.");
			}
		}

		areaRanges.Add((area.Id, range.Min, range.Max));
	}

	private static void ValidateRoom(
		Room room,
		string roomLocation,
		RoomIdRange? roomIdRange,
		Dictionary<int, Room> rooms,
		List<(Room Room, string Location)> roomLocations,
		List<string> errors)
	{
		if (room.Id <= 0)
		{
			errors.Add($"{roomLocation}: id must be a positive integer.");
		}
		else if (!rooms.TryAdd(room.Id, room))
		{
			errors.Add($"{roomLocation}: duplicate room id {room.Id}.");
		}
		else if (roomIdRange is not null
			&& roomIdRange.Min > 0
			&& roomIdRange.Max >= roomIdRange.Min
			&& (room.Id < roomIdRange.Min || room.Id > roomIdRange.Max))
		{
			errors.Add($"{roomLocation}: id is outside the area's roomIdRange {roomIdRange.Min}-{roomIdRange.Max}.");
		}

		if (string.IsNullOrWhiteSpace(room.Name))
		{
			errors.Add($"{roomLocation}: name is required and cannot be blank.");
		}

		if (string.IsNullOrWhiteSpace(room.Description))
		{
			errors.Add($"{roomLocation}: description is required and cannot be blank.");
		}

		if (room.Exits is null)
		{
			errors.Add($"{roomLocation}: exits must be an object when present.");
			return;
		}

		roomLocations.Add((room, roomLocation));
	}

	private static void ValidateExits(
		IReadOnlyDictionary<int, Room> rooms,
		List<(Room Room, string Location)> roomLocations,
		List<string> errors)
	{
		foreach (var (room, location) in roomLocations)
		{
			foreach (var (direction, destination) in room.Exits)
			{
				if (!Directions.TryParse(direction, out _))
				{
					errors.Add($"{location}: exit '{direction}' has an unknown direction. Valid directions are {ValidDirections}.");
					continue;
				}

				if (destination <= 0)
				{
					errors.Add($"{location}: exit '{direction}' destination must be a positive room id (got {destination}).");
				}
				else if (destination == room.Id)
				{
					errors.Add($"{location}: exit '{direction}' cannot point to the same room.");
				}
				else if (!rooms.ContainsKey(destination))
				{
					errors.Add($"{location}: exit '{direction}' points to unknown room {destination}.");
				}
			}
		}
	}

	private static T? Deserialize<T>(string path, string displayPath, List<string> errors)
	{
		string json;
		try
		{
			json = File.ReadAllText(path);
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			errors.Add($"{displayPath}: Could not read file: {exception.Message}");
			return default;
		}

		try
		{
			var value = JsonSerializer.Deserialize<T>(json, JsonDefaults.Options);
			if (value is null)
			{
				errors.Add($"{displayPath}: Expected a JSON object.");
			}

			return value;
		}
		catch (JsonException exception)
		{
			errors.Add($"{displayPath}: Invalid JSON: {exception.Message}");
			return default;
		}
	}

	private static string AreaLocation(Area area, string displayPath)
	{
		return string.IsNullOrWhiteSpace(area.Id)
			? $"{displayPath}: area"
			: $"{displayPath}: area '{area.Id}'";
	}

	private static string ToDisplayPath(string root, string path)
	{
		return Path.GetRelativePath(root, path).Replace('\\', '/');
	}
}
