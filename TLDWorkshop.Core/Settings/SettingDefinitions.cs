using TLDWorkshop.Core.Links;

namespace TLDWorkshop.Core.Settings;

// Adding a setting is one declaration here, and the CLI and any UI pick it up from All without further changes.
public static class SettingDefinitions
{
	// Declared first because every setting below registers itself in it as it is created, which keeps the list from going out of date.
	private static readonly List<ISettingDefinition> Registered = new();

	public static readonly SettingDefinition<bool> ConfirmWebInstalls = Register(new SettingDefinition<bool>(
		"confirmWebInstalls",
		true,
		"Ask for confirmation before installing a mod that was requested from the website. Turning this off lets any web page start an install without asking."));

	public static readonly SettingDefinition<bool> AutoRepatch = Register(new SettingDefinition<bool>(
		"autoRepatch",
		false,
		"Patch the game again without asking when a game update has undone the patch."));

	// The command line is the default because the UI does not exist yet, and this must change to Ui when it ships.
	public static readonly SettingDefinition<LinkHandler> PreferredLinkHandler = Register(new SettingDefinition<LinkHandler>(
		"linkHandler",
		LinkHandler.Cli,
		"Which front end opens install links from the website. A change only takes effect once the link scheme is registered again."));

	// Only a UI reads this, but it lives here with the rest so there is one settings file and one list.
	public static readonly SettingDefinition<BrowseLayout> PreferredBrowseLayout = Register(new SettingDefinition<BrowseLayout>(
		"browseLayout",
		BrowseLayout.List,
		"How the workshop client's browse screen lays out mods."));

	public static readonly SettingDefinition<ThemeMode> PreferredTheme = Register(new SettingDefinition<ThemeMode>(
		"theme",
		ThemeMode.System,
		"Whether the workshop client uses a light or dark colour scheme, or follows the system."));

	public static IReadOnlyList<ISettingDefinition> All => Registered;

	private static SettingDefinition<T> Register<T>(SettingDefinition<T> definition) where T : notnull
	{
		Registered.Add(definition);

		return definition;
	}
}
