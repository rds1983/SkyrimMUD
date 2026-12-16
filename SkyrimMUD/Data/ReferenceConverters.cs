using System.Text.Json;
using System.Text.Json.Serialization;
using SkyrimMUD.Model;

namespace SkyrimMUD.Data;

public sealed class SkillGroupRefConverter : JsonConverter<SkillGroupDefinition>
{
	public override SkillGroupDefinition? Read(
		ref Utf8JsonReader reader,
		Type typeToConvert,
		JsonSerializerOptions options)
	{
		if (reader.TokenType == JsonTokenType.Null)
		{
			return null;
		}

		var id = reader.GetString();
		return string.IsNullOrWhiteSpace(id) ? null : new SkillGroupDefinition { Id = id };
	}

	public override void Write(
		Utf8JsonWriter writer,
		SkillGroupDefinition value,
		JsonSerializerOptions options)
	{
		writer.WriteStringValue(value?.Id ?? string.Empty);
	}
}

public sealed class SkillRefConverter : JsonConverter<SkillDefinition>
{
	public override SkillDefinition? Read(
		ref Utf8JsonReader reader,
		Type typeToConvert,
		JsonSerializerOptions options)
	{
		if (reader.TokenType == JsonTokenType.Null)
		{
			return null;
		}

		var id = reader.GetString();
		return string.IsNullOrWhiteSpace(id) ? null : new SkillDefinition { Id = id };
	}

	public override void Write(
		Utf8JsonWriter writer,
		SkillDefinition value,
		JsonSerializerOptions options)
	{
		writer.WriteStringValue(value?.Id ?? string.Empty);
	}
}

public sealed class PerkRefConverter : JsonConverter<PerkDefinition>
{
	public override PerkDefinition? Read(
		ref Utf8JsonReader reader,
		Type typeToConvert,
		JsonSerializerOptions options)
	{
		if (reader.TokenType == JsonTokenType.Null)
		{
			return null;
		}

		var id = reader.GetString();
		return string.IsNullOrWhiteSpace(id) ? null : new PerkDefinition { Id = id };
	}

	public override void Write(
		Utf8JsonWriter writer,
		PerkDefinition value,
		JsonSerializerOptions options)
	{
		writer.WriteStringValue(value?.Id ?? string.Empty);
	}
}
