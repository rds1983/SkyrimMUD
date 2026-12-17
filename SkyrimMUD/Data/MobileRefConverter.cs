using System.Text.Json;
using System.Text.Json.Serialization;
using SkyrimMUD.Model;

namespace SkyrimMUD.Data;

public sealed class MobileRefConverter : JsonConverter<MobileDefinition>
{
	public override MobileDefinition? Read(
		ref Utf8JsonReader reader,
		Type typeToConvert,
		JsonSerializerOptions options)
	{
		if (reader.TokenType == JsonTokenType.Null)
		{
			return null;
		}

		var id = reader.GetString();
		return string.IsNullOrWhiteSpace(id) ? null : new MobileDefinition { Id = id };
	}

	public override void Write(
		Utf8JsonWriter writer,
		MobileDefinition value,
		JsonSerializerOptions options)
	{
		writer.WriteStringValue(value?.Id ?? string.Empty);
	}
}
