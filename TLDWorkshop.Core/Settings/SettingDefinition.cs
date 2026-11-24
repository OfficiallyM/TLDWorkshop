using System.Globalization;
using System.Text.Json;

namespace TLDWorkshop.Core.Settings;

// Supported value types are bool, int, string and enums.
public sealed class SettingDefinition<T> : ISettingDefinition where T : notnull
{
	private readonly Func<T, string?>? _validate;

	// The validator returns why a value is refused, or null when it is fine.
	public SettingDefinition(string key, T defaultValue, string description, Func<T, string?>? validate = null)
	{
		Key = key;
		DefaultValue = defaultValue;
		Description = description;
		_validate = validate;
	}

	public string Key { get; }

	public string Description { get; }

	public T DefaultValue { get; }

	public Type ValueType => typeof(T);

	public IReadOnlyList<string> Choices => typeof(T).IsEnum ? Enum.GetNames(typeof(T)) : Array.Empty<string>();

	object? ISettingDefinition.DefaultValue => DefaultValue;

	public string? Validate(T value)
	{
		return _validate?.Invoke(value);
	}

	public bool TryParse(string text, out T value, out string? error)
	{
		value = DefaultValue;

		if (!TryParseText(text.Trim(), out T parsed))
		{
			error = ExpectedText();
			return false;
		}

		error = Validate(parsed);

		if (error is not null)
		{
			return false;
		}

		value = parsed;
		return true;
	}

	public string Format(T value)
	{
		if (value is bool flag)
		{
			return flag ? "true" : "false";
		}

		return Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
	}

	public JsonElement ToJson(T value)
	{
		return JsonSerializer.SerializeToElement(value, SettingsJson.Options);
	}

	public bool TryFromJson(JsonElement element, out T value)
	{
		value = DefaultValue;

		try
		{
			T? read = element.Deserialize<T>(SettingsJson.Options);

			if (read is null || Validate(read) is not null)
			{
				return false;
			}

			value = read;
			return true;
		}
		catch (JsonException)
		{
			// A value of the wrong type, or an enum name that does not exist, is treated as not set.
			return false;
		}
	}

	bool ISettingDefinition.TryParse(string text, out object? value, out string? error)
	{
		bool parsed = TryParse(text, out T typed, out error);

		value = parsed ? (object?)typed : null;
		return parsed;
	}

	string ISettingDefinition.Format(object? value)
	{
		return Format((T)value!);
	}

	JsonElement ISettingDefinition.ToJson(object? value)
	{
		return ToJson((T)value!);
	}

	bool ISettingDefinition.TryFromJson(JsonElement element, out object? value)
	{
		bool read = TryFromJson(element, out T typed);

		value = read ? (object?)typed : null;
		return read;
	}

	private static bool TryParseText(string text, out T value)
	{
		object? parsed = null;
		string lower = text.ToLowerInvariant();

		if (typeof(T) == typeof(bool))
		{
			if (lower is "true" or "on" or "yes" or "1")
			{
				parsed = true;
			}
			else if (lower is "false" or "off" or "no" or "0")
			{
				parsed = false;
			}
		}
		else if (typeof(T) == typeof(int))
		{
			if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number))
			{
				parsed = number;
			}
		}
		else if (typeof(T) == typeof(string))
		{
			parsed = text;
		}
		else if (typeof(T).IsEnum)
		{
			// A number parses as an enum even when no member has that value, so the result is checked against the real members.
			if (Enum.TryParse(typeof(T), text, ignoreCase: true, out object? member) && Enum.IsDefined(typeof(T), member!))
			{
				parsed = member;
			}
		}

		if (parsed is T typed)
		{
			value = typed;
			return true;
		}

		value = default!;
		return false;
	}

	private static string ExpectedText()
	{
		if (typeof(T) == typeof(bool))
		{
			return "Expected true or false.";
		}

		if (typeof(T) == typeof(int))
		{
			return "Expected a whole number.";
		}

		return typeof(T).IsEnum ? $"Expected one of: {string.Join(", ", Enum.GetNames(typeof(T)))}." : "That value cannot be used.";
	}
}
