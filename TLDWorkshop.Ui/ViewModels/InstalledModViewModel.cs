using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TLDWorkshop.Core.Install;
using TLDWorkshop.Core.Models;
using TLDWorkshop.Ui.Services;

namespace TLDWorkshop.Ui.ViewModels;

// One row of the Installed screen. A row is rebuilt whenever the list reloads, so only the picture, which arrives late, changes after it is created.
public sealed partial class InstalledModViewModel : ObservableObject
{
	public InstalledModViewModel(
		InstalledMod mod,
		ManifestModDto? listing,
		bool workshopKnown,
		ThumbnailLoader thumbnails,
		Func<InstalledModViewModel, Task> update,
		Func<InstalledModViewModel, Task> uninstall,
		Func<bool> canStart)
	{
		Slug = mod.Slug;
		Version = mod.Version;
		IsDependency = mod.IsDependency;

		// Without the workshop's listing the saved name is used, and there is nothing to compare the version with.
		// The slug only shows for a mod that has no saved name and has never been seen in the workshop since names were saved.
		Name = listing?.Name ?? mod.Name ?? mod.Slug;
		NotInWorkshop = workshopKnown && listing is null;

		// Any difference counts, so a mod installed at an older version on purpose is offered the workshop's current one too.
		UpdateAvailable = listing is not null && !string.Equals(listing.Version.Version, mod.Version, StringComparison.OrdinalIgnoreCase);
		UpdateText = UpdateAvailable ? $"Update to {listing!.Version.Version}" : string.Empty;

		List<string> parts = [$"Version {Version}"];

		if (listing is not null && listing.Authors.Count > 0)
		{
			parts.Add("by " + string.Join(", ", listing.Authors));
		}

		parts.Add("Installed " + mod.InstalledAt.LocalDateTime.ToString("d"));

		Details = string.Join(" · ", parts);
		SearchableText = string.Join('\n', [Name, .. listing?.Authors ?? []]);

		// The saved reference only stands in when there is no listing, because a listing without a picture means the mod no longer has one.
		if ((listing is null ? mod.Thumbnail : listing.Thumbnail) is ThumbnailDto thumbnail)
		{
			_ = LoadThumbnailAsync(thumbnails, thumbnail);
		}

		UpdateCommand = new AsyncRelayCommand(() => update(this), canStart);
		UninstallCommand = new AsyncRelayCommand(() => uninstall(this), canStart);
	}

	// Null until it has loaded, and for good if the mod has none or it could not be fetched.
	[ObservableProperty]
	public partial Bitmap? Thumbnail { get; set; }

	public string Slug { get; }

	public string Name { get; }

	public string Version { get; }

	public string Details { get; }

	// What the search box looks through.
	public string SearchableText { get; }

	public bool IsDependency { get; }

	public bool UpdateAvailable { get; }

	public string UpdateText { get; }

	public bool NotInWorkshop { get; }

	public IAsyncRelayCommand UpdateCommand { get; }

	public IAsyncRelayCommand UninstallCommand { get; }

	private async Task LoadThumbnailAsync(ThumbnailLoader thumbnails, ThumbnailDto thumbnail)
	{
		Thumbnail = await thumbnails.LoadAsync(thumbnail);
	}

	public void NotifyCanExecuteChanged()
	{
		UpdateCommand.NotifyCanExecuteChanged();
		UninstallCommand.NotifyCanExecuteChanged();
	}
}
