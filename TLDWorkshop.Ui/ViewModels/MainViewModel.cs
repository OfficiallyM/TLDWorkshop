using System.Reflection;
using CommunityToolkit.Mvvm.ComponentModel;
using TLDWorkshop.Ui.Services;

namespace TLDWorkshop.Ui.ViewModels;

public sealed partial class MainViewModel : ViewModelBase
{
	public MainViewModel(GameViewModel game, BrowseViewModel browse, InstalledViewModel installed, DialogHostViewModel dialogs, OperationRunner operations, SettingsViewModel settings, UpdateViewModel updates)
	{
		Updates = updates;
		Game = game;
		Browse = browse;
		Dialogs = dialogs;
		Operations = operations;
		_installed = installed;

		NavigationItems =
		[
			new NavigationItem("Browse", browse),
			new NavigationItem("Installed", installed),
			new NavigationItem("Game", game),
			new NavigationItem("Settings", settings),
		];

		// Browse tab by default.
		SelectedItem = NavigationItems[0];
	}

	private readonly InstalledViewModel _installed;

	// True while files are being dragged over the window.
	[ObservableProperty]
	public partial bool IsDraggingFiles { get; set; }

	// The commit hash after the plus sign is left to the command line, where it helps identify an exact build.
	public string VersionText { get; } = "v" + typeof(MainViewModel).Assembly
		.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!
		.InformationalVersion
		.Split('+')[0];

	public GameViewModel Game { get; }

	public UpdateViewModel Updates { get; }

	public BrowseViewModel Browse { get; }

	public DialogHostViewModel Dialogs { get; }

	public OperationRunner Operations { get; }

	public IReadOnlyList<NavigationItem> NavigationItems { get; }

	public ViewModelBase? CurrentPage => SelectedItem?.Page;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(CurrentPage))]
	public partial NavigationItem? SelectedItem { get; set; }

	// The Installed screen is shown, so the user can see where the mod ended up.
	public Task InstallFilesAsync(IReadOnlyList<string> paths)
	{
		SelectedItem = NavigationItems[1];

		return _installed.InstallFilesAsync(paths);
	}

	partial void OnSelectedItemChanged(NavigationItem? value)
	{
		Browse.CloseDetails();
		value?.Page.OnShown();
	}
}
