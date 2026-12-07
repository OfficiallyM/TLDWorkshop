using CommunityToolkit.Mvvm.ComponentModel;
using TLDWorkshop.Ui.Services;

namespace TLDWorkshop.Ui.ViewModels;

public sealed partial class MainViewModel : ViewModelBase
{
	public MainViewModel(GameViewModel game, BrowseViewModel browse, InstalledViewModel installed, DialogHostViewModel dialogs, OperationRunner operations, SettingsViewModel settings)
	{
		Game = game;
		Browse = browse;
		Dialogs = dialogs;
		Operations = operations;

		NavigationItems =
		[
			new NavigationItem("Browse", browse),
			new NavigationItem("Installed", installed),
			new NavigationItem("Game", game),
			new NavigationItem("Settings", settings),
		];

		// Game is the first screen that works, so it is the one shown at start-up.
		SelectedItem = NavigationItems[2];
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
