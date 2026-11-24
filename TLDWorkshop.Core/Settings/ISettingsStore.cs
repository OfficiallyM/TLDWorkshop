namespace TLDWorkshop.Core.Settings;

public interface ISettingsStore
{
	// Returns an empty snapshot when nothing has been saved yet or the file cannot be understood.
	ClientSettings Load();

	void Save(ClientSettings settings);
}
