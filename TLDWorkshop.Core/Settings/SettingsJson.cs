using System.Text.Json;
using System.Text.Json.Serialization;

namespace TLDWorkshop.Core.Settings;

internal static class SettingsJson
{
	public static readonly JsonSerializerOptions Options = new()
	{
		WriteIndented = true,

		// The file is meant to be edited by hand, so comments and a trailing comma are forgiven when reading it.
		ReadCommentHandling = JsonCommentHandling.Skip,
		AllowTrailingCommas = true,

		// Enums are written as their names, and a number is refused so an undefined value can never get in.
		Converters = { new JsonStringEnumConverter(null, allowIntegerValues: false) },
	};
}
