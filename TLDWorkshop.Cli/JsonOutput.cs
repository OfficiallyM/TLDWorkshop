using System.Text.Json;
using System.Text.Json.Serialization;

namespace TLDWorkshop.Cli;

internal static class JsonOutput
{
	private static readonly JsonSerializerOptions Options = new()
	{
		WriteIndented = true,
		PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
		Converters = { new JsonStringEnumConverter() },
	};

	public static void Write<T>(T value)
	{
		Console.Out.WriteLine(JsonSerializer.Serialize(value, Options));
	}
}
