using CommunityToolkit.Mvvm.ComponentModel;
using TLDWorkshop.Core.Settings;
using TLDWorkshop.Ui.Services;

namespace TLDWorkshop.Ui.ViewModels;

public sealed partial class MainViewModel : ViewModelBase
{
	private readonly ISettingsService _settings;

	public MainViewModel(GameViewModel game, BrowseViewModel browse, InstalledViewModel installed, DialogHostViewModel dialogs, OperationRunner operations, ISettingsService settings)
	{
		_settings = settings;
		Theme = settings.Get(SettingDefinitions.PreferredTheme);
		Game = game;
		Browse = browse;
		Dialogs = dialogs;
		Operations = operations;

		NavigationItems =
		[
			new NavigationItem("Browse", browse),
			new NavigationItem("Installed", installed),
			new NavigationItem("Game", game),
			new NavigationItem("Settings", new PlaceholderViewModel("Settings", "The settings screen arrives in a later stage. Until then, use 'tldw config'.")),
		];

		// Game is the first screen that works, so it is the one shown at start-up.
		SelectedItem = NavigationItems[2];
	}

	public static IReadOnlyList<ThemeMode> ThemeModes { get; } = Enum.GetValues<ThemeMode>();

	[ObservableProperty]
	public partial ThemeMode Theme { get; set; }

	partial void OnThemeChanged(ThemeMode value)
	{
		ThemeApplier.Apply(value);
		_settings.Set(SettingDefinitions.PreferredTheme, value);
	}

	public GameViewModel Game { get; }

	public BrowseViewModel Browse { get; }

	public DialogHostViewModel Dialogs { get; }

	public OperationRunner Operations { get; }

	public IReadOnlyList<NavigationItem> NavigationItems { get; }

	public ViewModelBase? CurrentPage => SelectedItem?.Page;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(CurrentPage))]
	public partial NavigationItem? SelectedItem { get; set; }

	partial void OnSelectedItemChanged(NavigationItem? value)
	{
		Browse.CloseDetails();
		value?.Page.OnShown();
	}
}
