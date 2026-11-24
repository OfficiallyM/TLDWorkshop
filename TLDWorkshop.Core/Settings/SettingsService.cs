namespace TLDWorkshop.Core.Settings;

public sealed class SettingsService : ISettingsService
{
	private readonly ISettingsStore _store;
	private readonly object _lock = new();

	private ClientSettings _current;

	public SettingsService(ISettingsStore store)
	{
		_store = store;
		_current = store.Load();
	}

	public event EventHandler<SettingChangedEventArgs>? Changed;

	public IReadOnlyList<ISettingDefinition> Definitions => SettingDefinitions.All;

	public ISettingDefinition? Find(string key)
	{
		return SettingDefinitions.All.FirstOrDefault(definition => string.Equals(definition.Key, key, StringComparison.OrdinalIgnoreCase));
	}

	public T Get<T>(SettingDefinition<T> definition) where T : notnull
	{
		lock (_lock)
		{
			return _current.Get(definition);
		}
	}

	public string GetText(ISettingDefinition definition)
	{
		lock (_lock)
		{
			return definition.Format(_current.GetValue(definition));
		}
	}

	public SettingResult Set<T>(SettingDefinition<T> definition, T value) where T : notnull
	{
		string? error = definition.Validate(value);

		if (error is not null)
		{
			return SettingResult.Failure(error);
		}

		return Apply(definition, settings => settings.With(definition, value));
	}

	public SettingResult SetText(string key, string text)
	{
		ISettingDefinition? definition = Find(key);

		if (definition is null)
		{
			return SettingResult.Failure($"There is no setting called '{key}'.");
		}

		if (!definition.TryParse(text, out object? value, out string? error))
		{
			return SettingResult.Failure(error ?? "That value cannot be used.");
		}

		return Apply(definition, settings => settings.With(definition, value));
	}

	public SettingResult Reset(string key)
	{
		ISettingDefinition? definition = Find(key);

		if (definition is null)
		{
			return SettingResult.Failure($"There is no setting called '{key}'.");
		}

		return Apply(definition, settings => settings.Without(definition.Key));
	}

	public void Reload()
	{
		lock (_lock)
		{
			_current = _store.Load();
		}
	}

	private SettingResult Apply(ISettingDefinition definition, Func<ClientSettings, ClientSettings> change)
	{
		lock (_lock)
		{
			// Reading the file again first keeps anything another process changed in the meantime, so only the one setting is overwritten.
			ClientSettings updated = change(_store.Load());

			_store.Save(updated);
			_current = updated;
		}

		Changed?.Invoke(this, new SettingChangedEventArgs(definition));

		return SettingResult.Success();
	}
}
