using System.Text.Json;
using System.Text.Json.Serialization;
using SkyrimMUD.Model;

namespace SkyrimMUD.Data;

public sealed class LootTableRefsJsonConverter : JsonConverter<List<LootTableDefinition>>
{
	public override List<LootTableDefinition> Read(
		ref Utf8JsonReader reader,
		Type typeToConvert,
		JsonSerializerOptions options)
	{
		if (reader.TokenType == JsonTokenType.Null)
		{
			return [];
		}

		if (reader.TokenType != JsonTokenType.StartArray)
		{
			throw new JsonException("loot must be an array of loot table ids.");
		}

		var tables = new List<LootTableDefinition>();
		while (reader.Read())
		{
			if (reader.TokenType == JsonTokenType.EndArray)
			{
				return tables;
			}

			if (reader.TokenType != JsonTokenType.String)
			{
				throw new JsonException("loot entries must be loot table id strings.");
			}

			var id = reader.GetString();
			if (string.IsNullOrWhiteSpace(id))
			{
				throw new JsonException("loot entries must not be blank.");
			}

			tables.Add(new LootTableDefinition { Id = id });
		}

		throw new JsonException("Unexpected end of loot array.");
	}

	public override void Write(
		Utf8JsonWriter writer,
		List<LootTableDefinition> value,
		JsonSerializerOptions options)
	{
		writer.WriteStartArray();
		foreach (var table in value)
		{
			writer.WriteStringValue(table.Id);
		}

		writer.WriteEndArray();
	}
}
