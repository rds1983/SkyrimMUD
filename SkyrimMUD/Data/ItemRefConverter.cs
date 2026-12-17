using System.Text.Json;
using System.Text.Json.Serialization;
using SkyrimMUD.Model;

namespace SkyrimMUD.Data;

public sealed class ItemRefConverter : JsonConverter<ItemDefinition>
{
	public override ItemDefinition? Read(
		ref Utf8JsonReader reader,
		Type typeToConvert,
		JsonSerializerOptions options)
	{
		if (reader.TokenType == JsonTokenType.Null)
		{
			return null;
		}

		var id = reader.GetString();
		return string.IsNullOrWhiteSpace(id) ? null : new ItemDefinition { Id = id };
	}

	public override void Write(
		Utf8JsonWriter writer,
		ItemDefinition value,
		JsonSerializerOptions options)
	{
		writer.WriteStringValue(value?.Id ?? string.Empty);
	}
}
