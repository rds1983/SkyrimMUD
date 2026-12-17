using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using SkyrimMUD.Model;
using SkyrimMUD.Gameplay;

namespace SkyrimMUD.Data;

public static class GameDataLoader
{
	public const string ConfigFileName = "config.json";
	public const string LocalConfigFileName = "config.local.json";
	public const string CharacterRulesFileName = "character-rules.json";
	public const string ProgressionRulesFileName = "progression-rules.json";
	public const string PerksFileName = "perks.json";
	public const string SkillsFileName = "skills.json";
	public const string MobilesDirectoryRelativePath = "Mobiles";
	public const string ItemsDirectoryRelativePath = "Items";
	public const string LootTablesDirectoryRelativePath = "LootTables";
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
		var perks = objects.Perks.Perks.ToDictionary(perk => perk.Id, StringComparer.Ordinal);

		return new GameData
		{
			DataDirectory = root,
			ConfigFileUsed = configFileUsed,
			Config = objects.Config,
			CharacterRules = objects.CharacterRules,
			ProgressionRules = objects.ProgressionRules,
			Perks = perks,
			Mobiles = objects.Mobiles.ToDictionary(
				loadedMobile => loadedMobile.Mobile.Id,
				loadedMobile => loadedMobile.Mobile,
				StringComparer.Ordinal),
			Items = objects.Items.ToDictionary(
				loadedItem => loadedItem.Item.Id,
				loadedItem => loadedItem.Item,
				StringComparer.Ordinal),
			LootTables = objects.LootTables.ToDictionary(
				loadedTable => loadedTable.Table.Id,
				loadedTable => loadedTable.Table,
				StringComparer.Ordinal),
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
		var perks = LoadPerks(root, errors);
		var mobiles = LoadMobiles(root, errors);
		var items = LoadItems(root, errors);
		var lootTables = LoadLootTables(root, errors);
		var areas = LoadAreas(root, errors, out var rooms);
		if (config is null
			|| characterRules is null
			|| progressionRules is null
			|| skills is null
			|| perks is null
			|| mobiles is null
			|| items is null
			|| lootTables is null)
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
			Perks = perks,
			Mobiles = mobiles,
			Items = items,
			LootTables = lootTables,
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

		if (rules.Combat is null)
		{
			errors.Add($"{CharacterRulesFileName}: combat must be an object when present.");
		}
		else
		{
			ValidateCombatRules(rules.Combat, errors);
		}

		if (rules.Inventory is null)
		{
			errors.Add($"{CharacterRulesFileName}: inventory must be an object when present.");
		}
		else if (rules.Inventory.Capacity < 1)
		{
			errors.Add($"{CharacterRulesFileName}: inventory.capacity must be positive (got {rules.Inventory.Capacity}).");
		}
	}

