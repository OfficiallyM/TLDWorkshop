using System.Text.Json;

namespace TLDWorkshop.Core.Settings;

// The untyped view of a setting, which is what lets the CLI and a UI list and edit every setting without knowing each one.
public interface ISettingDefinition
{
	// The name used in the settings file and on the command line. It is camelCase so the file reads naturally as JSON.
	string Key { get; }

	string Description { get; }

	Type ValueType { get; }

	object? DefaultValue { get; }

	// The accepted names of an enum setting, so a UI can offer them as a list. Empty for every other type.
	IReadOnlyList<string> Choices { get; }

	// Turns text typed by the user into a value, and says why when it is refused.
	bool TryParse(string text, out object? value, out string? error);

	string Format(object? value);

	JsonElement ToJson(object? value);

	// False when the stored JSON is the wrong type or fails validation, so the caller can fall back to the default.
	bool TryFromJson(JsonElement element, out object? value);
}
