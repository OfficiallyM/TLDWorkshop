namespace TLDWorkshop.Core.Settings;

// Adding a setting is one declaration here, and the CLI and any UI pick it up from All without further changes.
public static class SettingDefinitions
{
	// Declared first because every setting below registers itself in it as it is created, which keeps the list from going out of date.
	private static readonly List<ISettingDefinition> Registered = new();

	public static readonly SettingDefinition<bool> ConfirmWebInstalls = Register(new SettingDefinition<bool>(
		"confirmWebInstalls",
		true,
		"Ask for confirmation before installing a mod that was requested from the website."));

	public static readonly SettingDefinition<bool> AutoRepatch = Register(new SettingDefinition<bool>(
		"autoRepatch",
		false,
		"Patch the game again without asking when a game update has undone the patch."));

	public static IReadOnlyList<ISettingDefinition> All => Registered;

	private static SettingDefinition<T> Register<T>(SettingDefinition<T> definition) where T : notnull
	{
		Registered.Add(definition);

		return definition;
	}
}
