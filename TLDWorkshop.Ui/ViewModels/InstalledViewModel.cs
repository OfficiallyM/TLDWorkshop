using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TLDWorkshop.Core.Api;
using TLDWorkshop.Core.Catalog;
using TLDWorkshop.Core.Diagnostics;
using TLDWorkshop.Core.Discovery;
using TLDWorkshop.Core.Install;
using TLDWorkshop.Core.Models;
using TLDWorkshop.Core.Settings;
using TLDWorkshop.Core.Setup;
using TLDWorkshop.Ui.Dialogs;
using TLDWorkshop.Ui.Services;

namespace TLDWorkshop.Ui.ViewModels;

public sealed partial class InstalledViewModel : ViewModelBase
{
	private readonly IModCatalog _catalog;
	private readonly Func<IModInstaller> _installer;
	private readonly OperationRunner _operations;
	private readonly DialogHostViewModel _dialogs;
	private readonly ModsFolderLocator _modsFolder;
	private readonly IModInventory _inventory;
	private readonly ThumbnailLoader _thumbnails;
	private readonly ISetupService _setup;
	private readonly IUserPrompter _prompter;
	private readonly ISettingsService _settings;

	// Everything that was loaded. Mods and Detected are the part of these that passes the filter.
	private IReadOnlyList<InstalledModViewModel> _allMods = Array.Empty<InstalledModViewModel>();
	private IReadOnlyList<DetectedModViewModel> _allDetected = Array.Empty<DetectedModViewModel>();

	// The installer needs the game to be found, so it is only asked for when an action needs it, and the list itself never does.
	public InstalledViewModel(IModCatalog catalog, Func<IModInstaller> installer, OperationRunner operations, DialogHostViewModel dialogs, ModsFolderLocator modsFolder, IModInventory inventory, ThumbnailLoader thumbnails, ISetupService setup, IUserPrompter prompter, ISettingsService settings)
	{
		_catalog = catalog;
		_installer = installer;
		_operations = operations;
		_dialogs = dialogs;
		_modsFolder = modsFolder;
		_inventory = inventory;
		_thumbnails = thumbnails;
		_setup = setup;
		_prompter = prompter;
		_settings = settings;
		SelectedFilter = Filters[0];

		// The buttons are disabled while an operation runs, and every command has to be told when that changes.
		_operations.PropertyChanged += (_, e) =>
		{
			if (e.PropertyName != nameof(OperationRunner.IsRunning))
			{
				return;
			}

			RefreshCommand.NotifyCanExecuteChanged();
			UpdateAllCommand.NotifyCanExecuteChanged();

			foreach (InstalledModViewModel mod in _allMods)
			{
				mod.NotifyCanExecuteChanged();
			}

			foreach (DetectedModViewModel mod in _allDetected)
			{
				mod.NotifyCanExecuteChanged();
			}
		};
	}

	[ObservableProperty]
	public partial IReadOnlyList<InstalledModViewModel> Mods { get; set; } = Array.Empty<InstalledModViewModel>();

	// Mods in the Mods folder that this client did not install, such as the ones from the old workshop.
	[ObservableProperty]
	public partial IReadOnlyList<DetectedModViewModel> Detected { get; set; } = Array.Empty<DetectedModViewModel>();

	[ObservableProperty]
	public partial bool HasDetected { get; set; }

	// The two lists only need telling apart when both are showing.
	[ObservableProperty]
	public partial bool ShowHeadings { get; set; }

	public IReadOnlyList<InstalledFilter> Filters { get; } =
	[
		new("All mods", InstalledFilterKind.All),
		new("Updates available", InstalledFilterKind.Updates),
		new("Dependencies", InstalledFilterKind.Dependencies),
		new("Not in the workshop", InstalledFilterKind.NotInWorkshop),
		new("Found in your Mods folder", InstalledFilterKind.Found),
	];

	// Both are kept while the list reloads and while other screens are showing.
	[ObservableProperty]
	public partial string SearchText { get; set; } = string.Empty;

	[ObservableProperty]
	public partial InstalledFilter? SelectedFilter { get; set; }

	// There is nothing to filter until something has loaded.
	[ObservableProperty]
	public partial bool CanFilter { get; set; }

	[ObservableProperty]
	public partial bool HasNoMatches { get; set; }

	[ObservableProperty]
	public partial string Summary { get; set; } = "Loading";

	[ObservableProperty]
	public partial bool IsEmpty { get; set; }

	[ObservableProperty]
	public partial string Notice { get; set; } = string.Empty;

