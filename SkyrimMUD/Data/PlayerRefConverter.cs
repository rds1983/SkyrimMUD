using System.Text.Json;
using System.Text.Json.Serialization;
using SkyrimMUD.Model;

namespace SkyrimMUD.Data;

public sealed class PlayerRefConverter : JsonConverter<Player>
{
	public override Player? Read(
		ref Utf8JsonReader reader,
		Type typeToConvert,
		JsonSerializerOptions options)
	{
		if (reader.TokenType == JsonTokenType.Null)
		{
			return null;
		}

		var name = reader.GetString();
		return string.IsNullOrWhiteSpace(name)
			? null
			: new Player { Name = name };
	}

	public override void Write(Utf8JsonWriter writer, Player value, JsonSerializerOptions options)
	{
		writer.WriteStringValue(value.Name);
	}
}