	private static void ValidateCombatRules(CombatRules combat, List<string> errors)
	{
		if (combat.AttackIntervalSeconds < 1)
		{
			errors.Add($"{CharacterRulesFileName}: combat.attackIntervalSeconds must be positive (got {combat.AttackIntervalSeconds}).");
		}

		if (combat.StaminaCostPerAttack < 0)
		{
			errors.Add($"{CharacterRulesFileName}: combat.staminaCostPerAttack cannot be negative (got {combat.StaminaCostPerAttack}).");
		}

		if (combat.LowStaminaDamageMultiplier is < 0 or > 1)
		{
			errors.Add($"{CharacterRulesFileName}: combat.lowStaminaDamageMultiplier must be between 0 and 1 (got {combat.LowStaminaDamageMultiplier}).");
		}

		if (combat.BaseHitChancePercent is < 1 or > 100)
		{
			errors.Add($"{CharacterRulesFileName}: combat.baseHitChancePercent must be between 1 and 100 (got {combat.BaseHitChancePercent}).");
		}

		if (combat.DefensePenaltyPerPoint < 0)
		{
			errors.Add($"{CharacterRulesFileName}: combat.defensePenaltyPerPoint cannot be negative (got {combat.DefensePenaltyPerPoint}).");
		}

		if (combat.MinimumHitChancePercent is < 0 or > 100)
		{
			errors.Add($"{CharacterRulesFileName}: combat.minimumHitChancePercent must be between 0 and 100 (got {combat.MinimumHitChancePercent}).");
		}

		if (combat.MaximumHitChancePercent is < 0 or > 100 || combat.MaximumHitChancePercent < combat.MinimumHitChancePercent)
		{
			errors.Add($"{CharacterRulesFileName}: combat.maximumHitChancePercent must be between minimumHitChancePercent and 100 (got {combat.MaximumHitChancePercent}).");
		}

		if (combat.ArmorMitigationPerPointPercent < 0)
		{
			errors.Add($"{CharacterRulesFileName}: combat.armorMitigationPerPointPercent cannot be negative (got {combat.ArmorMitigationPerPointPercent}).");
		}

		if (combat.MaximumArmorMitigationPercent is < 0 or > 100)
		{
			errors.Add($"{CharacterRulesFileName}: combat.maximumArmorMitigationPercent must be between 0 and 100 (got {combat.MaximumArmorMitigationPercent}).");
		}

		if (combat.CriticalDamageMultiplier < 1)
		{
			errors.Add($"{CharacterRulesFileName}: combat.criticalDamageMultiplier must be at least 1 (got {combat.CriticalDamageMultiplier}).");
		}

		if (combat.PlayerRecoverySeconds < 1)
		{
			errors.Add($"{CharacterRulesFileName}: combat.playerRecoverySeconds must be positive (got {combat.PlayerRecoverySeconds}).");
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

	private static PerksData? LoadPerks(string root, List<string> errors)
	{
		var path = Path.Combine(root, PerksFileName);
		if (!File.Exists(path))
		{
			errors.Add($"{PerksFileName}: File not found.");
			return null;
		}

		var data = Deserialize<PerksData>(path, PerksFileName, errors);
		if (data is null)
		{
			return null;
		}

		ValidatePerks(data, errors);
		return data;
	}

	private static void ValidatePerks(PerksData data, List<string> errors)
	{
		if (data.Perks is null)
		{
			errors.Add($"{PerksFileName}: perks is required.");
			return;
		}

		if (data.Perks.Count == 0)
		{
			errors.Add($"{PerksFileName}: perks must contain at least one perk.");
			return;
		}

		var perkIds = new HashSet<string>(StringComparer.Ordinal);
		for (var index = 0; index < data.Perks.Count; index++)
		{
			var perk = data.Perks[index];
			if (perk is null)
			{
				errors.Add($"{PerksFileName}: perks[{index}]: perk cannot be null.");
				continue;
			}

			ValidatePerk(perk, index, perkIds, errors);
		}
	}

	private static void ValidatePerk(
		PerkDefinition perk,
		int index,
		HashSet<string> perkIds,
		List<string> errors)
	{
		var location = string.IsNullOrWhiteSpace(perk.Id)
			? $"{PerksFileName}: perks[{index}]"
			: $"{PerksFileName}: perk '{perk.Id}'";
		if (string.IsNullOrWhiteSpace(perk.Id))
		{
			errors.Add($"{location}: id is required and cannot be blank.");
		}
		else if (!IdPattern.IsMatch(perk.Id))
		{
			errors.Add($"{location}: id must contain only lowercase letters, digits, and single hyphens (for example, 'weapon-mastery').");
		}
		else if (!perkIds.Add(perk.Id))
		{
			errors.Add($"{location}: duplicate perk id '{perk.Id}'.");
		}

		if (string.IsNullOrWhiteSpace(perk.Name))
		{
			errors.Add($"{location}: name is required and cannot be blank.");
		}

		if (string.IsNullOrWhiteSpace(perk.Description))
		{
			errors.Add($"{location}: description is required and cannot be blank.");
		}

		if (perk.Skill is null || string.IsNullOrWhiteSpace(perk.Skill.Id))
		{
			errors.Add($"{location}: skill is required and cannot be blank.");
		}

		if (perk.Ranks is null)
		{
			errors.Add($"{location}: ranks is required.");
			return;
		}

		if (perk.Ranks.Count == 0)
		{
			errors.Add($"{location}: ranks must contain at least one rank.");
			return;
		}

		for (var rankIndex = 0; rankIndex < perk.Ranks.Count; rankIndex++)
		{
			ValidatePerkRank(perk, location, rankIndex, perk.Ranks[rankIndex], errors);
		}
	}

	private static void ValidatePerkRank(
		PerkDefinition perk,
		string perkLocation,
		int rankIndex,
		PerkRankDefinition? rank,
		List<string> errors)
	{
		var expectedRank = rankIndex + 1;
		var rankLocation = $"{perkLocation} rank {expectedRank}";
		if (rank is null)
		{
			errors.Add($"{rankLocation}: rank cannot be null.");
			return;
		}

		if (rank.Rank != expectedRank)
		{
			errors.Add($"{rankLocation}: rank must be {expectedRank} (got {rank.Rank}).");
		}

		if (rank.SkillRequirement < 0)
		{
			errors.Add($"{rankLocation}: skillRequirement cannot be negative (got {rank.SkillRequirement}).");
		}

		if (rank.Cost < 1)
		{
			errors.Add($"{rankLocation}: cost must be positive (got {rank.Cost}).");
		}

		if (rank.Prerequisites is null)
		{
			errors.Add($"{rankLocation}: prerequisites must be an array.");
		}
		else
		{
			for (var index = 0; index < rank.Prerequisites.Count; index++)
			{
				ValidatePerkPrerequisite(rank.Prerequisites[index], rankLocation, index, errors);
			}
		}

		if (rank.Effects is null)
		{
			errors.Add($"{rankLocation}: effects is required.");
		}
		else if (rank.Effects.Count == 0)
		{
			errors.Add($"{rankLocation}: effects must contain at least one effect.");
		}
		else
		{
			for (var index = 0; index < rank.Effects.Count; index++)
			{
				ValidatePerkEffect(rank.Effects[index], rankLocation, index, errors);
			}
		}
	}

	private static void ValidatePerkPrerequisite(
		PerkPrerequisiteDefinition? prerequisite,
		string rankLocation,
		int index,
		List<string> errors)
	{
		if (prerequisite is null)
		{
			errors.Add($"{rankLocation}: prerequisites[{index}] cannot be null.");
			return;
		}

		if (prerequisite.Perk is null || string.IsNullOrWhiteSpace(prerequisite.Perk.Id))
		{
			errors.Add($"{rankLocation}: prerequisites[{index}] perk is required.");
		}

		if (prerequisite.Rank < 1)
		{
			errors.Add($"{rankLocation}: prerequisites[{index}] rank must be positive (got {prerequisite.Rank}).");
		}
	}

	private static void ValidatePerkEffect(
		PerkEffectDefinition? effect,
		string rankLocation,
		int index,
		List<string> errors)
	{
		if (effect is null)
		{
			errors.Add($"{rankLocation}: effects[{index}] cannot be null.");
			return;
		}

		if (!PerkEffectCalculator.IsSupportedEffectType(effect.Type))
		{
			errors.Add($"{rankLocation}: effects[{index}] has unknown type '{effect.Type}'.");
		}

		if (!double.IsFinite(effect.Value))
		{
			errors.Add($"{rankLocation}: effects[{index}] value must be finite.");
		}
	}

	private static List<LoadedMobile>? LoadMobiles(string root, List<string> errors)
	{
		var directory = Path.Combine(root, MobilesDirectoryRelativePath);
		if (!Directory.Exists(directory))
		{
			return [];
		}

		var files = Directory
			.GetFiles(directory, "*.json", SearchOption.TopDirectoryOnly)
			.OrderBy(path => path, StringComparer.Ordinal)
			.ToArray();
		var mobileIds = new HashSet<string>(StringComparer.Ordinal);
		var loaded = new List<LoadedMobile>();
		foreach (var file in files)
		{
			var displayPath = ToDisplayPath(root, file);
			var mobile = Deserialize<MobileDefinition>(file, displayPath, errors);
			if (mobile is null)
			{
				continue;
			}

			ValidateMobile(mobile, displayPath, mobileIds, errors);
			loaded.Add(new LoadedMobile(mobile, displayPath));
		}

		return loaded;
	}

	private static void ValidateMobile(
		MobileDefinition mobile,
		string displayPath,
		HashSet<string> mobileIds,
		List<string> errors)
	{
		var location = string.IsNullOrWhiteSpace(mobile.Id)
			? $"{displayPath}: mobile"
			: $"{displayPath}: mobile '{mobile.Id}'";
		if (string.IsNullOrWhiteSpace(mobile.Id))
		{
			errors.Add($"{location}: id is required and cannot be blank.");
		}
		else if (!IdPattern.IsMatch(mobile.Id))
		{
			errors.Add($"{location}: id must contain only lowercase letters, digits, and single hyphens (for example, 'hungry-wolf').");
		}
		else if (!mobileIds.Add(mobile.Id))
		{
			errors.Add($"{location}: duplicate mobile id '{mobile.Id}'.");
		}

		if (string.IsNullOrWhiteSpace(mobile.Name))
		{
			errors.Add($"{location}: name is required and cannot be blank.");
		}

		if (string.IsNullOrWhiteSpace(mobile.Description))
		{
			errors.Add($"{location}: description is required and cannot be blank.");
		}

		if (mobile.Level < 1)
		{
			errors.Add($"{location}: level must be positive (got {mobile.Level}).");
		}

		if (mobile.MaxHealth < 1)
		{
			errors.Add($"{location}: maxHealth must be positive (got {mobile.MaxHealth}).");
		}

		if (mobile.Armor < 0)
		{
			errors.Add($"{location}: armor cannot be negative (got {mobile.Armor}).");
		}

		if (mobile.Defense < 0)
		{
			errors.Add($"{location}: defense cannot be negative (got {mobile.Defense}).");
		}

		if (mobile.MinDamage < 0)
		{
			errors.Add($"{location}: minDamage cannot be negative (got {mobile.MinDamage}).");
		}

		if (mobile.MaxDamage < mobile.MinDamage)
		{
			errors.Add($"{location}: maxDamage must be greater than or equal to minDamage (got {mobile.MinDamage}-{mobile.MaxDamage}).");
		}

		if (mobile.AttackIntervalSeconds < 1)
		{
			errors.Add($"{location}: attackIntervalSeconds must be positive (got {mobile.AttackIntervalSeconds}).");
		}

		if (mobile.AggroRange < 0)
		{
			errors.Add($"{location}: aggroRange cannot be negative (got {mobile.AggroRange}).");
		}

		if (mobile.LeashRange < mobile.AggroRange)
		{
			errors.Add($"{location}: leashRange must be greater than or equal to aggroRange ({mobile.AggroRange}).");
		}

		if (mobile.CriticalChancePercent is < 0 or > 100)
		{
			errors.Add($"{location}: criticalChancePercent must be between 0 and 100 (got {mobile.CriticalChancePercent}).");
		}

		if (mobile.ExperienceReward < 0)
		{
			errors.Add($"{location}: experienceReward cannot be negative (got {mobile.ExperienceReward}).");
		}

		if (mobile.Skills is null)
		{
			errors.Add($"{location}: skills must be an array.");
		}
		else
		{
			var skillIds = new HashSet<string>(StringComparer.Ordinal);
			for (var skillIndex = 0; skillIndex < mobile.Skills.Count; skillIndex++)
			{
				var skill = mobile.Skills[skillIndex];
				var skillLocation = $"{location}: skills[{skillIndex}]";
				if (skill is null)
				{
					errors.Add($"{skillLocation}: skill entry cannot be null.");
					continue;
				}

				if (skill.Skill is null || string.IsNullOrWhiteSpace(skill.Skill.Id))
				{
					errors.Add($"{skillLocation}: skill is required and cannot be blank.");
				}
				else if (!skillIds.Add(skill.Skill.Id))
				{
					errors.Add($"{skillLocation}: duplicate skill '{skill.Skill.Id}'.");
				}

				if (skill.Level < 0)
				{
					errors.Add($"{skillLocation}: level cannot be negative (got {skill.Level}).");
				}
			}
		}

		if (mobile.Loot is null)
		{
			errors.Add($"{location}: loot must be an array.");
		}
		else
		{
			for (var lootIndex = 0; lootIndex < mobile.Loot.Count; lootIndex++)
			{
				if (mobile.Loot[lootIndex] is null || string.IsNullOrWhiteSpace(mobile.Loot[lootIndex].Id))
				{
					errors.Add($"{location}: loot[{lootIndex}] cannot be blank.");
				}
			}
		}
	}

	private static List<LoadedItem>? LoadItems(string root, List<string> errors)
	{
		var directory = Path.Combine(root, ItemsDirectoryRelativePath);
		if (!Directory.Exists(directory))
		{
			return [];
		}

		var files = Directory
			.GetFiles(directory, "*.json", SearchOption.TopDirectoryOnly)
			.OrderBy(path => path, StringComparer.Ordinal)
			.ToArray();
		var itemIds = new HashSet<string>(StringComparer.Ordinal);
		var loaded = new List<LoadedItem>();
		foreach (var file in files)
		{
			var displayPath = ToDisplayPath(root, file);
			var item = Deserialize<ItemDefinition>(file, displayPath, errors);
			if (item is null)
			{
				continue;
			}

			ValidateItem(item, displayPath, itemIds, errors);
			loaded.Add(new LoadedItem(item, displayPath));
		}

		return loaded;
	}

	private static void ValidateItem(
		ItemDefinition item,
		string displayPath,
		HashSet<string> itemIds,
		List<string> errors)
	{
		var location = string.IsNullOrWhiteSpace(item.Id)
			? $"{displayPath}: item"
			: $"{displayPath}: item '{item.Id}'";
		if (string.IsNullOrWhiteSpace(item.Id))
		{
			errors.Add($"{location}: id is required and cannot be blank.");
		}
		else if (!IdPattern.IsMatch(item.Id))
		{
			errors.Add($"{location}: id must contain only lowercase letters, digits, and single hyphens (for example, 'wolf-pelt').");
		}
		else if (!itemIds.Add(item.Id))
		{
			errors.Add($"{location}: duplicate item id '{item.Id}'.");
		}

		if (string.IsNullOrWhiteSpace(item.Name))
		{
			errors.Add($"{location}: name is required and cannot be blank.");
		}

		if (string.IsNullOrWhiteSpace(item.Description))
		{
			errors.Add($"{location}: description is required and cannot be blank.");
		}

		if (item.Slot is { } slot && !Enum.IsDefined(slot))
		{
			errors.Add($"{location}: slot must be a supported equipment slot.");
		}

		if (item.Armor < 0)
		{
			errors.Add($"{location}: armor cannot be negative (got {item.Armor}).");
		}

		if (item.AttackPower < 0)
		{
			errors.Add($"{location}: attackPower cannot be negative (got {item.AttackPower}).");
		}

		if (item.Defense < 0)
		{
			errors.Add($"{location}: defense cannot be negative (got {item.Defense}).");
		}

		if (item.MaxHealth < 0)
		{
			errors.Add($"{location}: maxHealth cannot be negative (got {item.MaxHealth}).");
		}

		if (item.MaxMagicka < 0)
		{
			errors.Add($"{location}: maxMagicka cannot be negative (got {item.MaxMagicka}).");
		}

		if (item.MaxStamina < 0)
		{
			errors.Add($"{location}: maxStamina cannot be negative (got {item.MaxStamina}).");
		}

		if (item.CriticalChancePercent is < 0 or > 100)
		{
			errors.Add($"{location}: criticalChancePercent must be between 0 and 100 (got {item.CriticalChancePercent}).");
		}

		if (item.RequiredLevel < 1)
		{
			errors.Add($"{location}: requiredLevel must be positive (got {item.RequiredLevel}).");
		}

		if (item.RequiredSkillLevel < 0)
		{
			errors.Add($"{location}: requiredSkillLevel cannot be negative (got {item.RequiredSkillLevel}).");
		}

		if (item.RequiredSkill is null && item.RequiredSkillLevel > 0)
		{
			errors.Add($"{location}: requiredSkillLevel requires requiredSkill.");
		}

		if (item.Weight < 0)
		{
			errors.Add($"{location}: weight cannot be negative (got {item.Weight}).");
		}

		if (item.Value < 0)
		{
			errors.Add($"{location}: value cannot be negative (got {item.Value}).");
		}

		if (item.MaxStack < 1)
		{
			errors.Add($"{location}: maxStack must be positive (got {item.MaxStack}).");
		}
	}

	private static List<LoadedLootTable>? LoadLootTables(string root, List<string> errors)
	{
		var directory = Path.Combine(root, LootTablesDirectoryRelativePath);
		if (!Directory.Exists(directory))
		{
			return [];
		}

		var files = Directory
			.GetFiles(directory, "*.json", SearchOption.TopDirectoryOnly)
			.OrderBy(path => path, StringComparer.Ordinal)
			.ToArray();
		var tableIds = new HashSet<string>(StringComparer.Ordinal);
		var loaded = new List<LoadedLootTable>();
		foreach (var file in files)
		{
			var displayPath = ToDisplayPath(root, file);
			var table = Deserialize<LootTableDefinition>(file, displayPath, errors);
			if (table is null)
			{
				continue;
			}

			ValidateLootTable(table, displayPath, tableIds, errors);
			loaded.Add(new LoadedLootTable(table, displayPath));
		}

		return loaded;
	}

	private static void ValidateLootTable(
		LootTableDefinition table,
		string displayPath,
		HashSet<string> tableIds,
		List<string> errors)
	{
		var location = string.IsNullOrWhiteSpace(table.Id)
			? $"{displayPath}: loot table"
			: $"{displayPath}: loot table '{table.Id}'";
		if (string.IsNullOrWhiteSpace(table.Id))
		{
			errors.Add($"{location}: id is required and cannot be blank.");
		}
		else if (!IdPattern.IsMatch(table.Id))
		{
			errors.Add($"{location}: id must contain only lowercase letters, digits, and single hyphens (for example, 'wolf-pelt').");
		}
		else if (!tableIds.Add(table.Id))
		{
			errors.Add($"{location}: duplicate loot table id '{table.Id}'.");
		}

		if (table.GoldMin < 0)
		{
			errors.Add($"{location}: goldMin cannot be negative (got {table.GoldMin}).");
		}

		if (table.GoldMax < table.GoldMin)
		{
			errors.Add($"{location}: goldMax must be greater than or equal to goldMin (got {table.GoldMin}-{table.GoldMax}).");
		}

		if (table.Entries is null)
		{
			errors.Add($"{location}: entries must be an array.");
		}
		else
		{
			for (var index = 0; index < table.Entries.Count; index++)
			{
				var entry = table.Entries[index];
				var entryLocation = $"{location}: entries[{index}]";
				if (entry is null)
				{
					errors.Add($"{entryLocation}: entry cannot be null.");
					continue;
				}

				if (entry.Item is null || string.IsNullOrWhiteSpace(entry.Item.Id))
				{
					errors.Add($"{entryLocation}: item is required and cannot be blank.");
				}

				if (entry.MinCount < 1)
				{
					errors.Add($"{entryLocation}: minCount must be positive (got {entry.MinCount}).");
				}

				if (entry.MaxCount < entry.MinCount)
				{
					errors.Add($"{entryLocation}: maxCount must be greater than or equal to minCount (got {entry.MinCount}-{entry.MaxCount}).");
				}

				if (entry.ChancePercent is < 0 or > 100)
				{
					errors.Add($"{entryLocation}: chancePercent must be between 0 and 100 (got {entry.ChancePercent}).");
				}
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

				if (skill.Group is null || string.IsNullOrWhiteSpace(skill.Group.Id))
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

		if (area.RepopPeriodSeconds < 1)
		{
			errors.Add($"{AreaLocation(area, displayPath)}: repopPeriodSeconds must be positive (got {area.RepopPeriodSeconds}).");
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

		if (room.MobileSpawns is null)
		{
			errors.Add($"{roomLocation}: mobileSpawns must be an array when present.");
		}
		else
		{
			for (var index = 0; index < room.MobileSpawns.Count; index++)
			{
				var slot = room.MobileSpawns[index];
				if (slot is null)
				{
					errors.Add($"{roomLocation}: mobileSpawns[{index}] cannot be null.");
				}
				else if (slot.Mobile is null || string.IsNullOrWhiteSpace(slot.Mobile.Id))
				{
					errors.Add($"{roomLocation}: mobileSpawns[{index}] requires a mobile id.");
				}
			}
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

			if (!groupsById.TryGetValue(skill.Group.Id, out var group))
			{
				errors.Add($"{SkillsFileName}: skill '{skill.Id}' references unknown group '{skill.Group.Id}'.");
			}
			else
			{
				skill.Group = group;
			}
		}

		var skillsById = new Dictionary<string, SkillDefinition>(StringComparer.Ordinal);
		foreach (var skill in objects.Skills.Skills)
		{
			if (skill is not null)
			{
				skillsById[skill.Id] = skill;
			}
		}

		var perksById = new Dictionary<string, PerkDefinition>(StringComparer.Ordinal);
		foreach (var perk in objects.Perks.Perks)
		{
			if (perk is not null)
			{
				perksById[perk.Id] = perk;
			}
		}

		var itemsById = new Dictionary<string, ItemDefinition>(StringComparer.Ordinal);
		foreach (var loadedItem in objects.Items)
		{
			var item = loadedItem.Item;
			if (item.RequiredSkill is not null && !string.IsNullOrWhiteSpace(item.RequiredSkill.Id))
			{
				if (!skillsById.TryGetValue(item.RequiredSkill.Id, out var requiredSkill))
				{
					errors.Add($"{loadedItem.DisplayPath}: item '{item.Id}': requiredSkill '{item.RequiredSkill.Id}' references unknown skill.");
				}
				else
				{
					item.RequiredSkill = requiredSkill;
				}
			}

			itemsById[item.Id] = item;
		}

		var lootTablesById = new Dictionary<string, LootTableDefinition>(StringComparer.Ordinal);
		foreach (var loadedTable in objects.LootTables)
		{
			var table = loadedTable.Table;
			if (table.Entries is not null)
			{
				foreach (var entry in table.Entries)
				{
					if (entry?.Item is null || string.IsNullOrWhiteSpace(entry.Item.Id))
					{
						continue;
					}

					if (!itemsById.TryGetValue(entry.Item.Id, out var item))
					{
						errors.Add($"{loadedTable.DisplayPath}: loot table '{table.Id}': entry item '{entry.Item.Id}' references unknown item.");
					}
					else
					{
						entry.Item = item;
					}
				}
			}

			lootTablesById[table.Id] = table;
		}

		foreach (var loadedMobile in objects.Mobiles)
		{
			var mobile = loadedMobile.Mobile;
			if (mobile.Loot is not null)
			{
				for (var index = 0; index < mobile.Loot.Count; index++)
				{
					var tableRef = mobile.Loot[index];
					if (tableRef is null || string.IsNullOrWhiteSpace(tableRef.Id))
					{
						continue;
					}

					if (!lootTablesById.TryGetValue(tableRef.Id, out var lootTable))
					{
						errors.Add($"{loadedMobile.DisplayPath}: mobile '{mobile.Id}': loot '{tableRef.Id}' references unknown loot table.");
					}
					else
					{
						mobile.Loot[index] = lootTable;
					}
				}
			}
		}

		var mobilesById = new Dictionary<string, MobileDefinition>(StringComparer.Ordinal);
		foreach (var loadedMobile in objects.Mobiles)
		{
			mobilesById[loadedMobile.Mobile.Id] = loadedMobile.Mobile;
		}

		foreach (var loadedMobile in objects.Mobiles)
		{
			var mobile = loadedMobile.Mobile;
			if (mobile.Skills is null)
			{
				continue;
			}

			foreach (var mobileSkill in mobile.Skills)
			{
				if (mobileSkill?.Skill is null || string.IsNullOrWhiteSpace(mobileSkill.Skill.Id))
				{
					continue;
				}

				if (!skillsById.TryGetValue(mobileSkill.Skill.Id, out var skill))
				{
					errors.Add($"{loadedMobile.DisplayPath}: mobile '{mobile.Id}': skill '{mobileSkill.Skill.Id}' references unknown skill.");
				}
				else
				{
					mobileSkill.Skill = skill;
				}
			}
		}

		foreach (var loadedArea in objects.Areas)
		{
			foreach (var room in loadedArea.Area.Rooms)
			{
				foreach (var slot in room.MobileSpawns)
				{
					slot.Room = room;
					var mobileId = slot.Mobile?.Id;
					if (string.IsNullOrWhiteSpace(mobileId))
					{
						continue;
					}

					if (!mobilesById.TryGetValue(mobileId, out var mobile))
					{
						errors.Add($"{loadedArea.DisplayPath}: room {room.Id}: mobile spawn references unknown mobile '{mobileId}'.");
					}
					else
					{
						slot.Mobile = mobile;
					}
				}
			}
		}

		foreach (var perk in objects.Perks.Perks)
		{
			if (perk is null)
			{
				continue;
			}

			if (!skillsById.TryGetValue(perk.Skill.Id, out var perkSkill))
			{
				errors.Add($"{PerksFileName}: perk '{perk.Id}' references unknown skill '{perk.Skill.Id}'.");
			}
			else
			{
				perk.Skill = perkSkill;
			}

			foreach (var rank in perk.Ranks)
			{
				if (rank is null || rank.Prerequisites is null)
				{
					continue;
				}

				foreach (var prerequisite in rank.Prerequisites)
				{
					if (prerequisite is null || prerequisite.Perk is null || string.IsNullOrWhiteSpace(prerequisite.Perk.Id))
					{
						continue;
					}

					if (!perksById.TryGetValue(prerequisite.Perk.Id, out var prerequisitePerk))
					{
						errors.Add($"{PerksFileName}: perk '{perk.Id}' rank {rank.Rank} references unknown prerequisite perk '{prerequisite.Perk.Id}'.");
					}
					else if (prerequisite.Rank < 1 || prerequisite.Rank > prerequisitePerk.Ranks.Count)
					{
						errors.Add($"{PerksFileName}: perk '{perk.Id}' rank {rank.Rank} references missing rank {prerequisite.Rank} of perk '{prerequisite.Perk.Id}'.");
					}
					else
					{
						prerequisite.Perk = prerequisitePerk;
					}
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

	private sealed class LoadedObjects
	{
		public required GameConfig Config { get; init; }

		public required string ConfigDisplayPath { get; init; }

		public required CharacterRules CharacterRules { get; init; }

		public required ProgressionRules ProgressionRules { get; init; }

		public required PerksData Perks { get; init; }

		public required List<LoadedMobile> Mobiles { get; init; }

		public required List<LoadedItem> Items { get; init; }

		public required List<LoadedLootTable> LootTables { get; init; }

		public required SkillsData Skills { get; init; }

		public required List<LoadedArea> Areas { get; init; }

		public required Dictionary<int, Room> Rooms { get; init; }
	}

	private sealed record LoadedArea(Area Area, string DisplayPath);

	private sealed record LoadedMobile(MobileDefinition Mobile, string DisplayPath);

	private sealed record LoadedItem(ItemDefinition Item, string DisplayPath);

	private sealed record LoadedLootTable(LootTableDefinition Table, string DisplayPath);
}
