using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using SkyrimMUD.Configuration;
using SkyrimMUD.World;

namespace SkyrimMUD.Data;

public static class GameDataLoader
{
	public const string ConfigFileName = "config.json";
	public const string LocalConfigFileName = "config.local.json";
	public const string AreasDirectoryRelativePath = "world/areas";

	private static readonly Regex IdPattern = new(
		"^[a-z0-9]+(?:-[a-z0-9]+)*$",
		RegexOptions.CultureInvariant);

	public static GameData Load(string dataDirectory)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);

		var root = Path.GetFullPath(dataDirectory);
		if (!Directory.Exists(root))
		{
			throw new GameDataLoadException([$"Data directory not found: {root}"]);
		}

		var errors = new List<string>();

		var objects = LoadObjects(root, errors, out var configFileUsed);
		if (objects is null || errors.Count > 0)
		{
			throw new GameDataLoadException(errors);
		}

		ResolveReferences(objects, errors);
		if (errors.Count > 0)
		{
			throw new GameDataLoadException(errors);
		}

		return new GameData
		{
			DataDirectory = root,
			ConfigFileUsed = configFileUsed,
			Config = objects.Config,
			Areas = objects.Areas.Select(loadedArea => loadedArea.Area).ToArray(),
			Rooms = objects.Rooms
		};
	}

	private static LoadedObjects? LoadObjects(string root, List<string> errors, out string configFileUsed)
	{
		var config = LoadConfig(root, errors, out var configDisplayPath, out configFileUsed);
		var areas = LoadAreas(root, errors, out var rooms);
		if (config is null)
		{
			return null;
		}

		return new LoadedObjects
		{
			Config = config,
			ConfigDisplayPath = configDisplayPath,
			Areas = areas,
			Rooms = rooms
		};
	}

	private static GameConfig? LoadConfig(
		string root,
		List<string> errors,
		out string displayPath,
		out string configFileUsed)
	{
		var basePath = Path.Combine(root, ConfigFileName);
		displayPath = ConfigFileName;
		configFileUsed = basePath;
		if (!File.Exists(basePath))
		{
			errors.Add($"{ConfigFileName}: File not found.");
			return null;
		}

		var baseObject = ReadConfigObject(basePath, ConfigFileName, errors);
		if (baseObject is null)
		{
			return null;
		}

		var localPath = Path.Combine(root, LocalConfigFileName);
		var configObject = baseObject;
		if (File.Exists(localPath))
		{
			var localObject = ReadConfigObject(localPath, LocalConfigFileName, errors);
			if (localObject is null)
			{
				return null;
			}

			MergeConfigObject(baseObject, localObject);
			displayPath = LocalConfigFileName;
			configFileUsed = localPath;
		}

		var config = DeserializeConfigObject<GameConfig>(configObject, displayPath, errors);
		if (config is null)
		{
			return null;
		}

		if (string.IsNullOrWhiteSpace(config.GameName))
		{
			errors.Add($"{displayPath}: gameName is required and cannot be blank.");
		}

		if (config.StartRoom is null || config.StartRoom.Id <= 0)
		{
			var roomId = config.StartRoom?.Id ?? 0;
			errors.Add($"{displayPath}: startRoomId must be a positive room id (got {roomId}).");
		}

		if (config.Server is null)
		{
			errors.Add($"{displayPath}: server is required.");
		}
		else
		{
			if (string.IsNullOrWhiteSpace(config.Server.Host))
			{
				errors.Add($"{displayPath}: server.host is required and cannot be blank.");
			}

			if (config.Server.Port is < 1 or > 65535)
			{
				errors.Add($"{displayPath}: server.port must be between 1 and 65535 (got {config.Server.Port}).");
			}

			if (config.Server.MaxConnections is < 1 or > 10000)
			{
				errors.Add($"{displayPath}: server.maxConnections must be between 1 and 10000 (got {config.Server.MaxConnections}).");
			}

			if (config.Server.MaxInputLength is < 1 or > 4096)
			{
				errors.Add($"{displayPath}: server.maxInputLength must be between 1 and 4096 (got {config.Server.MaxInputLength}).");
			}

			if (config.Server.IdleTimeoutSeconds is < 0 or > 86400)
			{
				errors.Add($"{displayPath}: server.idleTimeoutSeconds must be between 0 and 86400 (got {config.Server.IdleTimeoutSeconds}).");
			}

			if (config.Server.MaxCommandsPerSecond is < 1 or > 1000)
			{
				errors.Add($"{displayPath}: server.maxCommandsPerSecond must be between 1 and 1000 (got {config.Server.MaxCommandsPerSecond}).");
			}
		}

		return config;
	}

	private static JsonObject? ReadConfigObject(string path, string displayPath, List<string> errors)
	{
		string json;
		try
		{
			json = File.ReadAllText(path);
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			errors.Add($"{displayPath}: Could not read file: {exception.Message}");
			return null;
		}

		try
		{
			var node = JsonNode.Parse(
				json,
				documentOptions: new JsonDocumentOptions
				{
					CommentHandling = JsonCommentHandling.Skip,
					AllowTrailingCommas = true
				});
			if (node is not JsonObject obj)
			{
				errors.Add($"{displayPath}: Expected a JSON object.");
				return null;
			}

			return obj;
		}
		catch (JsonException exception)
		{
			errors.Add($"{displayPath}: Invalid JSON: {exception.Message}");
			return null;
		}
	}

	private static void MergeConfigObject(JsonObject target, JsonObject overrides)
	{
		foreach (var property in overrides)
		{
			var existingKey = target
				.Select(pair => pair.Key)
				.FirstOrDefault(key => string.Equals(key, property.Key, StringComparison.OrdinalIgnoreCase));
			if (existingKey is not null)
			{
				target.Remove(existingKey);
			}

			target[property.Key] = property.Value?.DeepClone();
		}
	}

	private static T? DeserializeConfigObject<T>(JsonObject obj, string displayPath, List<string> errors)
	{
		try
		{
			var value = JsonSerializer.Deserialize<T>(obj.ToJsonString(), JsonDefaults.Options);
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

	private static List<LoadedArea> LoadAreas(
		string root,
		List<string> errors,
		out Dictionary<int, Room> rooms)
	{
		rooms = new Dictionary<int, Room>();
		var areas = new List<LoadedArea>();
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

		foreach (var file in files)
		{
			var displayPath = ToDisplayPath(root, file);
			var area = Deserialize<Area>(file, displayPath, errors);
			if (area is null)
			{
				continue;
			}

			areas.Add(new LoadedArea(area, displayPath));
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
				ValidateRoom(room, roomLocation, area.RoomIdRange, rooms, errors);
			}
		}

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
		}
	}

	private static void ResolveReferences(LoadedObjects objects, List<string> errors)
	{
		var config = objects.Config;
		if (config.StartRoom is null)
		{
			errors.Add($"{objects.ConfigDisplayPath}: startRoomId must be a positive room id (got 0).");
		}
		else if (!objects.Rooms.TryGetValue(config.StartRoom.Id, out var startRoom))
		{
			errors.Add($"{objects.ConfigDisplayPath}: startRoomId {config.StartRoom.Id} does not match any room.");
		}
		else
		{
			config.StartRoom = startRoom;
		}

		foreach (var loadedArea in objects.Areas)
		{
			foreach (var room in loadedArea.Area.Rooms)
			{
				var location = $"{loadedArea.DisplayPath}: room {room.Id}";
				var resolvedExits = new Dictionary<Direction, Room>();

				foreach (var (direction, target) in room.Exits)
				{
					var directionKey = Directions.ToKey(direction);
					if (target is null || target.Id <= 0)
					{
						var targetId = target?.Id ?? 0;
						errors.Add($"{location}: exit '{directionKey}' destination must be a positive room id (got {targetId}).");
						continue;
					}

					if (target.Id == room.Id)
					{
						errors.Add($"{location}: exit '{directionKey}' cannot point to the same room.");
						continue;
					}

					if (!objects.Rooms.TryGetValue(target.Id, out var destination))
					{
						errors.Add($"{location}: exit '{directionKey}' points to unknown room {target.Id}.");
						continue;
					}

					resolvedExits[direction] = destination;
				}

				room.Exits = resolvedExits;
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

	private sealed class LoadedObjects
	{
		public required GameConfig Config { get; init; }

		public required string ConfigDisplayPath { get; init; }

		public required List<LoadedArea> Areas { get; init; }

		public required Dictionary<int, Room> Rooms { get; init; }
	}

	private sealed record LoadedArea(Area Area, string DisplayPath);
}
