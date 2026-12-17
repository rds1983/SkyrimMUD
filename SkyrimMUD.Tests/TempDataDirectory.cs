using SkyrimMUD.Model;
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

	public const string ValidCharacterRules = """
		{
			"attributes": {
				"baseHealth": 120,
				"healthPerPoint": 12,
				"baseMagicka": 80,
				"magickaPerPoint": 8,
				"baseStamina": 90,
				"staminaPerPoint": 9
			},
			"regeneration": {
				"healthPercentPerMinute": 1,
				"magickaPercentPerMinute": 3,
				"staminaPercentPerMinute": 6
			},
			"offense": {
				"baseAttackPower": 11,
				"baseCriticalChancePercent": 5
			},
			"defense": {
				"baseArmor": 5,
				"baseDefense": 2
			},
			"resistances": {
				"baseMagicResistancePercent": 5,
				"baseFireResistancePercent": 10,
				"baseFrostResistancePercent": 0,
				"baseShockResistancePercent": -5,
				"basePoisonResistancePercent": 0,
				"maximumPercent": 80
			},
			"combat": {
				"attackIntervalSeconds": 2,
				"staminaCostPerAttack": 10,
				"lowStaminaDamageMultiplier": 0.5,
				"baseHitChancePercent": 75,
				"defensePenaltyPerPoint": 2,
				"minimumHitChancePercent": 5,
				"maximumHitChancePercent": 95,
				"armorMitigationPerPointPercent": 2,
				"maximumArmorMitigationPercent": 80,
				"criticalDamageMultiplier": 2,
				"playerRecoverySeconds": 3
			},
			"inventory": {
				"capacity": 20
			}
		}
		""";

	public const string ValidSkills = """
		{
			"groups": [
				{
					"id": "combat",
					"name": "Combat"
				},
				{
					"id": "magic",
					"name": "Magic"
				}
			],
			"skills": [
				{
					"id": "one-handed",
					"name": "One-Handed",
					"group": "combat"
				},
				{
					"id": "destruction",
					"name": "Destruction",
					"group": "magic"
				}
			]
		}
		""";

	public const string ValidProgressionRules = """
		{
			"skills": {
				"startingLevel": 1,
				"maximumLevel": 100,
				"baseCost": 100,
				"costIncreasePerLevel": 50
			},
			"leveling": {
				"startingLevel": 1,
				"progressPerSkillIncrease": 1,
				"baseProgressRequired": 2,
				"progressRequiredIncreasePerLevel": 1
			}
		}
		""";

	public const string ValidPerks = """
		{
			"perks": [
				{
					"id": "weapon-mastery",
					"name": "Weapon Mastery",
					"description": "One-handed attacks grow stronger.",
					"skill": "one-handed",
					"ranks": [
						{ "rank": 1, "skillRequirement": 20, "cost": 1, "effects": [ { "type": "attack-power", "value": 4 } ] },
						{ "rank": 2, "skillRequirement": 40, "cost": 2, "effects": [ { "type": "attack-power", "value": 8 }, { "type": "critical-chance-percent", "value": 2 } ] }
					]
				},
				{
					"id": "destruction-mastery",
					"name": "Destruction Mastery",
					"description": "Destruction reserves grow.",
					"skill": "destruction",
					"ranks": [
						{ "rank": 1, "skillRequirement": 20, "cost": 1, "prerequisites": [ { "perk": "weapon-mastery", "rank": 1 } ], "effects": [ { "type": "max-magicka", "value": 10 }, { "type": "magicka-regen-percent-per-minute", "value": 1 } ] }
					]
				}
			]
		}
		""";

	public const string ValidMobile = """
		{
			"id": "test-wolf",
			"name": "test wolf",
			"description": "A lean wolf with grey fur.",
			"level": 1,
			"maxHealth": 50,
			"armor": 0,
			"defense": 0,
			"minDamage": 5,
			"maxDamage": 5,
			"attackIntervalSeconds": 3,
			"aggroRange": 0,
			"leashRange": 2,
			"criticalChancePercent": 5,
			"experienceReward": 40,
			"skills": [
				{ "skill": "one-handed", "level": 5 }
			],
			"loot": [ "wolf-pelt" ]
		}
		""";

	public const string ValidItemWolfPelt = """
		{
			"id": "wolf-pelt",
			"name": "wolf pelt",
			"description": "A thick grey pelt.",
			"weight": 1,
			"value": 8,
			"maxStack": 5
		}
		""";

	public const string ValidItemSword = """
		{
			"id": "test-sword",
			"name": "test sword",
			"description": "A plain iron sword.",
			"slot": "weapon",
			"attackPower": 5,
			"requiredLevel": 1,
			"requiredSkill": "one-handed",
			"requiredSkillLevel": 2,
			"weight": 3,
			"value": 30
		}
		""";

	public const string ValidItemArmor = """
		{
			"id": "test-armor",
			"name": "test armor",
			"description": "A plain leather cuirass.",
			"slot": "chest",
			"armor": 5,
			"maxHealth": 10,
			"requiredLevel": 2,
			"weight": 6,
			"value": 45
		}
		""";

	public const string ValidLootTableWolfPelt = """
		{
			"id": "wolf-pelt",
			"goldMin": 0,
			"goldMax": 0,
			"entries": [
				{
					"item": "wolf-pelt",
					"minCount": 1,
					"maxCount": 1,
					"chancePercent": 100
				}
			]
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
		WriteValidCharacterData();
		WriteValidItemsAndLoot();
		Write("world/areas/test-area.json", ValidArea);
	}

	public void WriteValidCharacterData()
	{
		Write("character-rules.json", ValidCharacterRules);
		Write("progression-rules.json", ValidProgressionRules);
		Write("skills.json", ValidSkills);
		Write("perks.json", ValidPerks);
	}

	public void WriteValidItemsAndLoot()
	{
		Write("Items/wolf-pelt.json", ValidItemWolfPelt);
		Write("Items/test-sword.json", ValidItemSword);
		Write("Items/test-armor.json", ValidItemArmor);
		Write("LootTables/wolf-pelt.json", ValidLootTableWolfPelt);
	}

	public void WriteValidMobiles()
	{
		WriteValidItemsAndLoot();
		Write("Mobiles/test-wolf.json", ValidMobile);
	}

	public void Dispose()
	{
		if (Directory.Exists(Root))
		{
			Directory.Delete(Root, recursive: true);
		}
	}
}
