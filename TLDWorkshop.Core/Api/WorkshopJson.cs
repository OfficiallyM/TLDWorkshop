using System.Text.Json;
using System.Text.Json.Serialization;

namespace TLDWorkshop.Core.Api;

internal static class WorkshopJson
{
	public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
	{
		// The spec marks the numeric fields as integer-or-string, so accept both forms.
		NumberHandling = JsonNumberHandling.AllowReadingFromString,
		Converters = { new JsonStringEnumConverter() },
	};
}