	[ObservableProperty]
	public partial bool HasNotice { get; set; }

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(HasUpdates))]
	[NotifyPropertyChangedFor(nameof(UpdateAllText))]
	public partial int UpdateCount { get; set; }

	public bool HasUpdates => UpdateCount > 0;

	public string UpdateAllText => $"Update all ({UpdateCount})";

	private bool CanStart => !_operations.IsRunning;

	partial void OnSearchTextChanged(string value) => ApplyFilter();

	partial void OnSelectedFilterChanged(InstalledFilter? value) => ApplyFilter();

	private void ApplyFilter()
	{
		InstalledFilterKind kind = SelectedFilter?.Kind ?? InstalledFilterKind.All;
		string[] terms = (SearchText ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

		// Every word has to match something, as in the workshop search.
		bool Matches(string text) => terms.All(term => text.Contains(term, StringComparison.CurrentCultureIgnoreCase));

		Mods = _allMods
			.Where(mod => kind switch
			{
				InstalledFilterKind.Updates => mod.UpdateAvailable,
				InstalledFilterKind.Dependencies => mod.IsDependency,
				InstalledFilterKind.NotInWorkshop => mod.NotInWorkshop,
				InstalledFilterKind.Found => false,
				_ => true,
			} && Matches(mod.SearchableText))
			.ToList();

		Detected = _allDetected
			.Where(mod => kind switch
			{
				InstalledFilterKind.All or InstalledFilterKind.Found => true,
				InstalledFilterKind.NotInWorkshop => mod.NotInWorkshop,
				_ => false,
			} && Matches(mod.SearchableText))
			.ToList();

		HasDetected = Detected.Count > 0;
		ShowHeadings = Mods.Count > 0 && Detected.Count > 0;
		CanFilter = _allMods.Count > 0 || _allDetected.Count > 0;
		HasNoMatches = CanFilter && Mods.Count == 0 && Detected.Count == 0;
	}

	public override void OnShown()
	{
		// Another screen may have installed something since the list was last built.
		_ = LoadAsync(refreshCatalog: false);
	}

	// Awaited at start-up, because a link must not be installed while existing mods are still being taken over.
	public Task LoadAtStartupAsync() => LoadAsync(refreshCatalog: false);

	[RelayCommand(CanExecute = nameof(CanStart))]
	private async Task RefreshAsync()
	{
		await LoadAsync(refreshCatalog: true);
	}

	// Only looks at the folder, so it stays available while an operation runs.
	[RelayCommand]
	private async Task OpenModsFolderAsync()
	{
		try
		{
			await Task.Run(() =>
			{
				string folder = _modsFolder.Locate()
					?? throw new SetupBlockedException(SetupState.GameNotFound, "Could not find The Long Drive in any Steam library, and its mods folder cannot be worked out without it.");

				// Nothing may have been installed yet, and an empty folder is more useful than an error.
				Directory.CreateDirectory(folder);

				using Process? process = Process.Start(new ProcessStartInfo(folder) { UseShellExecute = true });
			});
		}
		catch (Exception ex)
		{
			DialogRequest request = new()
			{
				Title = "Could not open the mods folder",
				Message = FailureClassifier.Classify(ex).Message,
				Buttons = [new DialogButtonSpec("Close", DialogButtonKind.Primary)],
				CancelIndex = 0,
			};

			await _dialogs.ShowAsync(request, CancellationToken.None);
		}
	}

	private async Task InstallWorkshopVersionAsync(DetectedModViewModel mod)
	{
		ManifestModDto listing = mod.Listing!;

		DialogRequest request = new()
		{
			Title = $"Install the workshop version of {mod.Name}?",
			Message = $"This installs version {listing.Version.Version} from the workshop over the copy in your Mods folder. You will be asked before any file that differs is overwritten.",
			Buttons = [new DialogButtonSpec("Install", DialogButtonKind.Primary), new DialogButtonSpec("Cancel")],
			CancelIndex = 1,
		};

		DialogOutcome outcome = await _dialogs.ShowAsync(request, CancellationToken.None);

		if (outcome.ButtonIndex != 0)
		{
			return;
		}

		// Its files are not tracked, so Core asks about each one that is already there, through the same dialogs as every other question.
		await _operations.RunAsync(
			$"Installing {mod.Name}",
			$"{mod.Name} installed",
			async (progress, cancellationToken) =>
			{
				// The command line may have changed the automatic re-patch setting since it was last read.
				_settings.Reload();

				await SetupGate.EnsureReadyAsync(_setup, _prompter, listing.Slug, mod.Name, progress, cancellationToken);
				await _installer().InstallAsync(listing.Slug, null, progress, cancellationToken);
			});

		await LoadAsync(refreshCatalog: false);
	}

	[RelayCommand(CanExecute = nameof(CanStart))]
	private async Task UpdateAllAsync()
	{
		List<InstalledModViewModel> targets = _allMods.Where(mod => mod.UpdateAvailable).ToList();

		if (targets.Count == 0)
		{
			return;
		}

		// One operation for the whole batch, so the queue and the status bar treat it as a single piece of work. It stops at the first mod that fails or is cancelled, and mods already updated stay updated.
		await _operations.RunAsync(
			$"Updating {targets.Count} mods",
			$"{targets.Count} mods updated",
			async (progress, cancellationToken) =>
			{
				IModInstaller installer = _installer();

				for (int index = 0; index < targets.Count; index++)
				{
					await installer.UpdateAsync(targets[index].Slug, new BatchProgress(progress, index + 1, targets.Count), cancellationToken);
				}
			});

		await LoadAsync(refreshCatalog: false);
	}

	private async Task UpdateAsync(InstalledModViewModel mod)
	{
		await _operations.RunAsync(
			$"Updating {mod.Name}",
			$"{mod.Name} updated",
			(progress, cancellationToken) => _installer().UpdateAsync(mod.Slug, progress, cancellationToken));

		await LoadAsync(refreshCatalog: false);
	}

	private async Task UninstallAsync(InstalledModViewModel mod)
	{
		DialogRequest request = new()
		{
			Title = $"Uninstall {mod.Name}?",
			Message = "The files it installed will be deleted. Files it created later, such as its settings, are left in place.",
			Buttons = [new DialogButtonSpec("Uninstall", DialogButtonKind.Danger), new DialogButtonSpec("Cancel", DialogButtonKind.Primary)],
			CancelIndex = 1,
		};

		DialogOutcome outcome = await _dialogs.ShowAsync(request, CancellationToken.None);

		if (outcome.ButtonIndex != 0)
		{
			return;
		}

		// Dependents and edited files are asked about by Core while this runs, through the same dialogs as every other question.
		await _operations.RunAsync(
			$"Uninstalling {mod.Name}",
			$"{mod.Name} uninstalled",
			(progress, cancellationToken) => _installer().UninstallAsync(mod.Slug, cancellationToken));

		await LoadAsync(refreshCatalog: false);
	}

	private static string Describe(int installed, int found)
	{
		string own = installed == 1 ? "1 mod installed" : $"{installed} mods installed";

		if (found == 0)
		{
			return installed == 0 ? "Nothing installed yet" : own;
		}

		string other = found == 1 ? "1 found in your Mods folder" : $"{found} found in your Mods folder";

		return installed == 0 ? other : $"{own} · {other}";
	}

	// Never throws, because OnShown calls it without anyone to catch.
	private async Task LoadAsync(bool refreshCatalog)
	{
		IReadOnlyList<ManifestModDto>? listings = null;
		Dictionary<string, ManifestModDto>? workshop = null;
		List<string> notices = new();

		try
		{
			listings = await _catalog.GetModsAsync(refreshCatalog);
			workshop = listings.ToDictionary(listing => listing.Slug, StringComparer.OrdinalIgnoreCase);
		}
		catch (Exception ex) when (ex is HttpRequestException or WorkshopApiException or OperationCanceledException)
		{
			// Being offline is ordinary, and only the authors, the update check and any picture not yet downloaded are lost, so the list is still shown.
			notices.Add("Could not reach the workshop, unable to check for updates.");
		}

		ModInventoryResult inventory;

		try
		{
			// A running operation may be part way through writing files, so nothing is adopted until the load that follows it.
			bool adopt = !_operations.IsRunning;

			inventory = await Task.Run(() => _inventory.LoadAsync(listings, adopt));
		}
		catch (Exception ex)
		{
			_allMods = Array.Empty<InstalledModViewModel>();
			_allDetected = Array.Empty<DetectedModViewModel>();
			ApplyFilter();
			UpdateCount = 0;
			IsEmpty = false;
			Summary = "Could not read the installed mods";
			Notice = FailureClassifier.Classify(ex).Message;
			HasNotice = true;

			return;
		}

		if (inventory.FolderUnreadable)
		{
			notices.Add("Could not read the mods folder, so mods installed some other way are not shown.");
		}

		IReadOnlyList<InstalledMod> installed = inventory.Installed;
		HashSet<string> managedSlugs = new(installed.Select(mod => mod.Slug), StringComparer.OrdinalIgnoreCase);

		List<DetectedModViewModel> found = inventory.Found
			.Select(mod => new DetectedModViewModel(mod, workshop is not null, managedSlugs.Contains(mod.Listing?.Slug ?? string.Empty), _thumbnails, InstallWorkshopVersionAsync, () => CanStart))
			.OrderBy(row => row.Name, StringComparer.CurrentCultureIgnoreCase)
			.ToList();

		List<InstalledModViewModel> rows = installed
			.Select(mod =>
			{
				ManifestModDto? listing = null;
				workshop?.TryGetValue(mod.Slug, out listing);

				return new InstalledModViewModel(mod, listing, workshop is not null, _thumbnails, UpdateAsync, UninstallAsync, () => CanStart);
			})
			.OrderBy(row => row.Name, StringComparer.CurrentCultureIgnoreCase)
			.ToList();

		_allMods = rows;
		_allDetected = found;
		ApplyFilter();
		UpdateCount = rows.Count(row => row.UpdateAvailable);
		IsEmpty = rows.Count == 0 && found.Count == 0;
		Notice = string.Join(" ", notices);
		HasNotice = notices.Count > 0;

		Summary = Describe(rows.Count, found.Count);
	}
}
