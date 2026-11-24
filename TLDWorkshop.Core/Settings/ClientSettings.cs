using System.Text.Json;

namespace TLDWorkshop.Core.Settings;

// An immutable snapshot of the settings file. Values the client does not know about are kept as they are, so an older client never wipes what a newer one wrote.
public sealed class ClientSettings
{
	private readonly Dictionary<string, JsonElement> _values;

	public ClientSettings(IEnumerable<KeyValuePair<string, JsonElement>> values)
	{
		_values = new Dictionary<string, JsonElement>(StringComparer.OrdinalIgnoreCase);

		// Assigning rather than adding means keys that differ only in case do not throw, and the last one wins.
		foreach (KeyValuePair<string, JsonElement> pair in values)
		{
			_values[pair.Key] = pair.Value;
		}
	}

	public static ClientSettings Empty { get; } = new(Array.Empty<KeyValuePair<string, JsonElement>>());

	public IReadOnlyDictionary<string, JsonElement> Values => _values;

	public T Get<T>(SettingDefinition<T> definition) where T : notnull
	{
		return _values.TryGetValue(definition.Key, out JsonElement element) && definition.TryFromJson(element, out T value)
			? value
			: definition.DefaultValue;
	}

	public object? GetValue(ISettingDefinition definition)
	{
		return _values.TryGetValue(definition.Key, out JsonElement element) && definition.TryFromJson(element, out object? value)
			? value
			: definition.DefaultValue;
	}

	public ClientSettings With(ISettingDefinition definition, object? value)
	{
		Dictionary<string, JsonElement> copy = new(_values, StringComparer.OrdinalIgnoreCase)
		{
			[definition.Key] = definition.ToJson(value),
		};

		return new ClientSettings(copy);
	}

	public ClientSettings Without(string key)
	{
		Dictionary<string, JsonElement> copy = new(_values, StringComparer.OrdinalIgnoreCase);
		copy.Remove(key);

		return new ClientSettings(copy);
	}
}
