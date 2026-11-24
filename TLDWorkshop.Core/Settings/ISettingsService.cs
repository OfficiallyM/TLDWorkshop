namespace TLDWorkshop.Core.Settings;

public interface ISettingsService
{
	// Raised after a change has been saved. It may arrive on any thread, so a UI has to marshal it itself.
	event EventHandler<SettingChangedEventArgs>? Changed;

	IReadOnlyList<ISettingDefinition> Definitions { get; }

	// Returns null for a key that is not a known setting.
	ISettingDefinition? Find(string key);

	// The typed value for code that knows which setting it wants, falling back to the default when nothing valid is stored.
	T Get<T>(SettingDefinition<T> definition) where T : notnull;

	// The value as text, for showing in the CLI or a UI.
	string GetText(ISettingDefinition definition);

	// For code that already holds a typed value, such as a toggle.
	SettingResult Set<T>(SettingDefinition<T> definition, T value) where T : notnull;

	// For text typed by the user. The error says why a refused value was refused.
	SettingResult SetText(string key, string text);

	// Removes the stored value, so the setting goes back to its default.
	SettingResult Reset(string key);

	// Reads the file again, for when another process may have changed it. This does not raise Changed.
	void Reload();
}
