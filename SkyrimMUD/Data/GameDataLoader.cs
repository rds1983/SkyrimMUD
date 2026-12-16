using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using SkyrimMUD.Configuration;
using SkyrimMUD.Gameplay;
using SkyrimMUD.World;

namespace SkyrimMUD.Data;

public static class GameDataLoader
{
	public const string ConfigFileName = "config.json";
	public const string LocalConfigFileName = "config.local.json";
	public const string CharacterRulesFileName = "character-rules.json";
	public const string ProgressionRulesFileName = "progression-rules.json";
	public const string SkillsFileName = "skills.json";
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

		var skillGroups = objects.Skills.Groups.ToDictionary(group => group.Id, StringComparer.Ordinal);
		var skills = objects.Skills.Skills.ToDictionary(skill => skill.Id, StringComparer.Ordinal);

		return new GameData
		{
			DataDirectory = root,
			ConfigFileUsed = configFileUsed,
			Config = objects.Config,
			CharacterRules = objects.CharacterRules,
			ProgressionRules = objects.ProgressionRules,
			SkillGroups = skillGroups,
			Skills = skills,
			Areas = objects.Areas.Select(loadedArea => loadedArea.Area).ToArray(),
			Rooms = objects.Rooms
		};
	}

	private static LoadedObjects? LoadObjects(string root, List<string> errors, out string configFileUsed)
	{
		var config = LoadConfig(root, errors, out var configDisplayPath, out configFileUsed);
		var characterRules = LoadCharacterRules(root, errors);
		var progressionRules = LoadProgressionRules(root, errors);
		var skills = LoadSkills(root, errors);
		var areas = LoadAreas(root, errors, out var rooms);
		if (config is null || characterRules is null || progressionRules is null || skills is null)
		{
			return null;
		}

		return new LoadedObjects
		{
			Config = config,
			ConfigDisplayPath = configDisplayPath,
			CharacterRules = characterRules,
			ProgressionRules = progressionRules,
			Skills = skills,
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

	private static CharacterRules? LoadCharacterRules(string root, List<string> errors)
	{
		var path = Path.Combine(root, CharacterRulesFileName);
		if (!File.Exists(path))
		{
			errors.Add($"{CharacterRulesFileName}: File not found.");
			return null;
		}

		var rules = Deserialize<CharacterRules>(path, CharacterRulesFileName, errors);
		if (rules is null)
		{
			return null;
		}

		ValidateCharacterRules(rules, errors);
		return rules;
	}

	private static void ValidateCharacterRules(CharacterRules rules, List<string> errors)
	{
		if (rules.Attributes is null)
		{
			errors.Add($"{CharacterRulesFileName}: attributes is required.");
		}
		else
		{
			ValidatePositive(rules.Attributes.BaseHealth, "attributes.baseHealth", errors);
			ValidatePositive(rules.Attributes.HealthPerPoint, "attributes.healthPerPoint", errors);
			ValidatePositive(rules.Attributes.BaseMagicka, "attributes.baseMagicka", errors);
			ValidatePositive(rules.Attributes.MagickaPerPoint, "attributes.magickaPerPoint", errors);
			ValidatePositive(rules.Attributes.BaseStamina, "attributes.baseStamina", errors);
			ValidatePositive(rules.Attributes.StaminaPerPoint, "attributes.staminaPerPoint", errors);
		}

		if (rules.Regeneration is null)
		{
			errors.Add($"{CharacterRulesFileName}: regeneration is required.");
		}
		else
		{
			ValidateNonNegative(rules.Regeneration.HealthPercentPerMinute, "regeneration.healthPercentPerMinute", errors);
			ValidateNonNegative(rules.Regeneration.MagickaPercentPerMinute, "regeneration.magickaPercentPerMinute", errors);
			ValidateNonNegative(rules.Regeneration.StaminaPercentPerMinute, "regeneration.staminaPercentPerMinute", errors);
		}

		if (rules.Offense is null)
		{
			errors.Add($"{CharacterRulesFileName}: offense is required.");
		}
		else
		{
			ValidateNonNegative(rules.Offense.BaseAttackPower, "offense.baseAttackPower", errors);
			ValidatePercent(rules.Offense.BaseCriticalChancePercent, "offense.baseCriticalChancePercent", errors);
		}

		if (rules.Defense is null)
		{
			errors.Add($"{CharacterRulesFileName}: defense is required.");
		}
		else
		{
			ValidateNonNegative(rules.Defense.BaseArmor, "defense.baseArmor", errors);
			ValidateNonNegative(rules.Defense.BaseDefense, "defense.baseDefense", errors);
		}

		if (rules.Resistances is null)
		{
			errors.Add($"{CharacterRulesFileName}: resistances is required.");
		}
		else
		{
			ValidateResistance(rules.Resistances.BaseMagicResistancePercent, "resistances.baseMagicResistancePercent", errors);
			ValidateResistance(rules.Resistances.BaseFireResistancePercent, "resistances.baseFireResistancePercent", errors);
			ValidateResistance(rules.Resistances.BaseFrostResistancePercent, "resistances.baseFrostResistancePercent", errors);
			ValidateResistance(rules.Resistances.BaseShockResistancePercent, "resistances.baseShockResistancePercent", errors);
			ValidateResistance(rules.Resistances.BasePoisonResistancePercent, "resistances.basePoisonResistancePercent", errors);
			ValidatePercent(rules.Resistances.MaximumPercent, "resistances.maximumPercent", errors);
		}
	}

	private static void ValidatePositive(double value, string field, List<string> errors)
	{
		if (value <= 0)
		{
			errors.Add($"{CharacterRulesFileName}: {field} must be positive (got {value}).");
		}
	}

	private static void ValidateNonNegative(double value, string field, List<string> errors)
	{
		if (value < 0)
		{
			errors.Add($"{CharacterRulesFileName}: {field} cannot be negative (got {value}).");
		}
	}

	private static void ValidatePercent(double value, string field, List<string> errors)
	{
		if (value is < 0 or > 100)
		{
			errors.Add($"{CharacterRulesFileName}: {field} must be between 0 and 100 (got {value}).");
		}
	}

	private static void ValidateResistance(double value, string field, List<string> errors)
	{
		if (value is < -100 or > 100)
		{
			errors.Add($"{CharacterRulesFileName}: {field} must be between -100 and 100 (got {value}).");
		}
	}

	private static ProgressionRules? LoadProgressionRules(string root, List<string> errors)
	{
		var path = Path.Combine(root, ProgressionRulesFileName);
		if (!File.Exists(path))
		{
			errors.Add($"{ProgressionRulesFileName}: File not found.");
			return null;
		}

		var rules = Deserialize<ProgressionRules>(path, ProgressionRulesFileName, errors);
		if (rules is null)
		{
			return null;
		}

		ValidateProgressionRules(rules, errors);
		return rules;
	}

	private static void ValidateProgressionRules(ProgressionRules rules, List<string> errors)
	{
		if (rules.Skills is null)
		{
			errors.Add($"{ProgressionRulesFileName}: skills is required.");
		}
		else
		{
			var skills = rules.Skills;
			if (skills.StartingLevel < 1)
			{
				errors.Add($"{ProgressionRulesFileName}: skills.startingLevel must be positive (got {skills.StartingLevel}).");
			}

			if (skills.MaximumLevel <= skills.StartingLevel)
			{
				errors.Add($"{ProgressionRulesFileName}: skills.maximumLevel must be greater than skills.startingLevel (got {skills.StartingLevel}-{skills.MaximumLevel}).");
			}

			if (skills.BaseCost < 1)
			{
				errors.Add($"{ProgressionRulesFileName}: skills.baseCost must be positive (got {skills.BaseCost}).");
			}

			if (skills.CostIncreasePerLevel < 0)
			{
				errors.Add($"{ProgressionRulesFileName}: skills.costIncreasePerLevel cannot be negative (got {skills.CostIncreasePerLevel}).");
			}
		}

		if (rules.Leveling is null)
		{
			errors.Add($"{ProgressionRulesFileName}: leveling is required.");
		}
		else
		{
			var leveling = rules.Leveling;
			if (leveling.StartingLevel < 1)
			{
				errors.Add($"{ProgressionRulesFileName}: leveling.startingLevel must be positive (got {leveling.StartingLevel}).");
			}

			if (leveling.ProgressPerSkillIncrease < 1)
			{
				errors.Add($"{ProgressionRulesFileName}: leveling.progressPerSkillIncrease must be positive (got {leveling.ProgressPerSkillIncrease}).");
			}

			if (leveling.BaseProgressRequired < 1)
			{
				errors.Add($"{ProgressionRulesFileName}: leveling.baseProgressRequired must be positive (got {leveling.BaseProgressRequired}).");
			}

			if (leveling.ProgressRequiredIncreasePerLevel < 0)
			{
				errors.Add($"{ProgressionRulesFileName}: leveling.progressRequiredIncreasePerLevel cannot be negative (got {leveling.ProgressRequiredIncreasePerLevel}).");
			}
		}
	}

	private static SkillsData? LoadSkills(string root, List<string> errors)
	{
		var path = Path.Combine(root, SkillsFileName);
		if (!File.Exists(path))
		{
			errors.Add($"{SkillsFileName}: File not found.");
			return null;
		}

		var data = Deserialize<SkillsData>(path, SkillsFileName, errors);
		if (data is null)
		{
			return null;
		}

		ValidateSkills(data, errors);
		return data;
	}

	private static void ValidateSkills(SkillsData data, List<string> errors)
	{
		if (data.Groups is null)
		{
			errors.Add($"{SkillsFileName}: groups is required.");
		}
		else if (data.Groups.Count == 0)
		{
			errors.Add($"{SkillsFileName}: groups must contain at least one group.");
		}
		else
		{
			var groupIds = new HashSet<string>(StringComparer.Ordinal);
			for (var index = 0; index < data.Groups.Count; index++)
			{
				var group = data.Groups[index];
				if (group is null)
				{
					errors.Add($"{SkillsFileName}: groups[{index}]: group cannot be null.");
					continue;
				}

				var location = string.IsNullOrWhiteSpace(group.Id)
					? $"{SkillsFileName}: groups[{index}]"
					: $"{SkillsFileName}: group '{group.Id}'";
				if (string.IsNullOrWhiteSpace(group.Id))
				{
					errors.Add($"{location}: id is required and cannot be blank.");
				}
				else if (!IdPattern.IsMatch(group.Id))
				{
					errors.Add($"{location}: id must contain only lowercase letters, digits, and single hyphens (for example, 'combat').");
				}
				else if (!groupIds.Add(group.Id))
				{
					errors.Add($"{location}: duplicate group id '{group.Id}'.");
				}

				if (string.IsNullOrWhiteSpace(group.Name))
				{
					errors.Add($"{location}: name is required and cannot be blank.");
				}
			}
		}

		if (data.Skills is null)
		{
			errors.Add($"{SkillsFileName}: skills is required.");
		}
		else if (data.Skills.Count == 0)
		{
			errors.Add($"{SkillsFileName}: skills must contain at least one skill.");
		}
		else
		{
			var skillIds = new HashSet<string>(StringComparer.Ordinal);
			for (var index = 0; index < data.Skills.Count; index++)
			{
				var skill = data.Skills[index];
				if (skill is null)
				{
					errors.Add($"{SkillsFileName}: skills[{index}]: skill cannot be null.");
					continue;
				}

				var location = string.IsNullOrWhiteSpace(skill.Id)
					? $"{SkillsFileName}: skills[{index}]"
					: $"{SkillsFileName}: skill '{skill.Id}'";
				if (string.IsNullOrWhiteSpace(skill.Id))
				{
					errors.Add($"{location}: id is required and cannot be blank.");
				}
				else if (!IdPattern.IsMatch(skill.Id))
				{
					errors.Add($"{location}: id must contain only lowercase letters, digits, and single hyphens (for example, 'one-handed').");
				}
				else if (!skillIds.Add(skill.Id))
				{
					errors.Add($"{location}: duplicate skill id '{skill.Id}'.");
				}

				if (string.IsNullOrWhiteSpace(skill.Name))
				{
					errors.Add($"{location}: name is required and cannot be blank.");
				}

				if (string.IsNullOrWhiteSpace(skill.GroupId))
				{
					errors.Add($"{location}: group is required and cannot be blank.");
				}
			}
		}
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

		var groupsById = new Dictionary<string, SkillGroupDefinition>(StringComparer.Ordinal);
		foreach (var group in objects.Skills.Groups)
		{
			if (group is not null)
			{
				groupsById[group.Id] = group;
			}
		}

		foreach (var skill in objects.Skills.Skills)
		{
			if (skill is null)
			{
				continue;
			}

			if (!groupsById.TryGetValue(skill.GroupId, out var group))
			{
				errors.Add($"{SkillsFileName}: skill '{skill.Id}' references unknown group '{skill.GroupId}'.");
			}
			else
			{
				skill.Group = group;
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

		public required CharacterRules CharacterRules { get; init; }

		public required ProgressionRules ProgressionRules { get; init; }

		public required SkillsData Skills { get; init; }

		public required List<LoadedArea> Areas { get; init; }

		public required Dictionary<int, Room> Rooms { get; init; }
	}

	private sealed record LoadedArea(Area Area, string DisplayPath);
}
